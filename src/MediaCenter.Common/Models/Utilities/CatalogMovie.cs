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
  }
}
