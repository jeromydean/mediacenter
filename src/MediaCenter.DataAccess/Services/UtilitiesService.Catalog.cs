using System.Data;
using Dapper;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.DataAccess.Services
{
  public partial class UtilitiesService
  {
    public Task<IReadOnlyList<CatalogMovie>> GetMovies()
    {
      return Query<IReadOnlyList<CatalogMovie>>(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetMovie", new { id = (long?)null }, commandType: CommandType.StoredProcedure);

        var movies = (await results.ReadAsync<MovieRow>()).ToList();
        var foldersByMovie = (await results.ReadAsync<MovieFileRow>()).ToLookup(row => row.movie_id);
        await results.ReadAsync();
        await results.ReadAsync();
        await results.ReadAsync();
        var moviesInSeries = (await results.ReadAsync<SeriesPositionRow>()).Select(row => row.movie_id).ToHashSet();
        await results.ReadAsync();
        var categoriesByMovie = (await results.ReadAsync<MovieCategoryRow>()).ToLookup(row => row.movie_id, row => (Category)row.category_id);

        return movies.Select(row =>
        {
          var movie = new CatalogMovie
          {
            Id = row.id,
            UniqueTitle = row.unique_movie_title ?? string.Empty,
            Title = row.title ?? string.Empty,
            Year = row.year,
            Ownership = (OwnershipType)row.own_this_movie,
            IsInSeries = moviesInSeries.Contains(row.id)
          };

          foreach (var file in foldersByMovie[row.id])
          {
            movie.Folders.Add(file.folder ?? string.Empty);
            movie.FolderVideoTypes.Add((VideoType)file.video_type_id);
          }
          movie.Categories.AddRange(categoriesByMovie[row.id]);

          return movie;
        }).ToArray();
      });
    }

    public Task<IReadOnlyList<CatalogTvShow>> GetTvShows()
    {
      return Query<IReadOnlyList<CatalogTvShow>>(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetTVShow", new { id = (long?)null }, commandType: CommandType.StoredProcedure);

        var shows = (await results.ReadAsync<TvShowRow>()).ToList();
        var seasons = (await results.ReadAsync<TvSeasonRow>()).ToList();
        var foldersBySeason = (await results.ReadAsync<TvShowFileRow>()).ToLookup(row => row.tv_show_season_id, row => row.folder ?? string.Empty);
        var seasonsByShow = seasons.ToLookup(row => row.tv_show_id);

        return shows.Select(row =>
        {
          var show = new CatalogTvShow
          {
            Id = row.id,
            UniqueTitle = row.unique_show_title ?? string.Empty,
            Title = row.title ?? string.Empty,
            Year = row.year
          };

          foreach (var seasonRow in seasonsByShow[row.id])
          {
            var season = ToSeason(seasonRow, show.Title);
            season.EpisodeFolders.AddRange(foldersBySeason[seasonRow.id]);
            show.Seasons.Add(season);
          }

          return show;
        }).ToArray();
      });
    }

    public Task<IReadOnlyList<CatalogTvSeason>> GetTvSeasons()
    {
      return Query<IReadOnlyList<CatalogTvSeason>>(async connection =>
      {
        var rows = await connection.QueryAsync<TvSeasonRow>("dbo.GetTVShowSeason", new { id = (long?)null }, commandType: CommandType.StoredProcedure);

        return rows.Select(row => ToSeason(row, row.title ?? string.Empty)).ToArray();
      });
    }

    public Task<IReadOnlyList<MovieSeriesEdit>> GetMovieSeries()
    {
      return Query<IReadOnlyList<MovieSeriesEdit>>(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetMovieSeries", commandType: CommandType.StoredProcedure);

        var positionsBySeries = (await results.ReadAsync<SeriesPositionRow>()).ToLookup(row => row.series_id);
        var series = await results.ReadAsync<SeriesRow>();

        return series.Select(row =>
        {
          var edit = new MovieSeriesEdit
          {
            Id = row.id,
            SeriesTitle = row.series_title ?? string.Empty
          };

          edit.Positions.AddRange(positionsBySeries[row.id].Select(position => new MoviePosition(position.movie_id, position.position)));

          return edit;
        }).ToArray();
      });
    }

    public Task<IReadOnlyList<UserEdit>> GetUsers()
    {
      return Query<IReadOnlyList<UserEdit>>(async connection =>
      {
        var rows = await connection.QueryAsync<UserRow>("dbo.GetUser", new { id = (long?)null }, commandType: CommandType.StoredProcedure);

        return rows.Select(row => new UserEdit
        {
          Id = row.id,
          DisplayName = row.display_name ?? string.Empty,
          Login = row.login ?? string.Empty,
          Password = row.password ?? string.Empty,
          LastUpdateDate = row.last_update_date
        }).ToArray();
      });
    }

    public Task<IReadOnlyList<MoviePosition>> GetUserTopMovieList(long userId)
    {
      return Query<IReadOnlyList<MoviePosition>>(async connection =>
      {
        var rows = await connection.QueryAsync<TopMovieRow>("dbo.GetUserTopMovieList", new { userId }, commandType: CommandType.StoredProcedure);

        return rows.Select(row => new MoviePosition(row.movie_id, row.position)).ToArray();
      });
    }

    private static CatalogTvSeason ToSeason(TvSeasonRow row, string showTitle)
    {
      return new CatalogTvSeason
      {
        Id = row.id,
        TvShowId = row.tv_show_id,
        ShowTitle = showTitle,
        Label = row.tv_show_season_label ?? string.Empty,
        DisplayLabel = row.tv_show_season_display_label ?? string.Empty,
        Position = row.position,
        Ownership = (OwnershipType)row.own_this_season
      };
    }

    private sealed class MovieRow
    {
      public long id { get; set; }
      public string? unique_movie_title { get; set; }
      public string? title { get; set; }
      public long year { get; set; }
      public string? imdb_link { get; set; }
      public decimal rating { get; set; }
      public long votes { get; set; }
      public string? summary { get; set; }
      public long own_this_movie { get; set; }
      public long mpaa_rating_id { get; set; }
    }

    private sealed class MovieFileRow
    {
      public long movie_id { get; set; }
      public string? folder { get; set; }
      public long video_type_id { get; set; }
    }

    private sealed class MovieCategoryRow
    {
      public long movie_id { get; set; }
      public long category_id { get; set; }
    }

    private sealed class SeriesPositionRow
    {
      public long series_id { get; set; }
      public long movie_id { get; set; }
      public long position { get; set; }
    }

    private sealed class SeriesRow
    {
      public long id { get; set; }
      public string? series_title { get; set; }
    }

    private sealed class TvShowRow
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
    }

    private sealed class TvSeasonRow
    {
      public long id { get; set; }
      public long tv_show_id { get; set; }
      public string? title { get; set; }
      public string? tv_show_season_label { get; set; }
      public string? tv_show_season_display_label { get; set; }
      public long position { get; set; }
      public long own_this_season { get; set; }
    }

    private sealed class TvShowFileRow
    {
      public long tv_show_season_id { get; set; }
      public string? folder { get; set; }
    }

    private sealed class UserRow
    {
      public long id { get; set; }
      public string? display_name { get; set; }
      public string? login { get; set; }
      public string? password { get; set; }
      public DateTime last_update_date { get; set; }
    }

    private sealed class TopMovieRow
    {
      public long movie_id { get; set; }
      public long position { get; set; }
    }
  }
}
