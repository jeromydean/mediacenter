using System.Data;
using Dapper;
using MediaCenter.Common.Models;

namespace MediaCenter.DataAccess.Services
{
  public partial class MovieService
  {
    public Task<IReadOnlyList<TvShowModel>> GetTvShows()
    {
      return _unitOfWorkProvider.ExecuteAsync<IReadOnlyList<TvShowModel>>(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetTVShow", commandType: CommandType.StoredProcedure);

        var shows = await results.ReadAsync<TvShowRow>();
        var seasons = (await results.ReadAsync<TvSeasonRow>()).ToLookup(season => season.tv_show_id);
        var files = (await results.ReadAsync<TvFileRow>()).ToLookup(file => file.tv_show_season_id);
        var genres = (await results.ReadAsync<TvGenreRow>()).ToLookup(genre => genre.tv_show_id);
        var languages = (await results.ReadAsync<TvLanguageRow>()).ToLookup(language => language.tv_show_id);
        var cast = (await results.ReadAsync<TvCastRow>()).ToLookup(actor => actor.tv_show_id);
        var categories = (await results.ReadAsync<TvCategoryRow>()).ToLookup(category => category.tv_show_id);
        var directors = results.IsConsumed ? Enumerable.Empty<TvDirectorRow>() : await results.ReadAsync<TvDirectorRow>();
        var writers = results.IsConsumed ? Enumerable.Empty<TvWriterRow>() : await results.ReadAsync<TvWriterRow>();
        var directorsByShow = directors.ToLookup(director => director.tv_show_id);
        var writersByShow = writers.ToLookup(writer => writer.tv_show_id);

        var models = new List<TvShowModel>();

        foreach (var show in shows)
        {
          show.unique_movie_title = show.unique_show_title;
          var cover = new MovieModel
          {
            Movie = show,
            TvRuntimeMinutes = show.Runtime,
            ImageUri = new Uri($"{_imageBasePath}{show.id}.jpg"),
            MovieGenres = genres[show.id].Cast<MovieGenre>().ToList(),
            MovieLanguages = languages[show.id].Cast<MovieLanguage>().ToList(),
            MovieCast = cast[show.id].Cast<MovieCast>().ToList(),
            MovieCategories = categories[show.id].Cast<MovieCategory>().ToList(),
            MovieDirectors = directorsByShow[show.id].Select(row => new MovieDirector { DirectorName = row.director_name }).ToList(),
            MovieWriters = writersByShow[show.id].Select(row => new MovieWriter { WriterName = row.writer_name }).ToList()
          };

          var seasonModels = seasons[show.id].OrderBy(season => season.position).Select(season => new MovieModel
          {
            Movie = show,
            TvRuntimeMinutes = show.Runtime,
            TvSeason = new TvSeason(season.ID, season.tv_show_season_display_label, new Uri($"{_imageBasePath}{season.ID}.jpg"), season.own_this_season),
            ImageUri = cover.ImageUri,
            MovieGenres = cover.MovieGenres,
            MovieLanguages = cover.MovieLanguages,
            MovieCast = cover.MovieCast,
            MovieCategories = cover.MovieCategories,
            MovieDirectors = cover.MovieDirectors,
            MovieWriters = cover.MovieWriters,
            MovieFiles = files[season.ID].OrderByDescending(file => file.video_type_id).ThenBy(file => file.folder, StringComparer.OrdinalIgnoreCase).Cast<MovieFile>().ToList()
          }).ToArray();

          models.Add(new TvShowModel(cover, seasonModels));
        }

        return models;
      });
    }

    public Task<(int Count, DateTime? LastViewed, long[] LastViewerIds)> GetTvSeasonViewingHistory(long seasonId)
    {
      return GetViewingHistory("dbo.GetTVShowSeasonViews", new { tvShowSeasonId = seasonId, userId = (long?)null });
    }

    public Task SaveTvSeasonView(long showId, long seasonId, IReadOnlyCollection<long> userIds)
    {
      return SaveView("dbo.InsertTVShowSeasonView", new { tvShowId = showId, tvShowSeasonId = seasonId }, userIds);
    }

    private sealed class TvShowRow : Movie
    {
      public string unique_show_title { get; set; } = string.Empty;
      public long Runtime { get; set; }
    }

    private sealed class TvSeasonRow
    {
      public long ID { get; set; }
      public long tv_show_id { get; set; }
      public string? tv_show_season_display_label { get; set; }
      public long position { get; set; }
      public long own_this_season { get; set; }
    }

    private sealed class TvFileRow : MovieFile
    {
      public long tv_show_season_id { get; set; }
    }

    private sealed class TvGenreRow : MovieGenre
    {
      public long tv_show_id { get; set; }
    }

    private sealed class TvLanguageRow : MovieLanguage
    {
      public long tv_show_id { get; set; }
    }

    private sealed class TvCastRow : MovieCast
    {
      public long tv_show_id { get; set; }
    }

    private sealed class TvCategoryRow : MovieCategory
    {
      public long tv_show_id { get; set; }
    }

    private sealed class TvDirectorRow
    {
      public long tv_show_id { get; set; }
      public string director_name { get; set; } = string.Empty;
    }

    private sealed class TvWriterRow
    {
      public long tv_show_id { get; set; }
      public string writer_name { get; set; } = string.Empty;
    }
  }
}
