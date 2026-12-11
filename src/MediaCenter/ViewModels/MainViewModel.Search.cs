using MediaCenter.Common;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models;

namespace MediaCenter.ViewModels
{
  public partial class MainViewModel
  {
    private const long FIRST_CHILD_VIEWER_ID = 1001;
    private const long SECOND_CHILD_VIEWER_ID = 1002;

    private SearchFilters _appliedFilters = new SearchFilters();
    private IReadOnlyList<CatalogView> _views = Array.Empty<CatalogView>();
    private MovieModel[] _matches = Array.Empty<MovieModel>();
    private PreviousViewRow[] _previousViews = Array.Empty<PreviousViewRow>();
    private int _currentPage = 1;
    private bool _catalogLoaded;
    private bool _showingTopList;
    private Task<bool>? _initialCatalogLoad;

    [ObservableProperty]
    private bool _isInitialSearchPending = true;

    [ObservableProperty]
    private string _searchTitle = string.Empty;

    [ObservableProperty]
    private bool _includeMovies = true;

    [ObservableProperty]
    private bool _includeTvShows;

    [ObservableProperty]
    private string _firstLetter = string.Empty;

    [ObservableProperty]
    private Genre _selectedGenre;

    [ObservableProperty]
    private int _selectedYear;

    [ObservableProperty]
    private OwnershipType _ownership;

    [ObservableProperty]
    private MPAARatingComparer _mpaaComparer;

    [ObservableProperty]
    private MPAARating _selectedMpaaRating;

    [ObservableProperty]
    private Viewed _viewComparer;

    [ObservableProperty]
    private int _viewCount;

    [ObservableProperty]
    private bool _notViewedWithChildren;

    [ObservableProperty]
    private Sort _sortBy;

    [ObservableProperty]
    private bool _sortDescending;

    [ObservableProperty]
    private bool _isSearchBusy;

    [ObservableProperty]
    private string? _searchError;

    [ObservableProperty]
    private bool _showingPreviousViews;

    public IReadOnlyList<CategoryChoice> CategoryOptions { get; } = Enum.GetValues<Category>().Select(category => new CategoryChoice(category)).ToArray();
    public string[] FirstLetters { get; } = new[] { string.Empty }.Concat("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(letter => letter.ToString())).ToArray();
    public IReadOnlyList<KeyValuePair<int, string>> Years { get; } = new[] { KeyValuePair.Create(0, string.Empty) }
      .Concat(Enumerable.Range(1900, DateTime.Today.Year - 1899).Reverse().Select(year => KeyValuePair.Create(year, year.ToString()))).ToArray();
    public IReadOnlyList<KeyValuePair<Genre, string>> Genres { get; } = Options(Genre.None);
    public IReadOnlyList<KeyValuePair<OwnershipType, string>> OwnershipOptions { get; } = Options(OwnershipType.None);
    public IReadOnlyList<KeyValuePair<MPAARating, string>> MpaaRatings { get; } = Options(MPAARating.None);
    public IReadOnlyList<KeyValuePair<MPAARatingComparer, string>> MpaaComparers { get; } = new[]
    {
      KeyValuePair.Create(MPAARatingComparer.All, ""),
      KeyValuePair.Create(MPAARatingComparer.MPAARatingLessThan, "<"),
      KeyValuePair.Create(MPAARatingComparer.MPAARatingEqual, "="),
      KeyValuePair.Create(MPAARatingComparer.MPAARatingGreaterThan, ">")
    };
    public IReadOnlyList<KeyValuePair<Viewed, string>> ViewComparers { get; } = new[]
    {
      KeyValuePair.Create(Viewed.All, ""),
      KeyValuePair.Create(Viewed.PreviouslyViewedLess, "<"),
      KeyValuePair.Create(Viewed.PreviouslyViewedEqual, "="),
      KeyValuePair.Create(Viewed.PreviouslyViewedGreater, ">")
    };
    public IReadOnlyList<KeyValuePair<Sort, string>> SortOptions { get; } = Options(Sort.None);

    public IReadOnlyList<MovieModel> VisibleContent => _matches.Skip((_currentPage - 1) * Settings.MaxCoversPerPage).Take(Settings.MaxCoversPerPage).ToArray();

    public IReadOnlyList<PreviousViewRow> VisiblePreviousViews => _previousViews.Skip((_currentPage - 1) * Settings.MaxPreviousViewsPerPage).Take(Settings.MaxPreviousViewsPerPage).ToArray();

    public string MatchCount => ShowingPreviousViews ? $"{_previousViews.Length:N0} Total Views" : $"{_matches.Length:N0} Matches";

    public bool ShowingTopList => _showingTopList;
    public int CurrentPage => _currentPage;

    public int TotalPages => ShowingPreviousViews
      ? Math.Max(1, (int)Math.Ceiling((double)_previousViews.Length / Settings.MaxPreviousViewsPerPage))
      : Math.Max(1, (int)Math.Ceiling((double)_matches.Length / Settings.MaxCoversPerPage));

    public IAsyncRelayCommand PreviousPageCommand { get; }
    public IAsyncRelayCommand NextPageCommand { get; }
    internal Func<Action, Task>? CoverPageTransition { get; set; }

    private Task Initialize()
    {
      return _catalogLoaded || IsSearchBusy ? Task.CompletedTask : _initialCatalogLoad ??= ReloadCatalog(_appliedFilters, publishResults: false);
    }

    public Task<bool> ReloadCatalog()
    {
      return ReloadCatalog(ReadSearchFields());
    }

    private Task<bool> ReloadCatalog(SearchFilters filters, bool publishResults = true)
    {
      return RunSearch(async () =>
      {
        var loadTvShows = _tvShows != null || filters.IncludeTvShows;
        var catalog = await Task.Run(async () =>
        {
          var movies = new List<MovieModel>();

          await foreach (var movie in _movieService.GetAllMovies())
          {
            movies.Add(movie);
          }

          var tvShows = loadTvShows ? await _movieService.GetTvShows() : null;
          var views = filters.NeedsViews ? await _movieService.GetCatalogViews() : Array.Empty<CatalogView>();

          return (Movies: movies, TvShows: tvShows, Views: views);
        });

        Movies = new ObservableCollection<MovieModel>(catalog.Movies);
        _catalogLoaded = true;
        _tvShows = catalog.TvShows;
        _views = catalog.Views;

        if (publishResults)
        {
          _appliedFilters = filters;
          ShowCatalogResults(filters);
        }
      });
    }

    private SearchFilters ReadSearchFields()
    {
      return new SearchFilters
      {
        Title = SearchTitle.Trim(),
        IncludeMovies = IncludeMovies || !IncludeTvShows,
        IncludeTvShows = IncludeTvShows,
        Categories = CategoryOptions.Where(option => option.IsSelected).Select(option => option.Category).ToHashSet(),
        Letter = FirstLetter,
        Genre = SelectedGenre,
        Year = SelectedYear,
        Ownership = Ownership,
        MpaaComparer = MpaaComparer,
        MpaaRating = SelectedMpaaRating,
        ViewComparer = ViewComparer,
        ViewCount = ViewCount,
        NotViewedWithChildren = NotViewedWithChildren,
        SortBy = SortBy,
        Descending = SortDescending
      };
    }

    public async Task<bool> ApplySearch()
    {
      var filters = ReadSearchFields();

      if (_initialCatalogLoad is { } initialLoad)
      {
        if (!await initialLoad)
        {
          _initialCatalogLoad = null;

          return false;
        }
      }

      if (!_catalogLoaded)
      {
        var loaded = await ReloadCatalog(filters);

        if (loaded)
        {
          IsInitialSearchPending = false;
        }

        return loaded;
      }

      return await RunSearch(async () =>
      {
        if (filters.IncludeTvShows && _tvShows == null)
        {
          _tvShows = await _movieService.GetTvShows();
        }

        if (filters.NeedsViews)
        {
          _views = await _movieService.GetCatalogViews();
        }

        _appliedFilters = filters;
        ShowCatalogResults(filters);
        IsInitialSearchPending = false;
      });
    }

    public void ClearSearch()
    {
      SearchTitle = string.Empty;
      IncludeMovies = true;
      IncludeTvShows = false;
      FirstLetter = string.Empty;
      SelectedGenre = Genre.None;
      SelectedYear = 0;
      Ownership = OwnershipType.None;
      MpaaComparer = MPAARatingComparer.All;
      SelectedMpaaRating = MPAARating.None;
      ViewComparer = Viewed.All;
      ViewCount = 0;
      NotViewedWithChildren = false;
      SortBy = Sort.None;
      SortDescending = false;
      SearchError = null;

      foreach (var option in CategoryOptions)
      {
        option.IsSelected = false;
      }
    }

    public Task<bool> ShowTopList()
    {
      return RunSearch(async () =>
      {
        var entries = await _movieService.GetTopMovies(Settings.DefaultUser);

        ShowTopListResults(entries, resetPage: true);
      });
    }

    public int GetTopListMoveLimit(MovieModel movie, int direction)
    {
      var index = Array.IndexOf(_matches, movie);

      if (!_showingTopList || index < 0)
      {
        return 0;
      }

      return direction < 0 ? index : _matches.Length - index - 1;
    }

    public async Task MoveTopListMovie(MovieModel movie, int offset)
    {
      var moveLimit = GetTopListMoveLimit(movie, offset);

      if (movie.Movie == null || offset == 0 || moveLimit == 0)
      {
        return;
      }

      var index = Array.IndexOf(_matches, movie);
      var targetIndex = index + Math.Clamp(offset, -moveLimit, moveLimit);
      await _movieService.MoveTopMoviePosition(Settings.DefaultUser, movie.Movie.id, _matches[targetIndex].Movie!.id);
      var entries = await _movieService.GetTopMovies(Settings.DefaultUser);

      if (_showingTopList)
      {
        ShowTopListResults(entries, resetPage: false);
      }
    }

    private void ShowTopListResults(IReadOnlyList<TopListMovie> entries, bool resetPage)
    {
      var movies = Movies.ToDictionary(movie => movie.Movie!.id);
      var matches = new List<MovieModel>();

      foreach (var entry in entries)
      {
        if (movies.TryGetValue(entry.MovieId, out var movie))
        {
          movie.TopListPosition = entry.Position;
          matches.Add(movie);
        }
      }

      _matches = matches.ToArray();
      _showingTopList = true;
      ShowingPreviousViews = false;
      _currentPage = resetPage ? 1 : Math.Min(_currentPage, TotalPages);

      NotifyPageChanged();
    }

    public Task<bool> ShowPreviousViews()
    {
      return RunSearch(async () =>
      {
        _tvShows ??= await _movieService.GetTvShows();
        _views = await _movieService.GetCatalogViews();
        var users = await _movieService.GetMovieViewers();
        ShowPreviousViewResults(users);
      });
    }

    internal Task GoToPageAsync(int page)
    {
      if (page < 1 || page > TotalPages || page == _currentPage)
      {
        return Task.CompletedTask;
      }

      if (!ShowingPreviousViews && CoverPageTransition is { } transition)
      {
        return transition(() => GoToPage(page));
      }

      GoToPage(page);

      return Task.CompletedTask;
    }

    public bool GoToPage(int page)
    {
      if (page < 1 || page > TotalPages)
      {
        return false;
      }

      if (page != _currentPage)
      {
        _currentPage = page;
        NotifyPageChanged();
      }

      return true;
    }

    private async Task<bool> RunSearch(Func<Task> search)
    {
      if (IsSearchBusy)
      {
        return false;
      }

      IsSearchBusy = true;
      SearchError = null;

      try
      {
        await search();

        return true;
      }
      catch (Exception error)
      {
        SearchDiagnostics.Write($"Search failed ({error.GetType().Name}): {error.Message}{Environment.NewLine}{error.StackTrace}");
        SearchError = error.Message;

        return false;
      }
      finally
      {
        IsSearchBusy = false;
      }
    }

    private void ShowCatalogResults(SearchFilters filters, bool resetPage = true)
    {
      var shows = filters.IncludeTvShows && _tvShows != null ? _tvShows : Array.Empty<TvShowModel>();
      var showSeasons = shows.ToDictionary(show => show.Cover.Movie!.id, show => show.Seasons.FirstOrDefault()?.TvSeason);
      var viewCounts = filters.ViewComparer == Viewed.All ? null : _views.ToLookup(view => (view.IsTvSeason, view.ContentId));

      var watchedWithChildren = filters.NotViewedWithChildren
        ? _views.Where(view => !view.IsTvSeason && view.ViewerIds.Any(id => id == FIRST_CHILD_VIEWER_ID || id == SECOND_CHILD_VIEWER_ID)).Select(view => view.ContentId).ToHashSet()
        : null;

      var titlePattern = CreateTitlePattern(filters.Title);
      var movies = filters.IncludeMovies ? (IEnumerable<MovieModel>)Movies : Array.Empty<MovieModel>();

      var matches = movies.Concat(shows.Select(show => show.Cover)).Where(content =>
      {
        var movie = content.Movie!;

        if (titlePattern != null
            && !titlePattern.IsMatch(movie.title ?? string.Empty)
            && !titlePattern.IsMatch(content.Title)
            && !titlePattern.IsMatch(content.MovieSeries?.series_title ?? string.Empty))
        {
          return false;
        }

        if ((!string.IsNullOrEmpty(filters.Letter)
             && !content.Title.StartsWith(filters.Letter, StringComparison.OrdinalIgnoreCase)
             && !(movie.title?.StartsWith(filters.Letter, StringComparison.OrdinalIgnoreCase) ?? false))
            || (filters.Categories.Count > 0 && !content.MovieCategories.Any(category => filters.Categories.Contains((Category)category.category_id)))
            || (filters.Genre != Genre.None && !content.MovieGenres.Any(genre => genre.genre_id == (long)filters.Genre))
            || (filters.Year > 0 && content.Year != filters.Year)
            || (!content.IsTvShow && watchedWithChildren?.Contains(movie.id) == true)
            || !MatchesMpaa(content.Rating, filters))
        {
          return false;
        }

        var season = content.IsTvShow ? showSeasons[movie.id] : null;
        var ownership = content.IsTvShow ? season?.Ownership ?? 0 : movie.own_this_movie;
        var viewCount = content.IsTvShow && season == null ? 0 : viewCounts?[(content.IsTvShow, season?.Id ?? movie.id)].Count() ?? 0;

        return (filters.Ownership == OwnershipType.None || ownership == (long)filters.Ownership) && MatchesViewCount(viewCount, filters);
      });

      var ordered = filters.SortBy switch
      {
        Sort.Title => matches.OrderBy(content => content.TitleWithYear),
        Sort.Rating => matches.OrderBy(content => content.Movie!.rating).ThenBy(content => content.TitleWithYear),
        Sort.Votes => matches.OrderBy(content => content.Movie!.votes).ThenBy(content => content.TitleWithYear),
        Sort.Year => matches.OrderBy(content => content.Year).ThenBy(content => content.TitleWithYear),
        Sort.RunTime => matches.OrderBy(content => content.RuntimeMinutes),
        _ => matches.OrderBy(content => content.Title)
      };

      _showingTopList = false;
      _matches = (filters.Descending ? ordered.Reverse() : ordered).ToArray();
      ShowingPreviousViews = false;
      _currentPage = resetPage ? 1 : Math.Min(_currentPage, TotalPages);

      NotifyPageChanged();
    }

    private void ShowPreviousViewResults(IReadOnlyList<MovieViewer> users)
    {
      var movies = Movies.ToDictionary(movie => movie.Movie!.id);
      var seasons = (_tvShows ?? Array.Empty<TvShowModel>()).SelectMany(show => show.Seasons).ToDictionary(season => season.TvSeason!.Id);
      var names = users.ToDictionary(user => user.Id, user => user.DisplayName);

      var viewers = _views.SelectMany(view => view.ViewerIds).Distinct().ToDictionary(id => id, id => new PreviousViewer(
        names.TryGetValue(id, out var name) && !string.IsNullOrWhiteSpace(name) ? name : "Unknown viewer",
        MovieDialogViewModel.GetViewerImage(id)));

      _previousViews = _views.Select(view =>
      {
        var contentById = view.IsTvSeason ? seasons : movies;
        contentById.TryGetValue(view.ContentId, out var content);

        return new PreviousViewRow(view, content, view.ViewerIds.Select(id => viewers[id]).ToArray());
      }).ToArray();

      _showingTopList = false;
      ShowingPreviousViews = true;
      _currentPage = 1;

      NotifyPageChanged();
    }

    private void NotifyPageChanged()
    {
      OnPropertyChanged(nameof(ShowingTopList));
      OnPropertyChanged(nameof(CurrentPage));
      OnPropertyChanged(nameof(TotalPages));
      OnPropertyChanged(nameof(MatchCount));
      OnPropertyChanged(nameof(VisibleContent));
      OnPropertyChanged(nameof(VisiblePreviousViews));

      PreviousPageCommand.NotifyCanExecuteChanged();
      NextPageCommand.NotifyCanExecuteChanged();
    }

    private static Regex? CreateTitlePattern(string title)
    {
      if (string.IsNullOrWhiteSpace(title))
      {
        return null;
      }

      var parts = Regex.Split(title, @"[\p{P}\p{Z}\s]+").Where(part => part.Length > 0).Select(Regex.Escape);

      return new Regex(string.Join(".+", parts), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    }

    private static bool MatchesMpaa(MPAARating rating, SearchFilters filters)
    {
      if (filters.MpaaRating == MPAARating.None)
      {
        return true;
      }

      return filters.MpaaComparer switch
      {
        MPAARatingComparer.MPAARatingEqual => rating == filters.MpaaRating,
        MPAARatingComparer.MPAARatingGreaterThan => rating > filters.MpaaRating,
        MPAARatingComparer.MPAARatingLessThan => rating < filters.MpaaRating,
        _ => true
      };
    }

    private static bool MatchesViewCount(int count, SearchFilters filters)
    {
      return filters.ViewComparer switch
      {
        Viewed.PreviouslyViewedEqual => count == filters.ViewCount,
        Viewed.PreviouslyViewedGreater => count > filters.ViewCount,
        Viewed.PreviouslyViewedLess => count < filters.ViewCount,
        _ => true
      };
    }

    private static IReadOnlyList<KeyValuePair<T, string>> Options<T>(T defaultValue) where T : struct, Enum
    {
      return Enum.GetValues<T>().Select(value => KeyValuePair.Create(value, value.Equals(defaultValue) ? string.Empty : MovieModel.GetDescription(value))).ToArray();
    }

    public sealed partial class CategoryChoice : ObservableObject
    {
      public CategoryChoice(Category category)
      {
        Category = category;
      }

      public Category Category { get; }

      public string Name => MovieModel.GetDescription(Category);

      [ObservableProperty]
      private bool _isSelected;
    }

    public sealed record PreviousViewer(string Name, Uri Image);

    public sealed record PreviousViewRow(CatalogView View, MovieModel? Content, IReadOnlyList<PreviousViewer> Viewers)
    {
      public Uri? Poster => Content == null ? null : MovieDialogViewModel.GetPoster(Content);
    }

    private sealed class SearchFilters
    {
      public string Title { get; init; } = string.Empty;
      public bool IncludeMovies { get; init; } = true;
      public bool IncludeTvShows { get; init; }
      public HashSet<Category> Categories { get; init; } = new HashSet<Category>();
      public string Letter { get; init; } = string.Empty;
      public Genre Genre { get; init; }
      public int Year { get; init; }
      public OwnershipType Ownership { get; init; }
      public MPAARatingComparer MpaaComparer { get; init; }
      public MPAARating MpaaRating { get; init; }
      public Viewed ViewComparer { get; init; }
      public int ViewCount { get; init; }
      public bool NotViewedWithChildren { get; init; }
      public Sort SortBy { get; init; }
      public bool Descending { get; init; }

      public bool NeedsViews => ViewComparer != Viewed.All || NotViewedWithChildren;
    }
  }
}
