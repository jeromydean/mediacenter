namespace MediaCenter.Utilities.Imdb
{
  /// <summary>
  /// The imdb236.p.rapidapi.com title response, as MovieViewerCore's IMDBAPI read it (only the fields it used).
  /// </summary>
  public sealed class ImdbTitleDetails
  {
    public string? PrimaryTitle { get; set; }
    public string? Description { get; set; }
    public string? ContentRating { get; set; }
    public List<string> SpokenLanguages { get; set; } = [];
    public List<string> Genres { get; set; } = [];
    public int? RuntimeMinutes { get; set; }
    public double? AverageRating { get; set; }
    public int? NumVotes { get; set; }
    public List<ImdbPerson> Directors { get; set; } = [];
    public List<ImdbPerson> Writers { get; set; } = [];
    public List<ImdbCastMember> Cast { get; set; } = [];
  }

  public sealed class ImdbPerson
  {
    public string? FullName { get; set; }
  }

  public sealed class ImdbCastMember
  {
    public string? FullName { get; set; }
    public string? Job { get; set; }
  }
}
