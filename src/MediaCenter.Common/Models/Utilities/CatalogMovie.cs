using MediaCenter.Common.Enums;

namespace MediaCenter.Common.Models.Utilities
{
  /// <summary>
  /// A movie as the utilities' grids list it.
  /// </summary>
  public sealed class CatalogMovie
  {
    public long Id { get; init; }
    public string UniqueTitle { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public long Year { get; init; }
    public OwnershipType Ownership { get; set; }
    public List<Category> Categories { get; } = [];

    /// <summary>
    /// The movie's file folders in the order dbo.GetMovie returns them; grids show the first one.
    /// </summary>
    public List<string> Folders { get; } = [];

    public bool IsInSeries { get; init; }

    public string TitleWithYear => $"{Title} ({Year})";

    public string FirstFolder => Folders.Count > 0 ? Folders[0] : string.Empty;

    /// <summary>
    /// Each folder's video type, in the same order as Folders.
    /// </summary>
    public List<VideoType> FolderVideoTypes { get; } = [];

    /// <summary>
    /// The highest-resolution folder (2160p over 1080p over 720p over 480i), the later one on a tie; the grids show it (decision 34).
    /// </summary>
    public string HighestResolutionFolder
    {
      get
      {
        var best = -1;

        for (var i = 0; i < Folders.Count; i++)
        {
          if (best < 0 || (i < FolderVideoTypes.Count && FolderVideoTypes[i] >= FolderVideoTypes[best]))
          {
            best = i;
          }
        }

        return best < 0 ? string.Empty : Folders[best];
      }
    }
  }
}
