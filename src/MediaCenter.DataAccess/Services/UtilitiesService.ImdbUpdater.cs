using System.Data;
using Dapper;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.DataAccess.Services
{
  public partial class UtilitiesService
  {
    /// <summary>
    /// Every movie, then every TV show, loaded in full with dbo.GetMovie and dbo.GetTVShow, as MovieViewerCore's
    /// AutoIMDBVoteUpdater loaded them (MovieManager.GetMovies, TVShowManager.GetTVShows) before filtering in code.
    /// </summary>
    public async Task<IReadOnlyList<ImdbUpdateCandidate>> GetImdbUpdateCandidates()
    {
      var movies = await GetMovieCandidates();
      var tvShows = await GetTvShowCandidates();

      return [.. movies, .. tvShows];
    }

    private Task<IReadOnlyList<ImdbUpdateCandidate>> GetMovieCandidates()
    {
      return Query<IReadOnlyList<ImdbUpdateCandidate>>(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetMovie", new { id = (long?)null }, commandType: CommandType.StoredProcedure);

        var rows = (await results.ReadAsync<CandidateMovieRow>()).ToList();
        var firstFileRuntimes = (await results.ReadAsync<CandidateFileRow>()).ToLookup(row => row.movie_id);
        var genres = (await results.ReadAsync<CandidateGenreRow>()).ToLookup(row => row.movie_id, row => (Genre)row.genre_id);
        var languages = (await results.ReadAsync<CandidateLanguageRow>()).ToLookup(row => row.movie_id, row => (Language)row.language_id);
        var cast = (await results.ReadAsync<CandidateCastRow>()).ToLookup(row => row.movie_id, row => new CastMember(row.actor_name ?? string.Empty, row.imdb_id ?? CastMember.UNKNOWN_IMDB_ID));
        await results.ReadAsync();
        await results.ReadAsync();
        var categories = (await results.ReadAsync<CandidateCategoryRow>()).ToLookup(row => row.movie_id, row => (Category)row.category_id);
        var directors = (await results.ReadAsync<CandidateDirectorRow>()).ToLookup(row => row.movie_id, row => row.director_name ?? string.Empty);
        var writers = (await results.ReadAsync<CandidateWriterRow>()).ToLookup(row => row.movie_id, row => row.writer_name ?? string.Empty);

        return rows.Select(row =>
        {
          var content = new ContentEdit
          {
            Id = row.id,
            ContentType = ContentType.Movies,
            UniqueTitle = row.unique_movie_title ?? string.Empty,
            Title = row.title ?? string.Empty,
            Year = row.year,
            ImdbLink = row.imdb_link,
            Rating = row.rating,
            Votes = row.votes,
            Summary = row.summary,
            MpaaRating = (MPAARating)row.mpaa_rating_id,
            Runtime = firstFileRuntimes[row.id].FirstOrDefault()?.runtime ?? 0
          };

          AddLists(content, genres[row.id], languages[row.id], cast[row.id], directors[row.id], writers[row.id]);

          return new ImdbUpdateCandidate
          {
            Content = content,
            LastUpdated = row.last_update_date,
            Categories = categories[row.id].ToArray()
          };
        }).ToArray();
      });
    }

    private Task<IReadOnlyList<ImdbUpdateCandidate>> GetTvShowCandidates()
    {
      return Query<IReadOnlyList<ImdbUpdateCandidate>>(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetTVShow", new { id = (long?)null }, commandType: CommandType.StoredProcedure);

        var rows = (await results.ReadAsync<CandidateTvShowRow>()).ToList();
        await results.ReadAsync();
        await results.ReadAsync();
        var genres = (await results.ReadAsync<CandidateTvGenreRow>()).ToLookup(row => row.tv_show_id, row => (Genre)row.genre_id);
        var languages = (await results.ReadAsync<CandidateTvLanguageRow>()).ToLookup(row => row.tv_show_id, row => (Language)row.language_id);
        var cast = (await results.ReadAsync<CandidateTvCastRow>()).ToLookup(row => row.tv_show_id, row => new CastMember(row.actor_name ?? string.Empty, row.imdb_id ?? CastMember.UNKNOWN_IMDB_ID));
        var categories = (await results.ReadAsync<CandidateTvCategoryRow>()).ToLookup(row => row.tv_show_id, row => (Category)row.category_id);
        var directors = (await results.ReadAsync<CandidateTvDirectorRow>()).ToLookup(row => row.tv_show_id, row => row.director_name ?? string.Empty);
        var writers = (await results.ReadAsync<CandidateTvWriterRow>()).ToLookup(row => row.tv_show_id, row => row.writer_name ?? string.Empty);

        return rows.Select(row =>
        {
          var content = new ContentEdit
          {
            Id = row.id,
            ContentType = ContentType.TVShows,
            UniqueTitle = row.unique_show_title ?? string.Empty,
            Title = row.title ?? string.Empty,
            Year = row.year,
            ImdbLink = row.imdb_link,
            Rating = row.rating,
            Votes = row.votes,
            Summary = row.summary,
            Runtime = row.runtime
          };

          AddLists(content, genres[row.id], languages[row.id], cast[row.id], directors[row.id], writers[row.id]);

          return new ImdbUpdateCandidate
          {
            Content = content,
            LastUpdated = row.last_update_date,
            Categories = categories[row.id].ToArray()
          };
        }).ToArray();
      });
    }

    private static void AddLists(ContentEdit content, IEnumerable<Genre> genres, IEnumerable<Language> languages, IEnumerable<CastMember> cast, IEnumerable<string> directors, IEnumerable<string> writers)
    {
      content.Genres.AddRange(genres);
      content.Languages.AddRange(languages);
      content.Cast.AddRange(cast);
      content.Directors.AddRange(directors);
      content.Writers.AddRange(writers);
    }

    private sealed class CandidateMovieRow
    {
      public long id { get; set; }
      public string? unique_movie_title { get; set; }
      public string? title { get; set; }
      public long year { get; set; }
      public string? imdb_link { get; set; }
      public decimal rating { get; set; }
      public long votes { get; set; }
      public string? summary { get; set; }
      public DateTime last_update_date { get; set; }
      public long mpaa_rating_id { get; set; }
    }

    private sealed class CandidateFileRow
    {
      public long movie_id { get; set; }
      public long runtime { get; set; }
    }

    private sealed class CandidateGenreRow
    {
      public long movie_id { get; set; }
      public long genre_id { get; set; }
    }

    private sealed class CandidateLanguageRow
    {
      public long movie_id { get; set; }
      public long language_id { get; set; }
    }

    private sealed class CandidateCastRow
    {
      public long movie_id { get; set; }
      public string? actor_name { get; set; }
      public string? imdb_id { get; set; }
    }

    private sealed class CandidateCategoryRow
    {
      public long movie_id { get; set; }
      public long category_id { get; set; }
    }

    private sealed class CandidateDirectorRow
    {
      public long movie_id { get; set; }
      public string? director_name { get; set; }
    }

    private sealed class CandidateWriterRow
    {
      public long movie_id { get; set; }
      public string? writer_name { get; set; }
    }

    private sealed class CandidateTvShowRow
    {
      public long id { get; set; }
      public string? unique_show_title { get; set; }
      public string? title { get; set; }
      public long year { get; set; }
      public string? imdb_link { get; set; }
      public decimal rating { get; set; }
      public long votes { get; set; }
      public string? summary { get; set; }
      public long runtime { get; set; }
      public DateTime last_update_date { get; set; }
    }

    private sealed class CandidateTvGenreRow
    {
      public long tv_show_id { get; set; }
      public long genre_id { get; set; }
    }

    private sealed class CandidateTvLanguageRow
    {
      public long tv_show_id { get; set; }
      public long language_id { get; set; }
    }

    private sealed class CandidateTvCastRow
    {
      public long tv_show_id { get; set; }
      public string? actor_name { get; set; }
      public string? imdb_id { get; set; }
    }

    private sealed class CandidateTvCategoryRow
    {
      public long tv_show_id { get; set; }
      public long category_id { get; set; }
    }

    private sealed class CandidateTvDirectorRow
    {
      public long tv_show_id { get; set; }
      public string? director_name { get; set; }
    }

    private sealed class CandidateTvWriterRow
    {
      public long tv_show_id { get; set; }
      public string? writer_name { get; set; }
    }
  }
}
