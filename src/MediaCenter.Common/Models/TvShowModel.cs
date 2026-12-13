namespace MediaCenter.Common.Models
{
  public sealed record TvShowModel(MovieModel Cover, IReadOnlyList<MovieModel> Seasons);

  public sealed record TvSeason(long Id, string? Label, Uri ImageUri, long Ownership);
}
