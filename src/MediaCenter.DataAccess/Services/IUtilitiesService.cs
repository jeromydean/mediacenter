using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.DataAccess.Services
{
  /// <summary>
  /// Data access for MediaCenter.Utilities. Every call goes through the existing stored procedures.
  /// </summary>
  public interface IUtilitiesService
  {
    // Catalog reads
    Task<IReadOnlyList<CatalogMovie>> GetMovies();

    Task<IReadOnlyList<CatalogTvShow>> GetTvShows();

    Task<IReadOnlyList<CatalogTvSeason>> GetTvSeasons();

    Task<IReadOnlyList<MovieSeriesEdit>> GetMovieSeries();

    Task<IReadOnlyList<UserEdit>> GetUsers();

    Task<IReadOnlyList<MoviePosition>> GetUserTopMovieList(long userId);

    // IMDb
    Task<IReadOnlyList<(long Id, ContentType ContentType)>> GetNextImdbList();

    Task<ContentEdit?> GetContent(long id, ContentType contentType);

    Task SaveContent(ContentEdit content);

    /// <summary>
    /// Cast picker: every movie and TV show in the library with any of these actors, matched by IMDb id where the library
    /// row has one, otherwise by name ignoring case and accents.
    /// </summary>
    Task<IReadOnlyList<CastLibraryTitle>> GetCastLibraryTitles(IReadOnlyCollection<CastMember> cast);

    /// <summary>
    /// Auto IMDB Updater: every movie and TV show loaded in full, with last update date and categories.
    /// </summary>
    Task<IReadOnlyList<ImdbUpdateCandidate>> GetImdbUpdateCandidates();

    // Import
    Task SaveImportedMovieFiles(ContentEdit movie, IReadOnlyList<VideoFileInfo> newFiles);

    Task<long> InsertTvSeason(long tvShowId, string seasonLabel);

    Task AddTvShowsToCategory(Category category, IReadOnlyCollection<long> tvShowIds);

    Task<long> InsertTvShowFile(long tvShowId, long tvShowSeasonId, VideoFileInfo file);

    // Series
    Task<bool> IsMovieSeriesTitleUnique(long seriesId, string seriesTitle);

    Task SaveMovieSeries(MovieSeriesEdit series);

    Task SaveTvSeasonMetadata(CatalogTvSeason season);

    // Categories, ownership, users, top list
    Task SaveMovieCategories(Category category, IReadOnlyCollection<long> movieIds);

    Task SaveMovieOwnership(IReadOnlyCollection<CatalogMovie> ownedMovies);

    Task SaveTvSeasonOwnership(IReadOnlyCollection<CatalogTvSeason> ownedSeasons);

    Task SaveUser(UserEdit user);

    Task SaveUserTopMovieList(long userId, IReadOnlyCollection<MoviePosition> positions);

    // Orphans
    Task<IReadOnlyList<MovieDirectory>> GetMovieDirectories();

    Task<TvDirectories> GetTvDirectories();

    Task<Dictionary<string, long>> GetTvSeasonsMissingEpisodes();

    Task<Dictionary<string, long>> GetTvShowsMissingSeasons();

    Task<Dictionary<string, long>> GetMovieUniqueTitlesMissingFolders();

    Task<HashSet<string>> GetMovieImageFileNames();

    Task<HashSet<string>> GetTvShowImageFileNames();

    Task<IReadOnlyList<string>> GetMoviesNotCategorized();

    Task<IReadOnlyList<string>> GetTvShowsNotCategorized();

    Task<int> GetTvShowFileCountByShow(long tvShowId);

    Task<int> GetTvShowFileCountBySeason(long tvShowSeasonId);

    Task<int> GetTvShowSeasonCount(long tvShowId);

    Task DeleteMovie(long movieId);

    Task DeleteMovieFile(long movieFileId);

    Task DeleteTvShow(long tvShowId);

    Task DeleteTvShowSeason(long tvShowSeasonId);

    Task DeleteTvShowFile(long tvShowFileId);
  }
}
