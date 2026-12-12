using System.Data;
using Dapper;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.DataAccess.Services
{
  public partial class UtilitiesService
  {
    private const string IMAGE_EXTENSION = ".jpg";

    public Task<IReadOnlyList<MovieDirectory>> GetMovieDirectories()
    {
      return Query<IReadOnlyList<MovieDirectory>>(async connection =>
      {
        var rows = await connection.QueryAsync<DirectoryRow>("dbo.GetMovieDirectories", commandType: CommandType.StoredProcedure);

        return rows.Select(row => new MovieDirectory(row.id, row.folder ?? string.Empty, row.filepath ?? string.Empty)).ToArray();
      });
    }

    public Task<TvDirectories> GetTvDirectories()
    {
      return Query(async connection =>
      {
        using var results = await connection.QueryMultipleAsync("dbo.GetTVDirectories", commandType: CommandType.StoredProcedure);
        var directories = new TvDirectories();

        foreach (var show in await results.ReadAsync<NamedIdRow>())
        {
          directories.TvShows.Add(show.unique_show_title ?? string.Empty, show.id);
        }

        foreach (var season in await results.ReadAsync<NamedIdRow>())
        {
          directories.TvShowSeasons.Add(season.season_long_name ?? string.Empty, season.id);
        }

        foreach (var file in await results.ReadAsync<DirectoryRow>())
        {
          directories.TvShowFileFolders.Add(file.folder ?? string.Empty, file.id);
          directories.TvShowFileFilePaths.Add(file.filepath ?? string.Empty, file.id);
        }

        return directories;
      });
    }

    public Task<Dictionary<string, long>> GetTvSeasonsMissingEpisodes()
    {
      return GetNamedIds("dbo.GetTVShowSeasonsMissingEpisodes", row => row.season_long_name);
    }

    public Task<Dictionary<string, long>> GetTvShowsMissingSeasons()
    {
      return GetNamedIds("dbo.GetTVShowsMissingSeasons", row => row.unique_show_title);
    }

    public Task<Dictionary<string, long>> GetMovieUniqueTitlesMissingFolders()
    {
      return GetNamedIds("dbo.GetMovieUniqueTitlesMissingFolders", row => row.unique_movie_title);
    }

    public Task<HashSet<string>> GetMovieImageFileNames()
    {
      return GetImageFileNames("dbo.GetMovieIDs");
    }

    public Task<HashSet<string>> GetTvShowImageFileNames()
    {
      return GetImageFileNames("dbo.GetTVShowIDs");
    }

    public Task<IReadOnlyList<string>> GetMoviesNotCategorized()
    {
      return GetTitles("dbo.GetMoviesNotCategorized", row => row.unique_movie_title);
    }

    public Task<IReadOnlyList<string>> GetTvShowsNotCategorized()
    {
      return GetTitles("dbo.GetTVShowsNotCategorized", row => row.unique_show_title);
    }

    public Task<int> GetTvShowFileCountByShow(long tvShowId)
    {
      return GetCount("dbo.GetTVShowFileCount", new { tvShowSeasonId = (long?)null, tvShowId = tvShowId > 0 ? tvShowId : (long?)null });
    }

    public Task<int> GetTvShowFileCountBySeason(long tvShowSeasonId)
    {
      return GetCount("dbo.GetTVShowFileCount", new { tvShowSeasonId = tvShowSeasonId > 0 ? tvShowSeasonId : (long?)null, tvShowId = (long?)null });
    }

    public Task<int> GetTvShowSeasonCount(long tvShowId)
    {
      return GetCount("dbo.GetTVShowSeasonCount", new { tvShowId });
    }

    public Task DeleteMovie(long movieId)
    {
      return Execute("dbo.DeleteMovie", new { movieId });
    }

    public Task DeleteMovieFile(long movieFileId)
    {
      return Execute("dbo.DeleteMovieFile", new { id = movieFileId });
    }

    public Task DeleteTvShow(long tvShowId)
    {
      return Execute("dbo.DeleteTVShow", new { tvShowId });
    }

    public Task DeleteTvShowSeason(long tvShowSeasonId)
    {
      return Execute("dbo.DeleteTVShowSeason", new { tvShowSeasonId });
    }

    public Task DeleteTvShowFile(long tvShowFileId)
    {
      return Execute("dbo.DeleteTVShowFile", new { id = tvShowFileId });
    }

    private Task<Dictionary<string, long>> GetNamedIds(string procedure, Func<NamedIdRow, string?> name)
    {
      return Query(async connection =>
      {
        var rows = await connection.QueryAsync<NamedIdRow>(procedure, commandType: CommandType.StoredProcedure);
        var ids = new Dictionary<string, long>();

        foreach (var row in rows)
        {
          ids.Add(name(row) ?? string.Empty, row.id);
        }

        return ids;
      });
    }

    private Task<HashSet<string>> GetImageFileNames(string procedure)
    {
      return Query(async connection =>
      {
        var ids = await connection.QueryAsync<long>(procedure, commandType: CommandType.StoredProcedure);

        return ids.Select(id => id + IMAGE_EXTENSION).ToHashSet();
      });
    }

    private Task<IReadOnlyList<string>> GetTitles(string procedure, Func<NamedIdRow, string?> title)
    {
      return Query<IReadOnlyList<string>>(async connection =>
      {
        var rows = await connection.QueryAsync<NamedIdRow>(procedure, commandType: CommandType.StoredProcedure);

        return rows.Select(row => title(row) ?? string.Empty).ToArray();
      });
    }

    private Task<int> GetCount(string procedure, object parameters)
    {
      return Query(connection => connection.ExecuteScalarAsync<int>(procedure, parameters, commandType: CommandType.StoredProcedure));
    }

    private sealed class DirectoryRow
    {
      public long id { get; set; }
      public string? folder { get; set; }
      public string? filepath { get; set; }
    }

    private sealed class NamedIdRow
    {
      public long id { get; set; }
      public string? unique_show_title { get; set; }
      public string? unique_movie_title { get; set; }
      public string? season_long_name { get; set; }
    }
  }
}
