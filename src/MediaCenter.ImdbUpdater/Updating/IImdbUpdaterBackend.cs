using MediaCenter.Common.Imdb;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.ImdbUpdater.Updating
{
  /// <summary>
  /// Everything the run loop does outside itself (database, IMDb, log files, waiting, the clock), so tests can replace it.
  /// </summary>
  public interface IImdbUpdaterBackend
  {
    DateTime Now { get; }

    Task<IReadOnlyList<ImdbUpdateCandidate>> LoadCandidatesAsync();

    Task SaveAsync(ContentEdit content);

    Task<ImdbTitleDetails?> GetTitleAsync(string imdbLink);

    Task<string> GetPageAsync(string imdbLink);

    Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken);

    void AppendOutput(string text);

    void AppendFailure(string text);
  }
}
