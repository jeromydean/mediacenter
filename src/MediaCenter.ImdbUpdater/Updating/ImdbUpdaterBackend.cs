using System.IO;
using MediaCenter.Common.Imdb;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.ImdbUpdater.Updating
{
  /// <summary>
  /// The real backend: MediaCenter's database, the RapidAPI client or the IMDb page, and MovieViewerCore's two log files,
  /// appended in the working folder (decision 6).
  /// </summary>
  public sealed class ImdbUpdaterBackend : IImdbUpdaterBackend
  {
    private const string OUTPUT_FILE = "_auto_imdb_output.txt";
    private const string FAILURE_FILE = "_failure_reasons.txt";

    private readonly IUtilitiesService _service;
    private readonly ImdbApiClient _apiClient;

    public ImdbUpdaterBackend(IUtilitiesService service, ImdbUpdaterSettings settings)
    {
      _service = service;
      _apiClient = new ImdbApiClient(settings.ImdbApiKey);
    }

    public DateTime Now => DateTime.Now;

    public Task<IReadOnlyList<ImdbUpdateCandidate>> LoadCandidatesAsync()
    {
      return _service.GetImdbUpdateCandidates();
    }

    public Task SaveAsync(ContentEdit content)
    {
      return _service.SaveContent(content);
    }

    public Task<ImdbTitleDetails?> GetTitleAsync(string imdbLink)
    {
      return _apiClient.GetTitleAsync(imdbLink);
    }

    public Task<string> GetPageAsync(string imdbLink)
    {
      return ImdbPageScraper.DownloadPageAsync(imdbLink);
    }

    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
      return Task.Delay(delay, cancellationToken);
    }

    public void AppendOutput(string text)
    {
      File.AppendAllText(OUTPUT_FILE, text);
    }

    public void AppendFailure(string text)
    {
      File.AppendAllText(FAILURE_FILE, text);
    }
  }
}
