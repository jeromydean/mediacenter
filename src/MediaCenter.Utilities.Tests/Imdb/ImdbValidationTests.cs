using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.Utilities.Imdb;
using MediaCenter.Utilities.Tests.GoldenData;

namespace MediaCenter.Utilities.Tests.Imdb
{
  public class ImdbValidationTests
  {
    [Fact]
    public void FieldsShowEnumNamesAndOnlyShowRuntimeForTv()
    {
      var movie = SampleMovie();
      var fields = ImdbValidation.ToFields(movie);

      Assert.Equal("SciFi, Drama", fields.Genres);
      Assert.Equal("SwissGerman, English", fields.Languages);
      Assert.Equal("PG-13", fields.MpaaRating);
      Assert.Equal(string.Empty, fields.Runtime);
      Assert.Equal("45", ImdbValidation.ToFields(new ContentEdit { ContentType = ContentType.TVShows, Runtime = 45 }).Runtime);
    }

    [Fact]
    public void AcceptAppliesFieldsButNotUniqueTitleImdbOrMpaa()
    {
      using var culture = Golden.UseRecordingCulture();
      var movie = SampleMovie();
      var fields = ImdbValidation.ToFields(movie) with
      {
        UniqueTitle = "Changed.Unique",
        ImdbLink = "http://changed/",
        MpaaRating = "R",
        Title = "  New Title  ",
        Year = "1999",
        Rating = "8.1",
        Votes = "42",
        Cast = "A , B,C",
        Genres = "Comedy, Western",
        Languages = "French"
      };

      var (valid, exceptions) = ImdbValidation.Apply(movie, fields);

      Assert.True(valid);
      Assert.Equal(string.Empty, exceptions);
      Assert.Equal("Casino.Royale.1967", movie.UniqueTitle);
      Assert.Equal(MPAARating.PG13, movie.MpaaRating);
      Assert.Equal("New Title", movie.Title);
      Assert.Equal(1999, movie.Year);
      Assert.Equal(8.1m, movie.Rating);
      Assert.Equal(42, movie.Votes);
      Assert.Equal([new CastMember("A"), new CastMember("B"), new CastMember("C")], movie.Cast);
      Assert.Equal([Genre.Comedy, Genre.Western], movie.Genres);
      Assert.Equal([Language.French], movie.Languages);
    }

    [Fact]
    public void CastNamesKeepTheirImdbIdsWhenTheBoxIsEdited()
    {
      using var culture = Golden.UseRecordingCulture();
      var movie = SampleMovie();
      movie.Cast.AddRange([new CastMember("Dave Bautista", "nm1176985"), new CastMember("Rupert Grint", "nm0342488"), new CastMember("Abby Quinn", "nm7005938")]);
      var fields = ImdbValidation.ToFields(movie) with { Cast = "rupert grint, Dave Bautista, Typed By Hand" };

      Assert.Equal("Dave Bautista, Rupert Grint, Abby Quinn", ImdbValidation.ToFields(movie).Cast);

      ImdbValidation.Apply(movie, fields);

      Assert.Equal([new CastMember("rupert grint", "nm0342488"), new CastMember("Dave Bautista", "nm1176985"), new CastMember("Typed By Hand", CastMember.UNKNOWN_IMDB_ID)], movie.Cast);
    }

    [Fact]
    public void ANamePutBackFromTheImdbCastGetsItsId()
    {
      var movie = SampleMovie();
      movie.ImdbCast.AddRange([new CastMember("Dave Bautista", "nm1176985"), new CastMember("Rupert Grint", "nm0342488")]);
      movie.Cast.Add(new CastMember("Dave Bautista", "nm1176985"));
      var fields = ImdbValidation.ToFields(movie) with { Cast = ImdbValidation.JoinNames(["Rupert Grint", "Dave Bautista"]) };

      ImdbValidation.Apply(movie, fields);

      Assert.Equal([new CastMember("Rupert Grint", "nm0342488"), new CastMember("Dave Bautista", "nm1176985")], movie.Cast);
      Assert.Equal(["A", "B"], ImdbValidation.CastBoxNames(" A, ,B "));
    }

    [Fact]
    public void InvalidFieldsAreListedInMovieViewerCoreOrder()
    {
      using var culture = Golden.UseRecordingCulture();
      var show = new ContentEdit { ContentType = ContentType.TVShows };
      var fields = ImdbValidation.ToFields(show) with
      {
        Runtime = "0",
        Title = new string('t', 201),
        Year = "0",
        Votes = "many",
        Rating = "high",
        Genres = "Drama, Talk-Show",
        Languages = ""
      };

      var (valid, exceptions) = ImdbValidation.Apply(show, fields);
      var expected = string.Concat(new[] { "Invalid Runtime", "Title too long", "Invalid Year", "Invalid Votes", "Invalid Rating", "Invalid Genres", "Invalid Languages" }.Select(line => Environment.NewLine + line));

      Assert.False(valid);
      Assert.Equal(expected, exceptions);
      Assert.Equal([Genre.Drama], show.Genres);
    }

    private static ContentEdit SampleMovie()
    {
      var movie = new ContentEdit
      {
        ContentType = ContentType.Movies,
        UniqueTitle = "Casino.Royale.1967",
        Title = "Casino Royale",
        Year = 1967,
        ImdbLink = "http://www.imdb.com/title/tt0061452/",
        MpaaRating = MPAARating.PG13,
        Runtime = 131
      };

      movie.Genres.AddRange([Genre.SciFi, Genre.Drama]);
      movie.Languages.AddRange([Language.SwissGerman, Language.English]);

      return movie;
    }
  }
}
