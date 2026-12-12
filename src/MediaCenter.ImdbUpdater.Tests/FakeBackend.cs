using MediaCenter.Common.Enums;
using MediaCenter.Common.Imdb;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.ImdbUpdater.Updating;

namespace MediaCenter.ImdbUpdater.Tests
{
  /// <summary>
  /// In-memory backend: a fixed clock that the waits move forward, recorded saves, logs and waits, and scripted IMDb replies.
  /// </summary>
  internal sealed class FakeBackend : IImdbUpdaterBackend
  {
    public static readonly DateTime START = new(2026, 12, 12, 9, 0, 0);

    public DateTime Now { get; private set; } = START;
    public List<ImdbUpdateCandidate> Candidates { get; } = [];
    public List<ContentEdit> Saved { get; } = [];
    public List<string> Output { get; } = [];
    public List<string> Failures { get; } = [];
    public List<TimeSpan> Delays { get; } = [];
    public List<string> Requests { get; } = [];
    public Func<string, ImdbTitleDetails?> Api { get; set; } = _ => Details();
    public Action? OnDelay { get; set; }

    public static ImdbTitleDetails Details(double? rating = 7.5, int? votes = 1234, string[]? directors = null, string[]? writers = null)
    {
      var details = new ImdbTitleDetails { AverageRating = rating, NumVotes = votes };
      details.Directors.AddRange((directors ?? ["Dir One"]).Select(name => new ImdbPerson { FullName = name }));
      details.Writers.AddRange((writers ?? ["Writer One"]).Select(name => new ImdbPerson { FullName = name }));

      return details;
    }

    public ImdbUpdateCandidate AddMovie(string uniqueTitle, int daysOld, string? link = "http://www.imdb.com/title/tt0000001/", bool newRelease = false, bool hasCredits = true)
    {
      var content = new ContentEdit
      {
        Id = Candidates.Count + 1,
        ContentType = ContentType.Movies,
        UniqueTitle = uniqueTitle,
        ImdbLink = link,
        Rating = 6.0m,
        Votes = 100
      };

      if (hasCredits)
      {
        content.Directors.Add("Existing Director");
        content.Writers.Add("Existing Writer");
      }

      var candidate = new ImdbUpdateCandidate
      {
        Content = content,
        LastUpdated = START.AddDays(-daysOld),
        Categories = newRelease ? [Category.NewRelease] : []
      };
      Candidates.Add(candidate);

      return candidate;
    }

    public ImdbUpdateCandidate AddTvShow(string uniqueTitle, int daysOld)
    {
      var candidate = AddMovie(uniqueTitle, daysOld);
      candidate.Content.ContentType = ContentType.TVShows;

      return candidate;
    }

    public Task<IReadOnlyList<ImdbUpdateCandidate>> LoadCandidatesAsync()
    {
      // The real loader returns fresh rows, so a saved title is no longer due on the next pass.
      IReadOnlyList<ImdbUpdateCandidate> fresh = Candidates.Select(candidate => new ImdbUpdateCandidate
      {
        Content = candidate.Content,
        LastUpdated = Saved.Contains(candidate.Content) ? Now : candidate.LastUpdated,
        Categories = candidate.Categories
      }).ToArray();

      return Task.FromResult(fresh);
    }

    public Action<ContentEdit>? OnSave { get; set; }

    public Task SaveAsync(ContentEdit content)
    {
      OnSave?.Invoke(content);
      Saved.Add(content);

      return Task.CompletedTask;
    }

    /// <summary>
    /// When set, GetTitleAsync returns this task (for example one that never completes) instead of calling Api.
    /// </summary>
    public Task<ImdbTitleDetails?>? PendingApiCall { get; set; }

    public Task<ImdbTitleDetails?> GetTitleAsync(string imdbLink)
    {
      Requests.Add(imdbLink);

      return PendingApiCall ?? Task.FromResult(Api(imdbLink));
    }

    public ImdbDatasetData Datasets { get; set; } = new();
    public List<(string[] TitleIds, string[] MissingCrew)> DatasetLoads { get; } = [];

    public Task<ImdbDatasetData> LoadDatasetsAsync(IReadOnlyCollection<string> titleIds, IReadOnlyCollection<string> titleIdsMissingCrew, IProgress<string> status, CancellationToken cancellationToken)
    {
      DatasetLoads.Add((titleIds.ToArray(), titleIdsMissingCrew.ToArray()));
      status.Report("Reading title.ratings.tsv.gz...");

      return Task.FromResult(Datasets);
    }

    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
      Delays.Add(delay);
      Now += delay;
      OnDelay?.Invoke();
      cancellationToken.ThrowIfCancellationRequested();

      return Task.CompletedTask;
    }

    public void AppendOutput(string text)
    {
      Output.Add(text);
    }

    public void AppendFailure(string text)
    {
      Failures.Add(text);
    }
  }
}
