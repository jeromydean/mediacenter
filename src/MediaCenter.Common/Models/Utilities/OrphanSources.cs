namespace MediaCenter.Common.Models.Utilities
{
  public sealed record MovieDirectory(long Id, string Folder, string FilePath);

  /// <summary>
  /// dbo.GetTVDirectories, keyed the way MovieViewerCore's orphan check matches folders on disk.
  /// TvShowSeasons is keyed by unique show title + season label.
  /// </summary>
  public sealed class TvDirectories
  {
    public Dictionary<string, long> TvShows { get; } = [];
    public Dictionary<string, long> TvShowSeasons { get; } = [];
    public Dictionary<string, long> TvShowFileFolders { get; } = [];
    public Dictionary<string, long> TvShowFileFilePaths { get; } = [];
  }
}
