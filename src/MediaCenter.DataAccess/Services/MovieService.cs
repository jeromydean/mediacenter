using System.Diagnostics;
using MediaCenter.Common;
using System.Data;
using Dapper;
using MediaCenter.Common.Models;

namespace MediaCenter.DataAccess.Services
{
  public partial class MovieService : IMovieService
  {
    private readonly string _imageBasePath;
    private readonly IUnitOfWorkProvider _unitOfWorkProvider;

    public MovieService(string imageBasePath, IUnitOfWorkProvider unitOfWorkProvider)
    {
      _imageBasePath = imageBasePath;
      _unitOfWorkProvider = unitOfWorkProvider;
    }

    public Task<IReadOnlyList<MovieViewer>> GetMovieViewers()
    {
      return _unitOfWorkProvider.ExecuteAsync<IReadOnlyList<MovieViewer>>(async connection =>
      {
        var users = await connection.QueryAsync<ViewerRow>("dbo.GetUser", new { id = (long?)null }, commandType: CommandType.StoredProcedure);

        return users.OrderBy(user => user.display_name, StringComparer.CurrentCultureIgnoreCase)
          .Select(user => new MovieViewer { Id = user.id, DisplayName = user.display_name ?? string.Empty })
          .ToArray();
      });
    }

    private sealed class ViewerRow
    {
      public long id { get; set; }
      public string? display_name { get; set; }
    }

    public Task SaveMovieView(long movieId, IReadOnlyCollection<long> userIds)
    {
      return SaveView("dbo.InsertMovieView", new { movieId }, userIds);
    }

    private async Task SaveView(string procedure, object identifiers, IReadOnlyCollection<long> userIds)
    {
      using var viewerIds = new DataTable();
      viewerIds.Columns.Add("id", typeof(long));

      foreach (var userId in userIds.Distinct())
      {
        viewerIds.Rows.Add(userId);
      }

      await _unitOfWorkProvider.ExecuteAsync(async connection =>
      {
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        var parameters = new DynamicParameters(identifiers);
        parameters.Add("userIds", viewerIds.AsTableValuedParameter("dbo.udt_bigint"));

        var result = await connection.ExecuteAsync(procedure, parameters, transaction, commandType: CommandType.StoredProcedure);
        await transaction.CommitAsync();

        return result;
      });
    }

    public Task<(int Count, DateTime? LastViewed, long[] LastViewerIds)> GetMovieViewingHistory(long movieId)
    {
      return GetViewingHistory("dbo.GetMovieViews", new { movieId, userId = (long?)null });
    }

    private Task<(int Count, DateTime? LastViewed, long[] LastViewerIds)> GetViewingHistory(string procedure, object parameters)
    {
      return _unitOfWorkProvider.ExecuteAsync(async connection =>
      {
        using var results = await connection.QueryMultipleAsync(procedure, parameters, commandType: CommandType.StoredProcedure);

        var views = (await results.ReadAsync<MovieViewEntry>()).ToList();
        var viewers = await results.ReadAsync<MovieViewerEntry>();

        var latest = views.OrderByDescending(view => view.view_date).ThenByDescending(view => view.id).FirstOrDefault();
        var lastViewerIds = latest == null ? Array.Empty<long>() : viewers.Where(viewer => (viewer.movie_view_id ?? viewer.tv_show_season_view_id) == latest.id).Select(viewer => viewer.user_id).ToArray();

        return (views.Count, latest?.view_date, lastViewerIds);
      });
    }

    private sealed class MovieViewEntry
    {
      public long id { get; set; }
      public DateTime view_date { get; set; }
      public long movie_id { get; set; }
      public long tv_show_season_id { get; set; }
    }

    private sealed class MovieViewerEntry
    {
      public long? movie_view_id { get; set; }
      public long? tv_show_season_view_id { get; set; }
      public long user_id { get; set; }
    }

    public Task<IReadOnlyList<TopListMovie>> GetTopMovies(long userId)
    {
      return _unitOfWorkProvider.ExecuteAsync<IReadOnlyList<TopListMovie>>(async connection =>
      {
        var entries = await connection.QueryAsync<TopMovieEntry>("dbo.GetUserTopMovieList", new { userId }, commandType: CommandType.StoredProcedure);

        return entries.GroupBy(entry => entry.movie_id)
          .Select(movie => new TopListMovie(movie.Key, movie.Min(entry => entry.position)))
          .OrderBy(movie => movie.Position)
          .ThenBy(movie => movie.MovieId)
          .ToArray();
      });
    }

    public Task MoveTopMoviePosition(long userId, long movieId, long targetMovieId)
    {
      const string MOVE_POSITION_SQL = """
        WITH orderedMovies AS
        (
          SELECT movie_id,
            position,
            ROW_NUMBER() OVER (ORDER BY position, movie_id) [Rank],
            LAG(position) OVER (ORDER BY position, movie_id) [PreviousPosition],
            LEAD(position) OVER (ORDER BY position, movie_id) [NextPosition]
          FROM dbo.UserTopMovieList WITH (UPDLOCK, HOLDLOCK)
          WHERE user_id = @UserId
        )
        UPDATE entry
        SET position = CASE
          WHEN currentMovie.movie_id = @MovieId THEN targetMovie.position
          WHEN sourceMovie.[Rank] < targetMovie.[Rank] THEN currentMovie.PreviousPosition
          ELSE currentMovie.NextPosition
        END
        FROM dbo.UserTopMovieList entry
          INNER JOIN orderedMovies currentMovie ON currentMovie.movie_id = entry.movie_id
          CROSS JOIN orderedMovies sourceMovie
          CROSS JOIN orderedMovies targetMovie
        WHERE entry.user_id = @UserId
          AND sourceMovie.movie_id = @MovieId
          AND targetMovie.movie_id = @TargetMovieId
          AND currentMovie.[Rank] BETWEEN
            CASE WHEN sourceMovie.[Rank] < targetMovie.[Rank] THEN sourceMovie.[Rank] ELSE targetMovie.[Rank] END
            AND CASE WHEN sourceMovie.[Rank] < targetMovie.[Rank] THEN targetMovie.[Rank] ELSE sourceMovie.[Rank] END;
        """;

      return _unitOfWorkProvider.ExecuteAsync(connection => connection.ExecuteAsync(MOVE_POSITION_SQL, new
      {
        UserId = userId,
        MovieId = movieId,
        TargetMovieId = targetMovieId
      }));
    }

    public Task SetTopMovieMembership(long movieId, long userId, bool isOnTopList)
    {
      var procedure = isOnTopList ? "dbo.InsertUserTopMovie" : "dbo.DeleteUserTopMovie";

      return _unitOfWorkProvider.ExecuteAsync(async connection =>
      {
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        var entries = await connection.QueryAsync<TopMovieEntry>("dbo.GetUserTopMovieList", new { userId }, transaction, commandType: CommandType.StoredProcedure);

        if (entries.Any(entry => entry.movie_id == movieId) != isOnTopList)
        {
          await connection.ExecuteAsync(procedure, new { movieId, userId }, transaction, commandType: CommandType.StoredProcedure);
        }

        await transaction.CommitAsync();

        return true;
      });
    }

    public Task SaveMovieCategory(long movieId, long categoryId, MovieFile? movedFile, string? newPath)
    {
      return _unitOfWorkProvider.ExecuteAsync(async connection =>
      {
        using var transaction = connection.BeginTransaction();
        await connection.ExecuteAsync("dbo.SetMovieCategory", new { movieId, categoryId }, transaction, commandType: CommandType.StoredProcedure);

        if (movedFile != null && newPath != null)
        {
          await connection.ExecuteAsync("dbo.UpdateMovieFile", new
          {
            movedFile.id,
            movieId,
            movedFile.folder,
            filepath = newPath,
            movedFile.resolution,
            movedFile.filesize,
            movedFile.crf,
            audioBitrate = movedFile.audio_bitrate,
            videoBitrate = movedFile.video_bitrate,
            videoCodecId = movedFile.video_codec_id,
            audioFormatId = movedFile.audio_format_id,
            videoTypeId = movedFile.video_type_id,
            audioChannelId = movedFile.audio_channel_id,
            fpsId = movedFile.fps_id,
            aspectRatio = movedFile.aspect_ratio,
            movedFile.runtime
          }, transaction, commandType: CommandType.StoredProcedure);
        }

        await transaction.CommitAsync();

        return true;
      });
    }

    private sealed class MovieDirectorRow
    {
      public long movie_id { get; set; }
      public string director_name { get; set; } = string.Empty;
    }

    private sealed class MovieWriterRow
    {
      public long movie_id { get; set; }
      public string writer_name { get; set; } = string.Empty;
    }

    private sealed class TopMovieEntry
    {
      public long movie_id { get; set; }
      public long position { get; set; }
    }

    public async IAsyncEnumerable<MovieModel> GetAllMovies()
    {
      var movieModels = await _unitOfWorkProvider.ExecuteAsync<List<MovieModel>>(async con =>
      {
        List<MovieModel> models = new List<MovieModel>();
        DynamicParameters parameters = new DynamicParameters();

        SearchDiagnostics.Write("dbo.GetMovie started.");
        var queryTimer = Stopwatch.StartNew();
        using SqlMapper.GridReader gridReader = await con.QueryMultipleAsync("dbo.GetMovie", parameters, null, null, CommandType.StoredProcedure);
        SearchDiagnostics.Write($"dbo.GetMovie returned the first result reader in {queryTimer.ElapsedMilliseconds} ms.");

        var movies = gridReader.Read<Movie>().ToList();
        var filesByMovie = gridReader.Read<MovieFile>().ToLookup(row => row.movie_id);
        var genresByMovie = gridReader.Read<MovieGenre>().ToLookup(row => row.movie_id);
        var languagesByMovie = gridReader.Read<MovieLanguage>().ToLookup(row => row.movie_id);
        var castByMovie = gridReader.Read<MovieCast>().ToLookup(row => row.movie_id);
        var seriesPositionsByMovie = gridReader.Read<MovieSeriesPosition>().ToLookup(row => row.movie_id);
        var seriesById = gridReader.Read<MovieSeries>().ToLookup(row => row.id);
        var categoriesByMovie = gridReader.Read<MovieCategory>().ToLookup(row => row.movie_id);
        var movieDirectors = gridReader.IsConsumed ? Enumerable.Empty<MovieDirector>() : gridReader.Read<MovieDirectorRow>().Select(row => new MovieDirector { MovieID = row.movie_id, DirectorName = row.director_name });
        var movieWriters = gridReader.IsConsumed ? Enumerable.Empty<MovieWriter>() : gridReader.Read<MovieWriterRow>().Select(row => new MovieWriter { MovieID = row.movie_id, WriterName = row.writer_name });
        var directorsByMovie = movieDirectors.ToLookup(director => director.MovieID);
        var writersByMovie = movieWriters.ToLookup(writer => writer.MovieID);

        foreach (Movie movie in movies)
        {
          MovieModel model = new MovieModel();
          model.Movie = movie;
          model.MovieFiles = filesByMovie[movie.id].ToList();
          model.MovieGenres = genresByMovie[movie.id].ToList();
          model.MovieLanguages = languagesByMovie[movie.id].ToList();
          model.MovieCast = castByMovie[movie.id].ToList();
          model.MovieDirectors = directorsByMovie[movie.id].ToList();
          model.MovieWriters = writersByMovie[movie.id].ToList();
          model.MovieSeriesPosition = seriesPositionsByMovie[movie.id].FirstOrDefault();
          model.MovieSeries = model.MovieSeriesPosition is { } position ? seriesById[position.series_id].FirstOrDefault() : null;
          model.MovieCategories = categoriesByMovie[movie.id].ToList();

          model.ImageUri = new Uri(new Uri($"{_imageBasePath}{movie.id}.jpg").AbsoluteUri);

          models.Add(model);
        }

        SearchDiagnostics.Write($"dbo.GetMovie read and mapped {models.Count} movies in {queryTimer.ElapsedMilliseconds} ms.");

        return models;
      });


      foreach (var model in movieModels)
      {
        yield return model;
      }
    }
  }
}