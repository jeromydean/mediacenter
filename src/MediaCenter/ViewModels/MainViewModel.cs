using System.Diagnostics;
using System.Windows.Threading;
using MediaCenter.Common;
using System.IO;
using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MediaCenter.Common.Models;
using MediaCenter.DataAccess.Services;
using MediaCenter.Services;
using MediaCenter.Views;
using Microsoft.Extensions.DependencyInjection;

namespace MediaCenter.ViewModels
{
  public partial class MainViewModel : BaseViewModel
  {
    private readonly IDialogCoordinator _dialogCoordinator;
    private readonly IViewService _viewService;
    private readonly IMovieService _movieService;
    private readonly IServiceProvider _serviceProvider;
    private readonly IUnitOfWorkProvider _unitOfWorkProvider;
    private readonly HashSet<long> _viewers = new HashSet<long>();
    private IReadOnlyList<TvShowModel>? _tvShows;
    private MovieDialogView? _preparedMovieDialog;
    [ObservableProperty]
    private bool _showTitleBar = true;

    public ObservableCollection<MovieModel> Movies { get; set; }
    public ICommand ViewLoadedCommand { get; private set; }
    public ICommand ViewMovieDialogCommand { get; private set; }
    internal MovieDialogViewModel? ActiveMovieDialog { get; private set; }

    public MainViewModel(IDialogCoordinator dialogCoordinator, IViewService viewService, IMovieService movieService, IServiceProvider serviceProvider, IUnitOfWorkProvider unitOfWorkProvider)
    {
      _serviceProvider = serviceProvider;
      _dialogCoordinator = dialogCoordinator;
      _viewService = viewService;
      _movieService = movieService;
      _unitOfWorkProvider = unitOfWorkProvider;

      Movies = new ObservableCollection<MovieModel>();

      ViewLoadedCommand = new AsyncRelayCommand(Initialize);
      ViewMovieDialogCommand = new AsyncRelayCommand<MovieModel>(ViewMovieDialog!);
      PreviousPageCommand = new AsyncRelayCommand(() => GoToPageAsync(_currentPage - 1), () => _currentPage > 1);
      NextPageCommand = new AsyncRelayCommand(() => GoToPageAsync(_currentPage + 1), () => _currentPage < TotalPages);
    }

    public async Task<IReadOnlyList<long>> GetTopMovieIds()
    {
      var entries = await _movieService.GetTopMovies(Settings.DefaultUser);

      return entries.Select(movie => movie.MovieId).ToArray();
    }

    public async Task SetTopMovieMembership(long movieId, bool isOnTopList)
    {
      await _movieService.SetTopMovieMembership(movieId, Settings.DefaultUser, isOnTopList);

      if (_showingTopList && !isOnTopList)
      {
        var entries = await _movieService.GetTopMovies(Settings.DefaultUser);

        if (_showingTopList)
        {
          ShowTopListResults(entries, resetPage: false);
        }
      }
    }

    public async Task MoveMovieToCategory(MovieModel model, long categoryId, MovieFile? movieFile, string? destinationFolder)
    {
      var movieId = model.Movie!.id;
      string? sourcePath = null;
      string? destinationPath = null;

      if (movieFile != null && destinationFolder != null)
      {
        sourcePath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(movieFile.filepath));
        var folderName = Path.GetFileName(sourcePath);

        if (string.IsNullOrEmpty(folderName))
        {
          throw new IOException("Select a movie folder instead of a drive root.");
        }

        var requestedPath = Path.GetFullPath(Path.Combine(destinationFolder, folderName));

        if (!string.Equals(sourcePath, requestedPath, StringComparison.OrdinalIgnoreCase))
        {
          await Task.Run(() => Directory.Move(sourcePath, requestedPath));
          destinationPath = requestedPath;
        }
      }

      try
      {
        await _movieService.SaveMovieCategory(movieId, categoryId, movieFile, destinationPath);
      }
      catch (Exception saveError) when (sourcePath != null && destinationPath != null)
      {
        try
        {
          await Task.Run(() => Directory.Move(destinationPath, sourcePath));
        }
        catch (Exception moveError)
        {
          throw new IOException($"The database save failed and the folder could not be moved back to {sourcePath}. Check {destinationPath}.", new AggregateException(saveError, moveError));
        }

        throw;
      }

      model.MovieCategories = new List<MovieCategory> { new MovieCategory { movie_id = movieId, category_id = categoryId } };

      if (!ShowingPreviousViews && !_showingTopList)
      {
        ShowCatalogResults(_appliedFilters, resetPage: false);
      }

      if (movieFile != null && destinationPath != null)
      {
        movieFile.filepath = destinationPath;
      }
    }

    internal void PrepareFirstMovieDialog()
    {
      if (_preparedMovieDialog != null || ActiveMovieDialog != null)
      {
        return;
      }

      _preparedMovieDialog = _serviceProvider.GetRequiredService<MovieDialogView>();
      _preparedMovieDialog.ApplyTemplate();
    }

    private async Task ViewMovieDialog(MovieModel movieModel)
    {
      var openTimer = Stopwatch.StartNew();
      var series = movieModel.MovieSeries == null ? Array.Empty<MovieModel>() : Movies
        .Where(movie => movie.MovieSeries?.id == movieModel.MovieSeries.id)
        .OrderBy(movie => movie.MovieSeriesPosition?.position)
        .ToArray();

      if (movieModel.IsTvShow)
      {
        series = _tvShows?.FirstOrDefault(show => ReferenceEquals(show.Cover, movieModel))?.Seasons.ToArray() ?? Array.Empty<MovieModel>();
        movieModel = series.FirstOrDefault() ?? movieModel;
      }

      var seriesReadyMs = openTimer.ElapsedMilliseconds;
      var dialog = _preparedMovieDialog ?? _serviceProvider.GetRequiredService<MovieDialogView>();
      _preparedMovieDialog = null;
      var viewReadyMs = openTimer.ElapsedMilliseconds;

      var details = new MovieDialogViewModel(_dialogCoordinator, _serviceProvider, _movieService, movieModel, series, _viewers, () =>
        _dialogCoordinator.HideMetroDialogAsync(this, dialog, dialog.DialogSettings), dialog.RestoreKeyboardFocus);

      dialog.DataContext = details;
      ActiveMovieDialog = details;

      try
      {
        var boundMs = openTimer.ElapsedMilliseconds;
        await _dialogCoordinator.ShowMetroDialogAsync(this, dialog);

        var unloaded = dialog.WaitUntilUnloadedAsync();
        var shownMs = openTimer.ElapsedMilliseconds;

        await Dispatcher.Yield(DispatcherPriority.Loaded);
        SearchDiagnostics.Write($"Movie Details open: series {seriesReadyMs} ms, view construction {viewReadyMs - seriesReadyMs} ms, binding setup {boundMs - viewReadyMs} ms, show {shownMs - boundMs} ms, WPF render queue {openTimer.ElapsedMilliseconds - shownMs} ms, total {openTimer.ElapsedMilliseconds} ms.");
        await unloaded;
      }
      finally
      {
        ActiveMovieDialog = null;
      }
    }
  }
}