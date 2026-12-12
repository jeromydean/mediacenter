using System.Net.Http;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Imdb;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.ImdbUpdater.Updating
{
  public enum RunStopReason
  {
    Stopped,
    TooManyFailures,
    NothingDue,
    RunLimitDone
  }

  /// <summary>
  /// MovieViewerCore's AutoIMDBVoteUpdater.Run as an async loop. Started from the UI thread, so every await resumes there and
  /// the window reads these properties without locking. Same steps, counting, re-queueing, waits and log text as MovieViewerCore,
  /// with the decided changes: an empty queue ends the run (3a), HTTP errors are logged as one line (3b), MaxItemsPerRun
  /// (decision 10), and cancellation stops the wait at once (7).
  /// </summary>
  public sealed class ImdbUpdateRunner
  {
    private const int MAX_FAILURES_IN_ROW = 10;
    private const int REQUEUE_POSITION = 200;

    private readonly IImdbUpdaterBackend _backend;
    private readonly ImdbUpdaterSettings _settings;
    private readonly Random _random;
    private int _lastLoggedCompletedCount;
    private CancellationToken _cancellationToken;

    public ImdbUpdateRunner(IImdbUpdaterBackend backend, ImdbUpdaterSettings settings, Random? random = null)
    {
      _backend = backend;
      _settings = settings;
      _random = random ?? new Random();
    }

    public bool IsRunning { get; private set; }
    public int FailureCount { get; private set; }
    public int FailureCountInRow { get; private set; }
    public int CompletedCount { get; private set; }
    public string CurrentTitle { get; private set; } = string.Empty;
    public decimal OldRating { get; private set; }
    public long OldVotes { get; private set; }
    public decimal NewRating { get; private set; }
    public long NewVotes { get; private set; }
    public MPAARating MpaaRating { get; private set; } = MPAARating.None;
    public string MpaaFailure { get; private set; } = string.Empty;
    public DateTime StartTime { get; private set; }
    public DateTime NextCallAt { get; private set; }
    public TimeSpan? AverageTimeBetween { get; private set; }
    public TimeSpan? TimeRemaining { get; private set; }
    public List<ContentEdit> Queue { get; private set; } = [];

    public async Task<RunStopReason> RunAsync(CancellationToken cancellationToken)
    {
      _cancellationToken = cancellationToken;
      StartTime = _backend.Now;
      IsRunning = true;
      FailureCount = 0;
      FailureCountInRow = 0;
      CompletedCount = 0;
      _lastLoggedCompletedCount = 0;
      AverageTimeBetween = null;
      TimeRemaining = null;

      try
      {
        return await RunPassesAsync(cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        // Stop or Close while loading the queue or waiting on IMDb (decision 7).
        return RunStopReason.Stopped;
      }
      finally
      {
        IsRunning = false;
        NextCallAt = default;
      }
    }

    private async Task<RunStopReason> RunPassesAsync(CancellationToken cancellationToken)
    {
      while (FailureCountInRow < MAX_FAILURES_IN_ROW && !cancellationToken.IsCancellationRequested)
      {
        CurrentTitle = string.Empty;
        Queue = await BuildQueueAsync();

        // Decision 3a: nothing due ends the run instead of rebuilding the queue again at once.
        if (Queue.Count == 0)
        {
          return RunStopReason.NothingDue;
        }

        while (Queue.Count > 0 && !cancellationToken.IsCancellationRequested)
        {
          await UpdateNextAsync();

          // MovieViewerCore's exact check (decision 9): a title that takes the count past 10 does not stop the run.
          if (FailureCountInRow == MAX_FAILURES_IN_ROW)
          {
            break;
          }

          // A limited run ends with its queue, so there is no next title to wait for.
          if (Queue.Count == 0
              && _settings.MaxItemsPerRun > 0)
          {
            break;
          }

          var seconds = _settings.UseApi ? _settings.SecondsBetweenApiCalls : _random.Next(_settings.MinMinutesBetweenImdbCalls * 60, _settings.MaxMinutesBetweenImdbCalls * 60);
          NextCallAt = _backend.Now.AddSeconds(seconds);

          try
          {
            await _backend.DelayAsync(TimeSpan.FromSeconds(seconds), cancellationToken);
          }
          catch (OperationCanceledException)
          {
            return RunStopReason.Stopped;
          }
        }

        if (cancellationToken.IsCancellationRequested)
        {
          return RunStopReason.Stopped;
        }

        // Decision 10: a limited run is one queue; the other due titles wait for the next Start.
        if (_settings.MaxItemsPerRun > 0
            && FailureCountInRow < MAX_FAILURES_IN_ROW)
        {
          return RunStopReason.RunLimitDone;
        }
      }

      return cancellationToken.IsCancellationRequested ? RunStopReason.Stopped : RunStopReason.TooManyFailures;
    }

    private async Task<List<ContentEdit>> BuildQueueAsync()
    {
      var now = _backend.Now;
      var candidates = await _backend.LoadCandidatesAsync().WaitAsync(_cancellationToken);
      var movies = candidates.Where(candidate => candidate.Content.ContentType == ContentType.Movies);
      var tvShows = candidates.Where(candidate => candidate.Content.ContentType == ContentType.TVShows);
      var due = new List<ImdbUpdateCandidate>();

      bool IsDue(ImdbUpdateCandidate candidate)
      {
        return candidate.LastUpdated.AddDays(_settings.UpdateOlderThanDays) < now;
      }

      if (_settings.OnlyUpdateNewRelease)
      {
        due.AddRange(movies.Where(movie => movie.Categories.Contains(Category.NewRelease) && IsDue(movie)));
      }
      else
      {
        due.AddRange(movies.Where(IsDue));
        due.AddRange(tvShows.Where(IsDue));
      }

      due.RemoveAll(candidate => string.IsNullOrWhiteSpace(candidate.Content.ImdbLink));

      if (_settings.MaxItemsPerRun > 0)
      {
        due = due.OrderBy(candidate => candidate.LastUpdated).Take(_settings.MaxItemsPerRun).ToList();
      }

      var queue = due.Select(candidate => candidate.Content).ToList();
      Shuffle(queue);

      return queue;
    }

    private async Task UpdateNextAsync()
    {
      var content = Queue[0];

      try
      {
        Queue.RemoveAt(0);
        ResetValues();

        CurrentTitle = content.UniqueTitle;
        OldRating = content.Rating;
        OldVotes = content.Votes;
        MpaaRating = content.MpaaRating;

        if (_settings.UseApi)
        {
          await UpdateFromApiAsync(content);
        }
        else
        {
          await UpdateFromPageAsync(content);
        }
      }
      catch (OperationCanceledException) when (_cancellationToken.IsCancellationRequested)
      {
        // Stopped mid-call: put the title back untouched and let the run end.
        Queue.Insert(0, content);

        throw;
      }
      catch (HttpRequestException error) when (error.StatusCode.HasValue)
      {
        // Decision 3b: an HTTP error reply is one readable line instead of the exception's full text.
        FailAndRequeue(content, error.Message);
      }
      catch (Exception error)
      {
        FailAndRequeue(content, error.ToString());
      }
    }

    private async Task UpdateFromApiAsync(ContentEdit content)
    {
      var link = content.ImdbLink ?? string.Empty;
      var details = await _backend.GetTitleAsync(link).WaitAsync(_cancellationToken);

      if (details == null)
      {
        LogFailure(link, "API returned invalid data.");
        FailureCount++;
        FailureCountInRow++;

        return;
      }

      var currentCount = FailureCount;

      if (ImdbVoteUpdates.FillRatingAndVotes(content, details) > 0)
      {
        FailureCount++;
        LogFailure(link, "failed to retrieve rating/votes.");
      }

      if (content.Directors.Count == 0
          && ImdbVoteUpdates.FillDirectors(content, details) > 0)
      {
        FailureCount++;
        LogFailure(link, "failed to retrieve directors.");
      }

      if (content.Writers.Count == 0
          && ImdbVoteUpdates.FillWriters(content, details) > 0)
      {
        FailureCount++;
        LogFailure(link, "failed to retrieve writers.");
      }

      FailureCountInRow += FailureCount - currentCount;

      if (currentCount == FailureCount)
      {
        await CompleteAsync(content);
      }
    }

    private async Task UpdateFromPageAsync(ContentEdit content)
    {
      var imdbText = await _backend.GetPageAsync(content.ImdbLink ?? string.Empty).WaitAsync(_cancellationToken);

      if (string.IsNullOrEmpty(imdbText))
      {
        FailureCount++;
        FailureCountInRow++;

        return;
      }

      var currentCount = FailureCount;

      FailureCount += ImdbVoteUpdates.ReadRating(content, imdbText);
      FailureCount += ImdbVoteUpdates.ReadVotes(content, imdbText);

      if (content.MpaaRating == MPAARating.None
          && content.ContentType == ContentType.Movies)
      {
        FailureCount += ImdbVoteUpdates.ReadMpaaRating(content, imdbText, out var mpaaFailure);
        MpaaFailure = mpaaFailure;
      }

      FailureCountInRow += FailureCount - currentCount;

      if (currentCount == FailureCount)
      {
        await CompleteAsync(content);
      }
    }

    private async Task CompleteAsync(ContentEdit content)
    {
      await _backend.SaveAsync(content);

      NewRating = content.Rating;
      NewVotes = content.Votes;
      MpaaRating = content.MpaaRating;
      CompletedCount++;

      if (FailureCountInRow > 0)
      {
        FailureCountInRow--;
      }

      WriteCompletion();
    }

    /// <summary>
    /// MovieViewerCore wrote this from its one-second timer whenever the completed count changed; titles are at least a minute
    /// apart, so writing it at completion gives the same file.
    /// </summary>
    private void WriteCompletion()
    {
      if (CompletedCount == _lastLoggedCompletedCount)
      {
        return;
      }

      var newLine = Environment.NewLine;
      var title = string.IsNullOrEmpty(CurrentTitle) ? "none processing" : CurrentTitle;
      _backend.AppendOutput(string.Format("{1}{0}Old Rating: {2}/10{0}New Rating: {3}/10{0}Old Votes: {4}{0}New Votes: {5}{0}{0}", newLine, title, OldRating, NewRating, OldVotes.ToString("n0"), NewVotes.ToString("n0")));

      if (CompletedCount > 1)
      {
        var runtime = _backend.Now - StartTime;
        var average = new TimeSpan(runtime.Ticks / (CompletedCount - 1));
        var remaining = TimeSpan.FromSeconds(average.TotalSeconds * Queue.Count);
        AverageTimeBetween = average;
        TimeRemaining = remaining;
        _backend.AppendOutput(string.Format("tSpan1{0}, tSpan2{1}, tSpan3{2}{3}", runtime.TotalSeconds, average.TotalSeconds, remaining.TotalSeconds, newLine));
      }

      _lastLoggedCompletedCount = CompletedCount;
    }

    private void FailAndRequeue(ContentEdit content, string reason)
    {
      FailureCount++;
      FailureCountInRow++;
      LogFailure(content.ImdbLink ?? string.Empty, reason);

      if (Queue.Count > REQUEUE_POSITION)
      {
        Queue.Insert(REQUEUE_POSITION, content);
      }
      else
      {
        Queue.Insert(0, content);
      }
    }

    private void LogFailure(string imdbLink, string reason)
    {
      _backend.AppendFailure(string.Format("{0}Failed for: {1}{0}{2}{0}{0}", Environment.NewLine, imdbLink, reason));
    }

    private void ResetValues()
    {
      CurrentTitle = string.Empty;
      OldRating = 0;
      OldVotes = 0;
      NewRating = 0;
      NewVotes = 0;
      NextCallAt = default;
    }

    private void Shuffle<T>(IList<T> list)
    {
      var count = list.Count;

      while (count > 1)
      {
        count--;
        var swapIndex = _random.Next(count + 1);
        (list[swapIndex], list[count]) = (list[count], list[swapIndex]);
      }
    }
  }
}
