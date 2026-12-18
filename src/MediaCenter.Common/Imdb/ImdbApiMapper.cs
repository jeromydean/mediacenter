using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Common.Imdb
{
  /// <summary>
  /// Port of MovieViewerCore's IMDBAPI field mappers and FillImdbContentContainer's error text, pinned by golden-master tests.
  /// Kept: an empty IMDb list leaves the existing values, unknown genres clear the list, unknown language codes are skipped,
  /// and a movie's runtime is never replaced (it comes from its first file). Added (decision 29): a TV show with no IMDb
  /// runtime uses its first episode's runtime.
  /// </summary>
  public static class ImdbApiMapper
  {
    private static readonly Dictionary<string, Language> LANGUAGE_MAP = new(StringComparer.OrdinalIgnoreCase)
    {
      ["zh"] = Language.Chinese,
      ["da"] = Language.Danish,
      ["nl"] = Language.Dutch,
      ["en"] = Language.English,
      ["fr"] = Language.French,
      ["de"] = Language.German,
      ["he"] = Language.Hebrew,
      ["hi"] = Language.Hindi,
      ["is"] = Language.Icelandic,
      ["it"] = Language.Italian,
      ["ja"] = Language.Japanese,
      ["ko"] = Language.Korean,
      ["no"] = Language.Norwegian,
      ["pt"] = Language.Portuguese,
      ["ru"] = Language.Russian,
      ["es"] = Language.Spanish,
      ["sv"] = Language.Swedish,
      ["th"] = Language.Thai,
      ["tr"] = Language.Turkish,
      ["nv"] = Language.Navajo,
      ["ur"] = Language.Urdu,
      ["ar"] = Language.Arabic,
      ["el"] = Language.Greek,
      ["fi"] = Language.Finnish,
      ["wo"] = Language.Wolof,
      ["uk"] = Language.Ukrainian,
      ["fa"] = Language.Persian,
      ["sq"] = Language.Albanian,
      ["hu"] = Language.Hungarian,
      ["la"] = Language.Latin,
      ["af"] = Language.Afrikaans,
      ["id"] = Language.Indonesian,
      ["ro"] = Language.Romanian,
      ["kl"] = Language.Greenlandic,
      ["ps"] = Language.Pashtu,
      ["km"] = Language.CentralKhmer,
      ["pl"] = Language.Polish,
      ["lt"] = Language.Lithuanian,
      ["vi"] = Language.Vietnamese,
      ["cs"] = Language.Czech,
      ["be"] = Language.Belarusian,
      ["et"] = Language.Estonian,
      ["ka"] = Language.Georgian,
      ["yi"] = Language.Yiddish,
      ["sw"] = Language.Swahili,
      ["bg"] = Language.Bulgarian,
      ["sr"] = Language.Serbian,
      ["sa"] = Language.Sanskrit,
      ["bo"] = Language.Tibetan,
      ["sk"] = Language.Slovak,
      ["hr"] = Language.Croatian,
      ["pa"] = Language.Punjabi,
      ["sl"] = Language.Slovenian,
      ["zu"] = Language.Zulu,
      ["ny"] = Language.Nyanja,
      ["xh"] = Language.Xhosa,
      ["st"] = Language.Sotho,
      ["ms"] = Language.Malay,
      ["tl"] = Language.Tagalog,
      ["ne"] = Language.Nepali,
      ["si"] = Language.Sinhala,
      ["mi"] = Language.Maori,
      ["hy"] = Language.Armenian,
      ["bs"] = Language.Bosnian,
      ["my"] = Language.Burmese,
      ["iu"] = Language.Inuktitut,
      ["mk"] = Language.Macedonian,
      ["gd"] = Language.Gaelic
    };

    /// <summary>
    /// Fills the content from the API response and returns MovieViewerCore's error text (empty when every field was found).
    /// </summary>
    public static string Fill(ContentEdit content, ImdbTitleDetails? details)
    {
      if (details == null)
      {
        return "Failed to retrieve IMDB Content.";
      }

      var errorText = string.Empty;

      if (!MapRatingAndVotes(content, details))
      {
        errorText += Environment.NewLine + "Failed to retrieve Rating/Votes.";
      }

      if (!MapGenres(content, details))
      {
        errorText += Environment.NewLine + "Failed to retrieve Genres.";
      }

      if (!MapLanguages(content, details))
      {
        errorText += Environment.NewLine + "Failed to retrieve Languages.";
      }

      if (!MapCast(content, details.Cast))
      {
        errorText += Environment.NewLine + "Failed to retrieve Cast.";
      }

      if (!MapNames(content.Directors, details.Directors?.Select(person => person.FullName), details.Directors?.Count > 0))
      {
        errorText += Environment.NewLine + "Failed to retrieve Directors.";
      }

      if (!MapNames(content.Writers, details.Writers?.Select(person => person.FullName), details.Writers?.Count > 0))
      {
        errorText += Environment.NewLine + "Failed to retrieve Writers.";
      }

      if (!MapRuntime(content, details))
      {
        errorText += Environment.NewLine + "Failed to retrieve Runtime.";
      }

      if (!MapMpaaRating(content, details))
      {
        errorText += Environment.NewLine + "Failed to retrieve MPAA Rating.";
      }

      content.Title = details.PrimaryTitle ?? string.Empty;
      content.Summary = details.Description;

      return errorText;
    }

    private static bool MapRatingAndVotes(ContentEdit content, ImdbTitleDetails details)
    {
      if (!details.AverageRating.HasValue)
      {
        return false;
      }

      content.Rating = (decimal)details.AverageRating.Value;

      if (details.NumVotes.HasValue)
      {
        content.Votes = details.NumVotes.Value;

        return true;
      }

      return false;
    }

    private static bool MapGenres(ContentEdit content, ImdbTitleDetails details)
    {
      if (details.Genres.Count > 0)
      {
        content.Genres.Clear();

        foreach (var item in details.Genres)
        {
          try
          {
            content.Genres.Add(Enum.Parse<Genre>(TrimEnum(item)));
          }
          catch
          {
            content.Genres.Clear();
          }
        }
      }

      return content.Genres.Count > 0;
    }

    private static bool MapLanguages(ContentEdit content, ImdbTitleDetails details)
    {
      if (details.SpokenLanguages != null && details.SpokenLanguages.Count > 0)
      {
        content.Languages.Clear();

        foreach (var code in details.SpokenLanguages)
        {
          if (LANGUAGE_MAP.TryGetValue(code, out var language))
          {
            content.Languages.Add(language);
          }
        }
      }

      return content.Languages.Count > 0;
    }

    /// <summary>
    /// The actors and actresses, in IMDb billing order, with their IMDb ids, into both Cast and ImdbCast (the cast picker's
    /// list). As with the other names, an empty credit list keeps the existing cast.
    /// </summary>
    private static bool MapCast(ContentEdit content, List<ImdbCastMember>? credits)
    {
      if (credits?.Count > 0)
      {
        var actors = credits
          .Where(member => member.Job == "actor" || member.Job == "actress")
          .Select(member => new CastMember(member.FullName!, string.IsNullOrWhiteSpace(member.Id) ? CastMember.UNKNOWN_IMDB_ID : member.Id))
          .ToList();

        content.Cast.Clear();
        content.Cast.AddRange(actors);
        content.ImdbCast.Clear();
        content.ImdbCast.AddRange(actors);
      }

      return content.Cast.Count > 0;
    }

    private static bool MapNames(List<string> target, IEnumerable<string?>? names, bool hasSource)
    {
      if (hasSource && names != null)
      {
        target.Clear();
        target.AddRange(names.Select(name => name!));
      }

      return target.Count > 0;
    }

    private static bool MapRuntime(ContentEdit content, ImdbTitleDetails details)
    {
      // A movie's runtime is its first file's runtime, which the API never replaced in MovieViewerCore.
      if (content.ContentType == ContentType.TVShows && details.RuntimeMinutes is > 0)
      {
        content.Runtime = details.RuntimeMinutes.Value;
      }

      if (content.ContentType == ContentType.TVShows && content.Runtime <= 0 && content.FirstEpisodeRuntime > 0)
      {
        content.Runtime = content.FirstEpisodeRuntime;
      }

      return content.Runtime > 0;
    }

    private static bool MapMpaaRating(ContentEdit content, ImdbTitleDetails details)
    {
      if (string.IsNullOrWhiteSpace(details.ContentRating))
      {
        return false;
      }

      try
      {
        content.MpaaRating = Enum.Parse<MPAARating>(TrimEnum(details.ContentRating));

        return true;
      }
      catch
      {
        return false;
      }
    }

    private static string TrimEnum(string value)
    {
      return value.Replace("-", "").Replace(" ", "");
    }
  }
}
