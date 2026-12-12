using System.Text.RegularExpressions;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Common.Imdb
{
  /// <summary>
  /// The field updates MovieViewerCore's AutoIMDBVoteUpdater made, each returning its failure count (0 or 1) as MovieViewerCore
  /// did. API: IMDBAPI.GetIMDBRatingVotes, GetDirectors, GetWriters. Page: Utilities.GetIMDBRating, GetIMDBVotes, GetMPAARating.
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

    public static int ReadRating(ContentEdit content, string imdbText)
    {
      var result = Regex.Split(imdbText, "AggregateRating\"");

      if (result.Length > 1)
      {
        result = Regex.Split(result[1], "ratingValue\":");

        if (result.Length > 1)
        {
          try
          {
            var rating = result[1].Substring(0, result[1].IndexOf("}", StringComparison.CurrentCulture));

            if (rating.Length == 1)
            {
              rating += ".0";
            }

            content.Rating = decimal.Parse(rating);

            return 0;
          }
          catch
          {
          }
        }
      }

      return 1;
    }

    public static int ReadVotes(ContentEdit content, string imdbText)
    {
      var result = Regex.Split(imdbText, "ratingCount\":");

      if (result.Length > 1)
      {
        try
        {
          var votes = result[1].Substring(0, result[1].IndexOf(",", StringComparison.CurrentCulture));
          content.Votes = long.Parse(Regex.Replace(votes, "[^0-9]", ""));

          return 0;
        }
        catch
        {
        }
      }

      return 1;
    }

    /// <summary>
    /// An unrecognized rating still counts as success, with the value returned in failedValue, as in MovieViewerCore.
    /// </summary>
    public static int ReadMpaaRating(ContentEdit content, string imdbText, out string failedValue)
    {
      failedValue = string.Empty;
      var result = Regex.Split(imdbText, "contentRating");

      if (result.Length > 1)
      {
        result = Regex.Split(result[1], "\",");

        try
        {
          var rating = result[0].Substring(result[0].LastIndexOf("\"", StringComparison.CurrentCulture) + 1);

          switch (rating)
          {
            case "G":
            case "TV-G":
              content.MpaaRating = MPAARating.G;
              break;

            case "PG":
            case "TV-PG":
            case "TV-Y":
            case "TV-Y7":
            case "TV-Y7-FV":
              content.MpaaRating = MPAARating.PG;
              break;

            case "PG-13":
            case "TV-14":
              content.MpaaRating = MPAARating.PG13;
              break;

            case "R":
            case "TV-MA":
              content.MpaaRating = MPAARating.R;
              break;

            case "NC-17":
              content.MpaaRating = MPAARating.NC17;
              break;

            case "Not Rated":
              content.MpaaRating = MPAARating.NR;
              break;

            default:
              failedValue = rating;
              break;
          }

          return 0;
        }
        catch
        {
        }
      }

      return 1;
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
