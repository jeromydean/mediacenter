namespace MediaCenter.Common.Models.Utilities
{
  /// <summary>
  /// One cast row: the actor's name and IMDb person id ("nm1176985"). Rows saved before ids were kept, and names typed by
  /// hand, have UNKNOWN_IMDB_ID, the column's default.
  /// </summary>
  public sealed record CastMember(string Name, string ImdbId)
  {
    public const string UNKNOWN_IMDB_ID = "0";

    public CastMember(string name)
      : this(name, UNKNOWN_IMDB_ID)
    {
    }

    public bool HasImdbId => ImdbId != UNKNOWN_IMDB_ID;
  }
}
