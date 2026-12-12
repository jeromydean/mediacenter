using System.Configuration;

namespace MediaCenter.ImdbUpdater
{
  /// <summary>
  /// App.config settings: the ones MovieViewerCore's AutoIMDBVoteUpdater read (decision 5), the RapidAPI key, and MaxItemsPerRun (decision 10).
  /// </summary>
  public sealed class ImdbUpdaterSettings
  {
    public int MinMinutesBetweenImdbCalls { get; init; }
    public int MaxMinutesBetweenImdbCalls { get; init; }
    public int SecondsBetweenApiCalls { get; init; }
    public bool OnlyUpdateNewRelease { get; init; }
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

      return new ImdbUpdaterSettings
      {
        MinMinutesBetweenImdbCalls = Convert.ToInt32(Read("MinMinutesBetweenIMDBCalls")),
        MaxMinutesBetweenImdbCalls = Convert.ToInt32(Read("MaxMinutesBetweenIMDBCalls")),
        SecondsBetweenApiCalls = Convert.ToInt32(Read("SecondsBetweenAPICalls")),
        OnlyUpdateNewRelease = Convert.ToBoolean(Read("OnlyUpdateNewRelease")),
        UseApi = Convert.ToBoolean(Read("UseAPI")),
        UpdateOlderThanDays = Convert.ToInt32(Read("UpdateOlderThanXXDays")),
        MaxItemsPerRun = string.IsNullOrWhiteSpace(maxItems) ? 0 : Convert.ToInt32(maxItems),
        ImdbApiKey = settings["ImdbApiKey"]?.Value ?? string.Empty
      };
    }
  }
}
