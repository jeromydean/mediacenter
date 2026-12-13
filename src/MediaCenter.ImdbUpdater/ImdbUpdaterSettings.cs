using System.Configuration;

namespace MediaCenter.ImdbUpdater
{
  /// <summary>
  /// App.config settings: the ones MovieViewerCore's AutoIMDBVoteUpdater read (decision 5) except the page-scraping waits, the RapidAPI key, and MaxItemsPerRun (decision 10).
  /// </summary>
  public sealed class ImdbUpdaterSettings
  {
    public int SecondsBetweenApiCalls { get; init; }

    /// <summary>
    /// Datasets runs: seconds to wait between titles after the files are read (decision D8); 0 means no wait.
    /// </summary>
    public int SecondsBetweenDatasetUpdates { get; init; }

    public bool OnlyUpdateNewRelease { get; init; }

    /// <summary>
    /// True: the RapidAPI IMDb service. False: IMDb's data files (page scraping was removed, decision D1).
    /// </summary>
    public bool UseApi { get; init; }

    public int UpdateOlderThanDays { get; init; }

    /// <summary>
    /// 0 means no limit.
    /// </summary>
    public int MaxItemsPerRun { get; init; }

    public string ImdbApiKey { get; init; } = string.Empty;

    public static ImdbUpdaterSettings Load()
    {
      var settings = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None).AppSettings.Settings;

      string Read(string key)
      {
        return settings[key]?.Value ?? throw new ConfigurationErrorsException($"App.config is missing the '{key}' setting.");
      }

      var maxItems = settings["MaxItemsPerRun"]?.Value;
      var datasetSeconds = settings["SecondsBetweenDatasetUpdates"]?.Value;

      return new ImdbUpdaterSettings
      {
        SecondsBetweenApiCalls = Convert.ToInt32(Read("SecondsBetweenAPICalls")),
        SecondsBetweenDatasetUpdates = string.IsNullOrWhiteSpace(datasetSeconds) ? 0 : Convert.ToInt32(datasetSeconds),
        OnlyUpdateNewRelease = Convert.ToBoolean(Read("OnlyUpdateNewRelease")),
        UseApi = Convert.ToBoolean(Read("UseAPI")),
        UpdateOlderThanDays = Convert.ToInt32(Read("UpdateOlderThanXXDays")),
        MaxItemsPerRun = string.IsNullOrWhiteSpace(maxItems) ? 0 : Convert.ToInt32(maxItems),
        ImdbApiKey = settings["ImdbApiKey"]?.Value ?? string.Empty
      };
    }
  }
}
