using MediaCenter.Common.Models;

namespace MediaCenter.DataAccess.Services
{
  public interface IMovieService
  {
    IAsyncEnumerable<MovieModel> GetAllMovies();

    Task<IReadOnlyList<CatalogView>> GetCatalogViews();

    Task<IReadOnlyList<TvShowModel>> GetTvShows();

    Task<(int Count, DateTime? LastViewed, long[] LastViewerIds)> GetTvSeasonViewingHistory(long seasonId);

    Task SaveTvSeasonView(long showId, long seasonId, IReadOnlyCollection<long> userIds);

    Task<IReadOnlyList<MovieViewer>> GetMovieViewers();

    Task SaveMovieView(long movieId, IReadOnlyCollection<long> userIds);

    Task<(int Count, DateTime? LastViewed, long[] LastViewerIds)> GetMovieViewingHistory(long movieId);

    Task<IReadOnlyList<TopListMovie>> GetTopMovies(long userId);

    Task MoveTopMoviePosition(long userId, long movieId, long targetMovieId);

    Task SetTopMovieMembership(long movieId, long userId, bool isOnTopList);

    Task SaveMovieCategory(long movieId, long categoryId, MovieFile? movedFile, string? newPath);
  }
}