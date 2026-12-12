namespace MediaCenter.Common.Models
{
  public sealed record CatalogView(long ContentId, bool IsTvSeason, DateTime ViewedAt, long[] ViewerIds);
}
