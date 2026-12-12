using System.Configuration;

namespace MediaCenter.Utilities
{
  /// <summary>
  /// App.config settings, read the way MovieViewerCore's MovieUtilities read them: ';'-separated lists with each entry trimmed.
  /// </summary>
  public sealed class UtilitiesSettings
  {
    public string ContentImageFolderLocation { get; init; } = string.Empty;
    public string UserImageFolderLocation { get; init; } = string.Empty;
    public IReadOnlyList<string> MovieFolders { get; init; } = [];
    public IReadOnlyList<string> TvShowFolders { get; init; } = [];
    public IReadOnlyList<string> RipTypes { get; init; } = [];
    public IReadOnlyList<string> VideoExtensions { get; init; } = [];
    public bool UseApi { get; init; }
    public string ImdbApiKey { get; init; } = string.Empty;

    public static UtilitiesSettings Load()
    {
      var settings = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None).AppSettings.Settings;

      string Read(string key)
      {
        return settings[key]?.Value ?? throw new ConfigurationErrorsException($"App.config is missing the '{key}' setting.");
      }

      return new UtilitiesSettings
      {
        ContentImageFolderLocation = Read("ContentImageFolderLocation"),
        UserImageFolderLocation = Read("UserImageFolderLocation"),
        MovieFolders = SplitList(Read("MovieFolders")),
        TvShowFolders = SplitList(Read("TVShowFolders")),
        RipTypes = SplitList(Read("RipTypes")),
        VideoExtensions = SplitList(Read("VideoExtensions")),
        UseApi = Convert.ToBoolean(Read("UseAPI")),
        ImdbApiKey = settings["ImdbApiKey"]?.Value ?? string.Empty
      };
    }

    internal static IReadOnlyList<string> SplitList(string value)
    {
      return value.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(entry => entry.Trim()).ToArray();
    }
  }
}
