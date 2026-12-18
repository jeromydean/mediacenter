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
    /// TV shows: the show's runtime, edited and saved. Movies: the first movie file's runtime, read-only, as MovieViewerCore's Movie.Runtime was.
    /// </summary>
    public long Runtime { get; set; }

    /// <summary>
    /// TV shows only: the first episode's runtime in minutes (lowest-position season, then label, then first episode folder),
    /// used by Next 10 IMDB when IMDb reports no runtime (decision 29).
    /// </summary>
    public long FirstEpisodeRuntime { get; set; }

    public List<Genre> Genres { get; } = [];
    public List<Language> Languages { get; } = [];
    public List<CastMember> Cast { get; } = [];

    /// <summary>
    /// Every actor IMDb listed for the title, in billing order, from the last IMDb fill. Not saved; the cast picker offers
    /// these, and Cast holds the ones chosen.
    /// </summary>
    public List<CastMember> ImdbCast { get; } = [];
    public List<string> Directors { get; } = [];
    public List<string> Writers { get; } = [];

    public string TitleWithYear => $"{Title} ({Year})";
  }
}
