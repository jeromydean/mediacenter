namespace MediaCenter.Common.Models
{
  public class MovieCast
  {
    public long movie_id { get; set; }
    public string actor_name { get; set; }

    /// <summary>
    /// The IMDb person id ("nm1176985"), or "0" when it isn't known yet.
    /// </summary>
    public string imdb_id { get; set; } = "0";
  }
}