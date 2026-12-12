namespace MediaCenter.Common.Models.Utilities
{
  public sealed record MoviePosition(long MovieId, long Position);

  /// <summary>
  /// A movie series and its ordered movies.
  /// </summary>
  public sealed class MovieSeriesEdit
  {
    public long Id { get; set; }
    public string SeriesTitle { get; set; } = string.Empty;
    public List<MoviePosition> Positions { get; } = [];
  }
}
