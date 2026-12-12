using System.Text.Json;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.Utilities.Imdb;
using MediaCenter.Utilities.Tests.GoldenData;

namespace MediaCenter.Utilities.Tests.Imdb
{
  public class ImdbGoldenTests
  {
    private static readonly JsonSerializerOptions API_JSON = new() { PropertyNameCaseInsensitive = true };

    public static TheoryData<string> ApiCases()
    {
      return new TheoryData<string>(Golden.ReadJson<List<ApiRecord>>("imdb-api-mapping.json").Select(record => record.Name));
    }

    public static TheoryData<string> ScraperCases()
    {
      return new TheoryData<string>(Golden.ReadJson<List<ScraperRecord>>("imdb-page-scraper.json").Select(record => record.Name));
    }

    [Theory]
    [MemberData(nameof(ApiCases))]
    public void ApiMappingMatchesMovieViewerCore(string caseName)
    {
      using var culture = Golden.UseRecordingCulture();
      var record = Golden.ReadJson<List<ApiRecord>>("imdb-api-mapping.json").Single(candidate => candidate.Name == caseName);
      var content = new ContentEdit
      {
        ContentType = record.IsTv ? ContentType.TVShows : ContentType.Movies,
        Runtime = record.IsTv ? 0 : record.ExistingRuntime
      };

      var errorText = ImdbApiMapper.Fill(content, JsonSerializer.Deserialize<ImdbTitleDetails>(record.Json, API_JSON));

      Assert.Equal(record.ErrorText, errorText);
      AssertSnapshot(record.Result, content);
    }

    [Theory]
    [MemberData(nameof(ScraperCases))]
    public void PageScraperMatchesMovieViewerCore(string caseName)
    {
      using var culture = Golden.UseRecordingCulture();
      var record = Golden.ReadJson<List<ScraperRecord>>("imdb-page-scraper.json").Single(candidate => candidate.Name == caseName);
      var content = new ContentEdit
      {
        ContentType = record.IsTv ? ContentType.TVShows : ContentType.Movies,
        Year = record.InputYear
      };
      string? error = null;

      try
      {
        ImdbPageScraper.FillFromPage(content, record.Html);
      }
      catch (Exception caught)
      {
        error = $"{caught.GetType().FullName}: {caught.Message}";
      }

      Assert.Equal(record.Error, error);
      AssertSnapshot(record.Result, content);
    }

    [Fact]
    public void TvShowWithNoApiRuntimeUsesTheFirstEpisode()
    {
      var content = new ContentEdit { ContentType = ContentType.TVShows, FirstEpisodeRuntime = 44 };

      var errorText = ImdbApiMapper.Fill(content, new ImdbTitleDetails { PrimaryTitle = "Show" });

      Assert.Equal(44, content.Runtime);
      Assert.DoesNotContain("Runtime", errorText);
    }

    [Fact]
    public void TvShowKeepsTheApiRuntimeWhenItHasOne()
    {
      var content = new ContentEdit { ContentType = ContentType.TVShows, FirstEpisodeRuntime = 44 };

      ImdbApiMapper.Fill(content, new ImdbTitleDetails { RuntimeMinutes = 60 });

      Assert.Equal(60, content.Runtime);
    }

    [Fact]
    public void TvShowWithNoPageRuntimeUsesTheFirstEpisode()
    {
      var content = new ContentEdit { ContentType = ContentType.TVShows, FirstEpisodeRuntime = 44 };

      ImdbPageScraper.FillFromPage(content, "<html><title>Some Show (TV Series 1999– ) - IMDb</title></html>");

      Assert.Equal(44, content.Runtime);
    }

    [Theory]
    [InlineData("http://www.imdb.com/title/tt0061452/", "tt0061452")]
    [InlineData("https://www.imdb.com/title/tt0061452/", "tt0061452")]
    public void ApiTitleIdMatchesMovieViewerCore(string link, string expected)
    {
      Assert.Equal(expected, ImdbApiClient.ToTitleId(link));
    }

    private static void AssertSnapshot(Snapshot expected, ContentEdit actual)
    {
      Assert.Equal(expected.Title ?? string.Empty, actual.Title);
      Assert.Equal(expected.Year, actual.Year);
      Assert.Equal(expected.Runtime, actual.Runtime);
      Assert.Equal(expected.MpaaRating, (long)actual.MpaaRating);
      Assert.Equal(expected.Rating, actual.Rating);
      Assert.Equal(expected.Votes, actual.Votes);
      Assert.Equal(expected.Genres, actual.Genres.Select(genre => (long)genre));
      Assert.Equal(expected.Languages, actual.Languages.Select(language => (long)language));
      Assert.Equal(expected.Cast, actual.Cast);
      Assert.Equal(expected.Directors, actual.Directors);
      Assert.Equal(expected.Writers, actual.Writers);
      Assert.Equal(expected.Summary, actual.Summary);
    }

    private sealed record Snapshot(string? Title, long Year, long Runtime, long MpaaRating, decimal Rating, long Votes, List<long> Genres, List<long> Languages, List<string> Cast, List<string> Directors, List<string> Writers, string? Summary);

    private sealed record ApiRecord(string Name, bool IsTv, long ExistingRuntime, string Json, Snapshot Result, string ErrorText);

    private sealed record ScraperRecord(string Name, bool IsTv, long InputYear, string Html, Snapshot Result, string? Error);
  }
}
