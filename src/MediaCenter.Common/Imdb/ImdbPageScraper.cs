using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Common.Imdb
{
  /// <summary>
  /// Port of MovieViewerCore's Utilities.GetIMDBInfo, used when UseAPI is False: reads the IMDb title page and picks values
  /// out of its HTML. Pinned by golden-master tests, including where MovieViewerCore threw (a page with no title or no plot
  /// data-id). Keep the culture-sensitive string searches as they are. Added (decision 29): a TV show with no runtime on the
  /// page uses its first episode's runtime.
  /// </summary>
  public static class ImdbPageScraper
  {
    private const string USER_AGENT = "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:147.0) Gecko/20100101 Firefox/147.0";
    private const string TV_SERIES = "(TV Series ";
    private const long YEAR_MIX_UP = -1111;
    private const int PLOT_DATA_ID_LIMIT = 700;
    private const int SUMMARY_LIMIT = 2048;
    private const string HTML_TAG = @"<(.|\n)*?>";

    private static readonly HttpClient CLIENT = CreateClient();

    public static async Task FillAsync(ContentEdit content)
    {
      string page;

      try
      {
        page = await CLIENT.GetStringAsync((content.ImdbLink ?? string.Empty).Replace("http://", "https://")).ConfigureAwait(false);
      }
      catch (HttpRequestException error)
      {
        throw new Exception("Query IMDB: " + error.Message);
      }

      FillFromPage(content, page);
    }

    /// <summary>
    /// The title page's HTML, as MovieViewerCore's Utilities.GetIMDBPageText downloaded it (https, browser user agent, system proxy).
    /// </summary>
    public static Task<string> DownloadPageAsync(string imdbLink)
    {
      return CLIENT.GetStringAsync(imdbLink.Replace("http://", "https://"));
    }

    public static void FillFromPage(ContentEdit content, string imdbText)
    {
      if (string.IsNullOrEmpty(imdbText))
      {
        return;
      }

      var isTv = content.ContentType == ContentType.TVShows;

      // Throws when the page has no <title>, as MovieViewerCore did.
      var title = Regex.Split(Regex.Split(imdbText, "<title>")[1], "/");

      if (title.Length > 0)
      {
        try
        {
          if (!isTv)
          {
            content.Title = WebUtility.HtmlDecode(title[0].Substring(0, title[0].Length - 15).Trim());
            var year = title[0].Substring(title[0].Length - 13, 4);

            if (year != content.Year.ToString())
            {
              throw new Exception("Movie Year mix-up!");
            }
          }
          else
          {
            var index = title[0].IndexOf(TV_SERIES, StringComparison.CurrentCulture);
            content.Title = WebUtility.HtmlDecode(title[0].Substring(0, index).Trim());
            content.Year = long.Parse(title[0].Substring(index + TV_SERIES.Length, 4));
          }
        }
        catch (Exception error)
        {
          if (error.Message.Contains("mix-up"))
          {
            content.Year = YEAR_MIX_UP;
          }
        }
      }

      if (isTv)
      {
        content.Runtime = ReadRuntime(imdbText);

        if (content.Runtime <= 0 && content.FirstEpisodeRuntime > 0)
        {
          content.Runtime = content.FirstEpisodeRuntime;
        }
      }
      else
      {
        ReadMpaaRating(content, imdbText);
      }

      ReadRating(content, imdbText);
      ReadVotes(content, imdbText);
      ReadCast(content, imdbText);

      if (content.Cast.Count == 0)
      {
        ReadCast(content, imdbText);
      }

      var description = Regex.Split(imdbText, "\"description\" content=\"");

      if (description.Length > 1)
      {
        string plot;
        var index = description[1].IndexOf("\" data-id=", StringComparison.CurrentCulture);

        // Throws when the plot has no data-id, as MovieViewerCore did.
        if (index < PLOT_DATA_ID_LIMIT)
        {
          plot = Regex.Replace(description[1].Substring(0, index), HTML_TAG, string.Empty).Trim();
        }
        else
        {
          plot = Regex.Replace(description[1].Substring(0, description[1].IndexOf("<a", StringComparison.CurrentCulture)), HTML_TAG, string.Empty).Trim();
        }

        content.Summary = plot.Length < SUMMARY_LIMIT ? WebUtility.HtmlDecode(plot) : string.Empty;
      }

      ReadLanguages(content, imdbText);
      ReadGenres(content, imdbText);
    }

    private static long ReadRuntime(string imdbText)
    {
      var result = Regex.Split(imdbText, "itemprop=\"duration");

      if (result.Length > 1)
      {
        try
        {
          var index = result[1].IndexOf(">", StringComparison.CurrentCulture);
          var runtimeFull = result[1].Substring(index, result[1].IndexOf("<", StringComparison.CurrentCulture) - index);
          var digits = new string(runtimeFull.Where(char.IsDigit).ToArray());

          if (digits.Length > 0)
          {
            return Convert.ToInt64(digits);
          }
        }
        catch
        {
        }
      }

      return 0;
    }

    private static void ReadVotes(ContentEdit content, string imdbText)
    {
      var result = Regex.Split(imdbText, "ratingCount\":");

      if (result.Length > 1)
      {
        try
        {
          var votes = result[1].Substring(0, result[1].IndexOf(",", StringComparison.CurrentCulture));
          content.Votes = long.Parse(Regex.Replace(votes, "[^0-9]", ""));
        }
        catch
        {
        }
      }
    }

    private static void ReadRating(ContentEdit content, string imdbText)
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
          }
          catch
          {
          }
        }
      }
    }

    private static void ReadMpaaRating(ContentEdit content, string imdbText)
    {
      var result = Regex.Split(imdbText, "contentRating");

      if (result.Length <= 1)
      {
        return;
      }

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
        }
      }
      catch
      {
      }
    }

    private static void ReadGenres(ContentEdit content, string imdbText)
    {
      content.Genres.Clear();
      var result = Regex.Split(imdbText, "genre\":\\[");

      if (result.Length > 1)
      {
        result = Regex.Split(result[1], "\\]");
      }

      // Always true, as in MovieViewerCore: with no genre list, the whole page is split on commas.
      if (result.Length >= 1)
      {
        var genreText = Regex.Replace(Regex.Replace(result[0], "&nbsp;", ""), HTML_TAG, string.Empty).Trim();

        foreach (var item in genreText.Split(','))
        {
          try
          {
            content.Genres.Add(Enum.Parse<Genre>(Regex.Replace(item, "\"", string.Empty).Replace("-", string.Empty)));
          }
          catch
          {
            content.Genres.Clear();
          }
        }
      }
    }

    private static void ReadLanguages(ContentEdit content, string imdbText)
    {
      content.Languages.Clear();
      var result = Regex.Split(imdbText, "spokenLanguages\":\\[");

      if (result.Length > 1)
      {
        result = Regex.Split(result[1], "\\],\"");
      }

      if (result.Length > 1)
      {
        result = Regex.Split(result[0], "text\":\"");
      }

      if (result.Length > 1)
      {
        try
        {
          for (var i = 1; i < result.Length; i++)
          {
            var language = result[i].Substring(0, result[i].IndexOf("\"", StringComparison.CurrentCulture)).Replace(" ", string.Empty);
            content.Languages.Add(Enum.Parse<Language>(language));
          }
        }
        catch
        {
          content.Languages.Clear();
        }
      }
    }

    private static void ReadCast(ContentEdit content, string imdbText)
    {
      content.Cast.Clear();
      var result = Regex.Split(imdbText, "\"actor\":");

      if (result.Length > 1)
      {
        result = Regex.Split(result[1], "],");
      }

      if (result.Length > 1)
      {
        result = Regex.Split(result[0], "\"name\":\"");
      }

      if (result.Length > 1)
      {
        try
        {
          var cast = new List<string>();

          for (var n = 1; n < result.Length; n++)
          {
            cast.Add(WebUtility.HtmlDecode(result[n].Substring(0, result[n].IndexOf("\"", StringComparison.CurrentCulture))).Trim());
          }

          content.Cast.AddRange(cast);
        }
        catch
        {
        }
      }
    }

    private static HttpClient CreateClient()
    {
      var client = new HttpClient(new HttpClientHandler { UseProxy = true, DefaultProxyCredentials = CredentialCache.DefaultCredentials });
      client.DefaultRequestHeaders.Add("user-agent", USER_AGENT);

      return client;
    }
  }
}
