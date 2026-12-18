using System.Data;
using Dapper;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;
using Microsoft.Data.SqlClient;

namespace MediaCenter.DataAccess.Services
{
  public partial class UtilitiesService
  {
    public Task<IReadOnlyList<(long Id, ContentType ContentType)>> GetNextImdbList()
    {
      return Query<IReadOnlyList<(long Id, ContentType ContentType)>>(async connection =>
      {
        var rows = await connection.QueryAsync<NextImdbRow>("dbo.GetNextIMDBList", commandType: CommandType.StoredProcedure);

        return rows.Select(row => (row.id, (ContentType)row.container_type)).ToArray();
      });
    }

    public Task<ContentEdit?> GetContent(long id, ContentType contentType)
    {
      return contentType == ContentType.Movies ? GetMovieContent(id) : GetTvShowContent(id);
    }

    private Task<ContentEdit?> GetMovieContent(long id)
    {
      return Query(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetMovie", new { id }, commandType: CommandType.StoredProcedure);

        var row = (await results.ReadAsync<MovieRow>()).FirstOrDefault();

        if (row == null)
        {
          return null;
        }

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
          MpaaRating = (MPAARating)row.mpaa_rating_id
        };

        // MovieViewerCore's Movie.Runtime is read-only and comes from the first movie file.
        content.Runtime = (await results.ReadAsync<MovieFileRuntimeRow>()).FirstOrDefault()?.runtime ?? 0;
        content.Genres.AddRange((await results.ReadAsync<GenreRow>()).Select(genre => (Genre)genre.genre_id));
        content.Languages.AddRange((await results.ReadAsync<LanguageRow>()).Select(language => (Language)language.language_id));
        content.Cast.AddRange((await results.ReadAsync<CastRow>()).Select(cast => cast.ToCastMember()));
        await results.ReadAsync();
        await results.ReadAsync();
        await results.ReadAsync();
        await ReadDirectorsAndWriters(results, content);

        return content;
      });
    }

    private Task<ContentEdit?> GetTvShowContent(long id)
    {
      return Query(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetTVShow", new { id }, commandType: CommandType.StoredProcedure);

        var row = (await results.ReadAsync<TvShowRow>()).FirstOrDefault();

        if (row == null)
        {
          return null;
        }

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

        var seasons = await results.ReadAsync<TvSeasonRow>();
        var episodes = (await results.ReadAsync<EpisodeRuntimeRow>()).ToLookup(episode => episode.tv_show_season_id);
        var firstEpisode = seasons
          .OrderBy(season => season.position)
          .ThenBy(season => season.tv_show_season_label, StringComparer.OrdinalIgnoreCase)
          .SelectMany(season => episodes[season.id].OrderBy(episode => episode.folder, StringComparer.OrdinalIgnoreCase))
          .FirstOrDefault();

        content.FirstEpisodeRuntime = firstEpisode?.runtime ?? 0;
        content.Genres.AddRange((await results.ReadAsync<GenreRow>()).Select(genre => (Genre)genre.genre_id));
        content.Languages.AddRange((await results.ReadAsync<LanguageRow>()).Select(language => (Language)language.language_id));
        content.Cast.AddRange((await results.ReadAsync<CastRow>()).Select(cast => cast.ToCastMember()));
        await results.ReadAsync();
        await ReadDirectorsAndWriters(results, content);

        return content;
      });
    }

    private static async Task ReadDirectorsAndWriters(SqlMapper.GridReader results, ContentEdit content)
    {
      // Older procedures may not return the director and writer result sets.
      if (!results.IsConsumed)
      {
        content.Directors.AddRange((await results.ReadAsync<DirectorRow>()).Select(director => director.director_name ?? string.Empty));
      }

      if (!results.IsConsumed)
      {
        content.Writers.AddRange((await results.ReadAsync<WriterRow>()).Select(writer => writer.writer_name ?? string.Empty));
      }
    }

    public Task SaveContent(ContentEdit content)
    {
      return InTransaction((connection, transaction) => SaveContent(connection, transaction, content));
    }

    private static async Task SaveContent(SqlConnection connection, SqlTransaction transaction, ContentEdit content)
    {
      var isMovie = content.ContentType == ContentType.Movies;
      var parameters = new DynamicParameters();

      parameters.Add(isMovie ? "uniqueMovieTitle" : "uniqueShowTitle", NullIfBlank(content.UniqueTitle));
      parameters.Add("title", string.IsNullOrWhiteSpace(content.Title) ? MISSING_TITLE : content.Title);
      parameters.Add("year", content.Year);
      parameters.Add("imdbLink", NullIfBlank(content.ImdbLink));
      parameters.Add("rating", content.Rating);
      parameters.Add("votes", content.Votes);
      parameters.Add("summary", NullIfBlank(content.Summary));

      if (isMovie)
      {
        parameters.Add("mpaaRating", (long)content.MpaaRating);
      }
      else
      {
        parameters.Add("runtime", content.Runtime);
      }

      parameters.Add("genres", BigIntTable(content.Genres.Select(genre => (long)genre)));
      parameters.Add("languages", BigIntTable(content.Languages.Select(language => (long)language)));
      parameters.Add("cast", CastTable(content.Cast));
      parameters.Add("directors", NameTable("dbo.udt_director", "director_name", content.Directors));
      parameters.Add("writers", NameTable("dbo.udt_writer", "writer_name", content.Writers));

      if (content.Id > 0)
      {
        parameters.Add(isMovie ? "movieId" : "tvShowId", content.Id);
        await connection.ExecuteAsync(isMovie ? "dbo.UpdateMovie" : "dbo.UpdateTVShow", parameters, transaction, commandType: CommandType.StoredProcedure);
      }
      else
      {
        // Returns the existing ID when the unique title is already in the database.
        content.Id = await connection.ExecuteScalarAsync<long>(isMovie ? "dbo.InsertMovie" : "dbo.InsertTVShow", parameters, transaction, commandType: CommandType.StoredProcedure);
      }
    }

    public Task<IReadOnlyList<CastLibraryTitle>> GetCastLibraryTitles(IReadOnlyCollection<CastMember> cast)
    {
      return Query<IReadOnlyList<CastLibraryTitle>>(async connection =>
      {
        var rows = await connection.QueryAsync<CastLibraryTitleRow>("dbo.GetCastLibraryTitles", new { CastMembers = CastTable(cast) }, commandType: CommandType.StoredProcedure);

        return rows.Select(row => new CastLibraryTitle(row.ActorName ?? string.Empty, row.ImdbId ?? CastMember.UNKNOWN_IMDB_ID, (ContentType)row.ContentType, row.Id, row.Title ?? string.Empty, row.Year, row.Rating, row.Votes)).ToArray();
      });
    }

    public Task SaveImportedMovieFiles(ContentEdit movie, IReadOnlyList<VideoFileInfo> newFiles)
    {
      return InTransaction(async (connection, transaction) =>
      {
        if (movie.Id == 0)
        {
          await SaveContent(connection, transaction, movie);
        }

        foreach (var file in newFiles)
        {
          var parameters = new DynamicParameters();
          parameters.Add("movieId", movie.Id);
          AddVideoFileParameters(parameters, file);

          file.Id = await connection.ExecuteScalarAsync<long>("dbo.InsertMovieFile", parameters, transaction, commandType: CommandType.StoredProcedure);
        }
      });
    }

    public async Task<long> InsertTvSeason(long tvShowId, string seasonLabel)
    {
      long id = 0;

      // New seasons start unowned (MovieViewerCore's import did the same); ownership changes go through dbo.SetTVShowSeasonsOwned.
      await InTransaction(async (connection, transaction) =>
      {
        id = await connection.ExecuteScalarAsync<long>("dbo.InsertTVShowSeason", new
        {
          tvShowId,
          tvShowSeasonLabel = NullIfBlank(seasonLabel),
          tvShowSeasonDisplayLabel = (string?)null,
          position = 0L,
          ownThisSeason = (long)OwnershipType.None
        }, transaction, commandType: CommandType.StoredProcedure);
      });

      return id;
    }

    public Task AddTvShowsToCategory(Category category, IReadOnlyCollection<long> tvShowIds)
    {
      // dbo.UpdateTVShowCategories replaces the category's whole list, so send the shows already in it plus the new ones.
      return _unitOfWorkProvider.ExecuteAsync(async connection =>
      {
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using var results = await connection.QueryMultipleAsync("dbo.GetTVShow", new { id = (long?)null }, transaction, commandType: CommandType.StoredProcedure);

        for (var skipped = 0; skipped < 6; skipped++)
        {
          await results.ReadAsync();
        }

        var showIds = (await results.ReadAsync<TvShowCategoryRow>())
          .Where(row => row.category_id == (long)category)
          .Select(row => row.tv_show_id)
          .Concat(tvShowIds)
          .Distinct()
          .ToArray();

        results.Dispose();
        await connection.ExecuteAsync("dbo.UpdateTVShowCategories", new { categoryId = (long)category, tvShowIds = BigIntTable(showIds) }, transaction, commandType: CommandType.StoredProcedure);
        await transaction.CommitAsync();

        return true;
      });
    }

    public async Task<long> InsertTvShowFile(long tvShowId, long tvShowSeasonId, VideoFileInfo file)
    {
      var parameters = new DynamicParameters();
      parameters.Add("tvShowId", tvShowId);
      parameters.Add("tvShowSeasonId", tvShowSeasonId);
      AddVideoFileParameters(parameters, file);

      await InTransaction(async (connection, transaction) =>
      {
        file.Id = await connection.ExecuteScalarAsync<long>("dbo.InsertTVShowFile", parameters, transaction, commandType: CommandType.StoredProcedure);
      });

      return file.Id;
    }

    private static void AddVideoFileParameters(DynamicParameters parameters, VideoFileInfo file)
    {
      parameters.Add("folder", NullIfBlank(file.Folder));
      parameters.Add("filepath", NullIfBlank(file.FilePath));
      parameters.Add("runtime", file.Runtime);
      parameters.Add("resolution", NullIfBlank(file.Resolution));
      parameters.Add("aspectRatio", NullIfBlank(file.AspectRatio));
      parameters.Add("filesize", NullIfBlank(file.Filesize));
      parameters.Add("crf", NullIfBlank(file.Crf));
      parameters.Add("audioBitrate", NullIfBlank(file.AudioBitrate));
      parameters.Add("videoBitrate", NullIfBlank(file.VideoBitrate));
      parameters.Add("videoCodecId", (long)file.VideoCodec);
      parameters.Add("audioFormatId", (long)file.AudioFormat);
      parameters.Add("videoTypeId", (long)file.VideoType);
      parameters.Add("audioChannelId", (long)file.AudioChannel);
      parameters.Add("fpsId", (long)file.Fps);
    }

    private sealed class CastLibraryTitleRow
    {
      public string? ActorName { get; set; }
      public string? ImdbId { get; set; }
      public int ContentType { get; set; }
      public long Id { get; set; }
      public string? Title { get; set; }
      public long Year { get; set; }
      public decimal Rating { get; set; }
      public long Votes { get; set; }
    }

    private sealed class NextImdbRow
    {
      public long id { get; set; }
      public long container_type { get; set; }
    }

    private sealed class TvShowCategoryRow
    {
      public long tv_show_id { get; set; }
      public long category_id { get; set; }
    }

    private sealed class EpisodeRuntimeRow
    {
      public long tv_show_season_id { get; set; }
      public string? folder { get; set; }
      public long runtime { get; set; }
    }

    private sealed class MovieFileRuntimeRow
    {
      public long runtime { get; set; }
    }

    private sealed class GenreRow
    {
      public long genre_id { get; set; }
    }

    private sealed class LanguageRow
    {
      public long language_id { get; set; }
    }

    private sealed class CastRow
    {
      public string? actor_name { get; set; }
      public string? imdb_id { get; set; }

      public CastMember ToCastMember()
      {
        return new CastMember(actor_name ?? string.Empty, imdb_id ?? CastMember.UNKNOWN_IMDB_ID);
      }
    }

    private sealed class DirectorRow
    {
      public string? director_name { get; set; }
    }

    private sealed class WriterRow
    {
      public string? writer_name { get; set; }
    }
  }
}
