using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Common.Imdb
{
  /// <summary>
  /// The API field updates MovieViewerCore's AutoIMDBVoteUpdater made (IMDBAPI.GetIMDBRatingVotes, GetDirectors, GetWriters),
  /// each returning its failure count (0 or 1) as MovieViewerCore did.
  /// </summary>
  public static class ImdbVoteUpdates
  {
    public static int FillRatingAndVotes(ContentEdit content, ImdbTitleDetails details)
    {
      if (details.AverageRating.HasValue)
      {
        content.Rating = (decimal)details.AverageRating.Value;
      }
      else
      {
        return 1;
      }

      if (details.NumVotes.HasValue)
      {
        content.Votes = details.NumVotes.Value;

        return 0;
      }

      return 1;
    }

    public static int FillDirectors(ContentEdit content, ImdbTitleDetails details)
    {
      FillNames(content.Directors, details.Directors.Select(director => director.FullName));

      return content.Directors.Count > 0 ? 0 : 1;
    }

    public static int FillWriters(ContentEdit content, ImdbTitleDetails details)
    {
      FillNames(content.Writers, details.Writers.Select(writer => writer.FullName));

      return content.Writers.Count > 0 ? 0 : 1;
    }

    private static void FillNames(List<string> target, IEnumerable<string?> names)
    {
      var list = names.ToList();

      if (list.Count == 0)
      {
        return;
      }

      target.Clear();

      // MovieViewerCore added every name; a missing name is skipped here because the save cannot store a null name.
      target.AddRange(list.OfType<string>());
    }
  }
}
