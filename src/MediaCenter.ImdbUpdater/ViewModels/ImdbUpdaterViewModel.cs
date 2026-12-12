using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaCenter.Common.Models;
using MediaCenter.ImdbUpdater.Updating;

namespace MediaCenter.ImdbUpdater.ViewModels
{
  /// <summary>
  /// MovieViewerCore's AutoIMDBVoteUpdater form: the same labels and wording, refreshed every second while a run is going.
  /// Start becomes Stop while running (decision 7).
  /// </summary>
  public sealed partial class ImdbUpdaterViewModel : ObservableObject
  {
    private readonly ImdbUpdateRunner _runner;
    private readonly IImdbUpdaterBackend _backend;
    private readonly DispatcherTimer _timer;
    private CancellationTokenSource? _cancellation;

    [ObservableProperty]
    private string _failureCountText = "Failure Count: 0";

    [ObservableProperty]
    private string _currentMovieText = "Current Movie: ";

    [ObservableProperty]
    private string _oldRatingText = "Old Rating:";

    [ObservableProperty]
    private string _oldVotesText = "Votes:";

    [ObservableProperty]
    private string _newRatingText = "New Rating:";

    [ObservableProperty]
    private string _newVotesText = "Votes:";

    [ObservableProperty]
    private string _mpaaRatingText = "MPAA Rating:";

    [ObservableProperty]
    private string _mpaaFailedText = "MPAA Failed:";

    [ObservableProperty]
    private string _completedCountText = "Completed Count: 0";

    [ObservableProperty]
    private string _queueCountText = "Queue Count: 0";

    [ObservableProperty]
    private string _nextInText = "Next in: 0 mins, 0 secs";

    [ObservableProperty]
    private string _runtimeText = "Runtime: 000 days, 00 hours, 00 mins, 00 secs";

    [ObservableProperty]
    private string _averageTimeText = "Avg Time Between: 0 mins, 00 secs";

    [ObservableProperty]
    private string _timeRemainingText = "Time Remaining: 000 days, 00 hours, 00 mins, 00 secs";

    [ObservableProperty]
    private string _statusText = string.Empty;

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private bool _isStopped;

    [ObservableProperty]
    private string _stopNote = string.Empty;

    public ImdbUpdaterViewModel(IImdbUpdaterBackend backend, ImdbUpdaterSettings settings)
    {
      _backend = backend;
      _runner = new ImdbUpdateRunner(backend, settings);
      _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
      _timer.Tick += (_, _) => Refresh();
    }

    public string StartStopText => IsRunning ? "Stop" : "Start";

    partial void OnIsRunningChanged(bool value)
    {
      OnPropertyChanged(nameof(StartStopText));
    }

    // The same button stops a running run, so the command must accept a second press while the first is still running.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task StartStop()
    {
      if (IsRunning)
      {
        _cancellation?.Cancel();

        return;
      }

      _cancellation = new CancellationTokenSource();
      IsRunning = true;
      IsStopped = false;
      StopNote = string.Empty;
      _timer.Start();

      RunStopReason reason;

      try
      {
        var running = _runner.RunAsync(_cancellation.Token);
        Refresh();
        reason = await running;
      }
      catch (Exception error)
      {
        // Loading the queue failed (for example, no database connection).
        reason = RunStopReason.Stopped;
        StopNote = error.Message;
      }

      _timer.Stop();
      Refresh();
      IsRunning = false;
      IsStopped = true;

      if (string.IsNullOrEmpty(StopNote))
      {
        StopNote = reason switch
        {
          RunStopReason.NothingDue => "Nothing due",
          RunStopReason.RunLimitDone => "Run limit reached",
          RunStopReason.TooManyFailures => "Too many failures",
          RunStopReason.DatasetsDone => "All titles updated",
          _ => string.Empty
        };
      }

      _cancellation.Dispose();
      _cancellation = null;
    }

    /// <summary>
    /// Window closing: stops the run at once, including during the wait between titles.
    /// </summary>
    public void Shutdown()
    {
      _cancellation?.Cancel();
      _timer.Stop();
    }

    private void Refresh()
    {
      var runner = _runner;
      var title = string.IsNullOrEmpty(runner.CurrentTitle) ? "none processing" : runner.CurrentTitle;
      var secondsBeforeNext = runner.NextCallAt == default ? 0 : Math.Max(0, (int)Math.Ceiling((runner.NextCallAt - _backend.Now).TotalSeconds));
      var runtime = _backend.Now - runner.StartTime;

      FailureCountText = string.Format("Failure Count [Row/Total]: {0}/{1}", runner.FailureCountInRow, runner.FailureCount);
      CurrentMovieText = string.Format("Current Movie: {0}", title);
      OldRatingText = string.Format("Old Rating: {0:0.0}/10", runner.OldRating);
      OldVotesText = string.Format("Votes: {0:n0}", runner.OldVotes);
      NewRatingText = string.Format("New Rating: {0:0.0}/10", runner.NewRating);
      NewVotesText = string.Format("Votes: {0:n0}", runner.NewVotes);
      MpaaRatingText = string.Format("MPAA Rating: {0}", MovieModel.GetDescription(runner.MpaaRating));
      // Only MovieViewerCore's page scraping reported an unrecognized MPAA rating; page scraping was removed (D1).
      MpaaFailedText = string.Empty;
      StatusText = runner.Status;
      CompletedCountText = string.Format("Completed Count: {0:n0}", runner.CompletedCount);
      QueueCountText = string.Format("Queue Count: {0:n0}", runner.Queue.Count);
      NextInText = string.Format("Next in: {0} mins, {1} secs", secondsBeforeNext / 60, secondsBeforeNext % 60);
      RuntimeText = string.Format("Runtime: {0} days, {1} hours, {2} mins, {3} secs", runtime.Days, runtime.Hours, runtime.Minutes, runtime.Seconds);

      if (runner.AverageTimeBetween is { } average)
      {
        AverageTimeText = string.Format("Avg Time Between: {0} mins, {1} secs", average.Minutes, average.Seconds);
      }

      if (runner.TimeRemaining is { } remaining)
      {
        TimeRemainingText = string.Format("Time Remaining: {0} days, {1} hours, {2} mins, {3} secs", remaining.Days, remaining.Hours, remaining.Minutes, remaining.Seconds);
      }
    }
  }
}
