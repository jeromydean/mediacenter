using System.Data;
using Dapper;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.DataAccess.Services
{
  public partial class UtilitiesService
  {
    public Task<bool> IsMovieSeriesTitleUnique(long seriesId, string seriesTitle)
    {
      return Query(async connection =>
      {
        var matches = await connection.QueryAsync("dbo.IsMovieSeriesTitleUnique", new { seriesTitle, seriesId }, commandType: CommandType.StoredProcedure);

        return !matches.Any();
      });
    }

    public Task SaveMovieSeries(MovieSeriesEdit series)
    {
      return InTransaction(async (connection, transaction) =>
      {
        var parameters = new DynamicParameters();
        parameters.Add("seriesTitle", NullIfBlank(series.SeriesTitle));
        parameters.Add("moviePositions", MoviePositionTable(series.Positions));

        if (series.Id > 0)
        {
          parameters.Add("id", series.Id);
          await connection.ExecuteAsync("dbo.UpdateMovieSeries", parameters, transaction, commandType: CommandType.StoredProcedure);

          return;
        }

        await connection.ExecuteAsync("dbo.InsertMovieSeries", parameters, transaction, commandType: CommandType.StoredProcedure);

        // dbo.InsertMovieSeries returns no ID; series titles are unique, so read it back by title.
        using var results = await connection.QueryMultipleAsync("dbo.GetMovieSeries", transaction: transaction, commandType: CommandType.StoredProcedure);
        await results.ReadAsync();
        var created = (await results.ReadAsync<SeriesRow>())
          .Where(row => string.Equals(row.series_title, series.SeriesTitle, StringComparison.OrdinalIgnoreCase))
          .OrderByDescending(row => row.id)
          .FirstOrDefault();

        series.Id = created?.id ?? 0;
      });
    }

    public Task SaveTvSeasonMetadata(CatalogTvSeason season)
    {
      // NULL ownership keeps the current value, so metadata edits never change ownership.
      return Execute("dbo.UpdateTVShowSeason", new
      {
        id = season.Id,
        tvShowId = season.TvShowId,
        tvShowSeasonLabel = NullIfBlank(season.Label),
        tvShowSeasonDisplayLabel = NullIfBlank(season.DisplayLabel),
        position = season.Position,
        ownThisSeason = (long?)null
      });
    }

    public Task SaveMovieCategories(Category category, IReadOnlyCollection<long> movieIds)
    {
      return Execute("dbo.UpdateMovieCategories", new
      {
        categoryId = (long)category,
        movieIds = BigIntTable(movieIds)
      });
    }

    public Task SaveMovieOwnership(IReadOnlyCollection<CatalogMovie> ownedMovies)
    {
      return Execute("dbo.SetMoviesOwned", new
      {
        movies = IdTypeTable(ownedMovies.Select(movie => (movie.Id, (long)movie.Ownership)))
      });
    }

    public Task SaveTvSeasonOwnership(IReadOnlyCollection<CatalogTvSeason> ownedSeasons)
    {
      return Execute("dbo.SetTVShowSeasonsOwned", new
      {
        seasons = IdTypeTable(ownedSeasons.Select(season => (season.Id, (long)season.Ownership)))
      });
    }

    public Task SaveUser(UserEdit user)
    {
      return InTransaction(async (connection, transaction) =>
      {
        var parameters = new DynamicParameters();
        parameters.Add("displayName", NullIfBlank(user.DisplayName));
        parameters.Add("login", NullIfBlank(user.Login));
        parameters.Add("password", NullIfBlank(user.Password));

        if (user.Id > 0)
        {
          parameters.Add("userId", user.Id);
          await connection.ExecuteAsync("dbo.UpdateUser", parameters, transaction, commandType: CommandType.StoredProcedure);
        }
        else
        {
          user.Id = await connection.ExecuteScalarAsync<long>("dbo.InsertUser", parameters, transaction, commandType: CommandType.StoredProcedure);
        }
      });
    }

    public Task SaveUserTopMovieList(long userId, IReadOnlyCollection<MoviePosition> positions)
    {
      return Execute("dbo.UpdateUserTopMovieList", new
      {
        userId,
        moviePositions = MoviePositionTable(positions)
      });
    }
  }
}
