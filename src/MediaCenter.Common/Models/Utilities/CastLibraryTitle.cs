using MediaCenter.Common.Enums;

namespace MediaCenter.Common.Models.Utilities
{
  /// <summary>
  /// A movie or TV show in the library that has the given actor in its cast (dbo.GetCastLibraryTitles). ActorName and ImdbId
  /// are the actor as they were asked for, so results can be matched back to the cast picker's rows.
  /// </summary>
  public sealed record CastLibraryTitle(string ActorName, string ImdbId, ContentType ContentType, long Id, string Title, long Year, decimal Rating, long Votes);
}
