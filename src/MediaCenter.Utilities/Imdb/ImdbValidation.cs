using System.Text.RegularExpressions;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Utilities.Imdb
{
  /// <summary>
  /// The Validate IMDB form's text fields.
  /// </summary>
  public sealed record ImdbFields(string UniqueTitle, string Title, string ImdbLink, string Year, string Rating, string MpaaRating, string Votes, string Cast, string Languages, string Genres, string Runtime, string Directors, string Writers, string Summary);

  /// <summary>
  /// Port of MovieViewerCore's ValidateIMDB field display and ValidateFields. Kept as it was: Unique Title, IMDB, and MPAA Rating
  /// are shown but not read back, the runtime is shown and checked for TV shows only, and genres and languages are written as
  /// enum names ("SciFi", "SwissGerman").
  /// </summary>
  public static class ImdbValidation
  {
    private const int MAX_TITLE_LENGTH = 200;
    private const int MAX_SUMMARY_LENGTH = 2048;
    private const string LIST_SEPARATOR = ", ";

    public static ImdbFields ToFields(ContentEdit content)
    {
      return new ImdbFields(
        content.UniqueTitle,
        content.Title,
        content.ImdbLink ?? string.Empty,
        content.Year.ToString(),
        content.Rating.ToString(),
        MovieModel.GetDescription(content.MpaaRating),
        content.Votes.ToString(),
        string.Join(LIST_SEPARATOR, content.Cast),
        string.Join(LIST_SEPARATOR, content.Languages.Select(language => language.ToString())),
        string.Join(LIST_SEPARATOR, content.Genres.Select(genre => genre.ToString())),
        content.ContentType == ContentType.TVShows ? content.Runtime.ToString() : string.Empty,
        string.Join(LIST_SEPARATOR, content.Directors),
        string.Join(LIST_SEPARATOR, content.Writers),
        content.Summary ?? string.Empty);
    }

    /// <summary>
    /// Copies the fields back into the content and returns MovieViewerCore's exception text (empty when valid).
    /// As in MovieViewerCore, fields that pass are applied even when another field fails.
    /// </summary>
    public static (bool Valid, string Exceptions) Apply(ContentEdit content, ImdbFields fields)
    {
      var exceptions = string.Empty;
      var valid = true;

      void Fail(string message)
      {
        exceptions += Environment.NewLine + message;
        valid = false;
      }

      if (content.ContentType == ContentType.TVShows)
      {
        if (long.TryParse(fields.Runtime, out var runtime) && runtime > 0)
        {
          content.Runtime = runtime;
        }
        else
        {
          Fail("Invalid Runtime");
        }
      }

      if (fields.Title.Length > MAX_TITLE_LENGTH)
      {
        Fail("Title too long");
      }
      else
      {
        content.Title = fields.Title.Trim();
      }

      if (fields.Summary.Length > MAX_SUMMARY_LENGTH)
      {
        Fail("Summary too long");
      }
      else
      {
        content.Summary = fields.Summary.Trim();
      }

      if (long.TryParse(fields.Year, out var year) && year > 0)
      {
        content.Year = year;
      }
      else
      {
        Fail("Invalid Year");
      }

      if (long.TryParse(fields.Votes, out var votes))
      {
        content.Votes = votes;
      }
      else
      {
        Fail("Invalid Votes");
      }

      if (decimal.TryParse(fields.Rating, out var rating))
      {
        content.Rating = rating;
      }
      else
      {
        Fail("Invalid Rating");
      }

      ReplaceNames(content.Cast, fields.Cast);
      ReplaceNames(content.Directors, fields.Directors);
      ReplaceNames(content.Writers, fields.Writers);

      if (!TryReplaceEnums(content.Genres, fields.Genres))
      {
        Fail("Invalid Genres");
      }

      if (!TryReplaceEnums(content.Languages, fields.Languages))
      {
        Fail("Invalid Languages");
      }

      return (valid, exceptions);
    }

    private static void ReplaceNames(List<string> target, string text)
    {
      target.Clear();
      target.AddRange(Regex.Split(text, ",").Select(item => item.Trim()));
    }

    private static bool TryReplaceEnums<T>(List<T> target, string text) where T : struct, Enum
    {
      target.Clear();

      try
      {
        foreach (var item in Regex.Split(text, ","))
        {
          target.Add(Enum.Parse<T>(item.Trim()));
        }

        return true;
      }
      catch
      {
        return false;
      }
    }
  }
}
