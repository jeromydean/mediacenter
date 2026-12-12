using MediaCenter.Common.Enums;

namespace MediaCenter.Common.Models.Utilities
{
  /// <summary>
  /// A TV show with its seasons and episode folders, as the utilities list and import it.
  /// </summary>
  public sealed class CatalogTvShow
  {
    public long Id { get; set; }
    public string UniqueTitle { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public long Year { get; init; }
    public List<CatalogTvSeason> Seasons { get; } = [];

    public string TitleWithYear => $"{Title} ({Year})";
  }

  /// <summary>
  /// A TV season. ShowTitle is the show's title column, which is what MovieViewerCore showed on the TV ownership grids.
  /// </summary>
  public sealed class CatalogTvSeason
  {
    public long Id { get; set; }
    public long TvShowId { get; set; }
    public string ShowTitle { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string DisplayLabel { get; set; } = string.Empty;
    public long Position { get; set; }
    public OwnershipType Ownership { get; set; }
    public List<string> EpisodeFolders { get; } = [];

    public string OwnershipTitle => $"{ShowTitle}  -  {Label}";
  }
}
