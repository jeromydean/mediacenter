using MediaCenter.Common.Enums;

namespace MediaCenter.Common.Models.Utilities
{
  /// <summary>
  /// A movie or TV show as the utilities edit and save it (IMDb fill, Validate IMDB, import).
  /// </summary>
  public sealed class ContentEdit
  {
    public long Id { get; set; }
    public ContentType ContentType { get; set; }
    public string UniqueTitle { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public long Year { get; set; }
    public string? ImdbLink { get; set; }
    public decimal Rating { get; set; }
    public long Votes { get; set; }
    public MPAARating MpaaRating { get; set; }
    public string? Summary { get; set; }

    /// <summary>
    /// Saved for TV shows only, as in MovieViewerCore.
    /// </summary>
    public long Runtime { get; set; }

    public List<Genre> Genres { get; } = [];
    public List<Language> Languages { get; } = [];
    public List<string> Cast { get; } = [];
    public List<string> Directors { get; } = [];
    public List<string> Writers { get; } = [];

    public string TitleWithYear => $"{Title} ({Year})";
  }
}
