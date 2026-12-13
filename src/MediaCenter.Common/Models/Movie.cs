namespace MediaCenter.Common.Models
{
  public class Movie
  {
    public long id { get; set; }
    public string unique_movie_title { get; set; }
    public string title { get; set; }
    public long year { get; set; }
    public string? imdb_link { get; set; }
    public decimal rating { get; set; }
    public long votes { get; set; }
    public string? summary { get; set; }
    public DateTime last_update_date { get; set; }
    public long own_this_movie { get; set; }
    public long? mpaa_rating_id { get; set; }

    public List<MovieCast> Cast { get; set; } = new List<MovieCast>();
  }
}