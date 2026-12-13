using MediaCenter.Common.Enums;

namespace MediaCenter.Common.Models.Utilities
{
  /// <summary>
  /// A movie or TV show loaded in full for the Auto IMDB Updater, with what its queue filters on.
  /// </summary>
  public sealed class ImdbUpdateCandidate
  {
    public required ContentEdit Content { get; init; }
    public DateTime LastUpdated { get; init; }
    public IReadOnlyList<Category> Categories { get; init; } = [];
  }
}
