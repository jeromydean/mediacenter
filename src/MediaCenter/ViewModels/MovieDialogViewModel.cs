using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models;
using MediaCenter.DataAccess.Services;
using MediaCenter.Views;
using Microsoft.Extensions.DependencyInjection;
using MediaCenter.UI;

namespace MediaCenter.ViewModels
{
  public partial class MovieDialogViewModel : ObservableObject
  {

    private readonly IDialogCoordinator _dialogCoordinator;
    private readonly IServiceProvider _serviceProvider;
    private readonly IMovieService _movieService;

    // The original library names put edition markers before these release tags.
    private static readonly HashSet<string> VersionBreaks = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
      "720p", "1080p", "2160p", "BDRip", "DVDRip", "HDTV", "INTERNAL", "LDRip"
    };

    private readonly SeriesCover[] _series;
    private readonly HashSet<long> _viewers;
    private readonly Action? _restoreKeyboardFocus;
    private readonly int _coverLimit;
    private int _firstCover;
    private int _historyRequest;
    private bool _seriesCoversReady;

    [ObservableProperty]
    private MovieModel _movie;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VideoCodecDescription), nameof(AudioFormatDescription), nameof(VideoTypeDescription), nameof(AudioChannelDescription), nameof(FrameRateDescription))]
    [NotifyCanExecuteChangedFor(nameof(PlayCommand))]
    private MovieFile? _selectedFile;

    [ObservableProperty]
    private int _viewCount;

    [ObservableProperty]
    private string _lastViewed = "N/A";

    [ObservableProperty]
    private Uri[] _lastViewerImages = Array.Empty<Uri>();

    [ObservableProperty]
    private string? _historyError;

    public bool HasSeries => _series.Length > 0;

    public Uri Poster => GetPoster(Movie);

    public string DetailsTitle => GetDetailsTitle(Movie);

    public string FilePickerName => Movie.IsTvShow ? "Episode file" : "Video file";

    public bool ShowMpaaRating => !Movie.IsTvShow;

    public string Categories => Movie.MovieCategories.Count == 0 ? "N/A" : string.Join(Environment.NewLine, Movie.MovieCategories.Select(category => MovieModel.GetDescription((Category)category.category_id)));

    public OwnershipType Ownership => (OwnershipType)(Movie.TvSeason?.Ownership ?? Movie.Movie?.own_this_movie ?? 0);

    public string? VideoCodecDescription => SelectedFile == null ? null : MovieModel.GetDescription((VideoCodec)SelectedFile.video_codec_id);

    public string? AudioFormatDescription => SelectedFile == null ? null : MovieModel.GetDescription((AudioFormat)SelectedFile.audio_format_id);

    public string? VideoTypeDescription => SelectedFile == null ? null : MovieModel.GetDescription((VideoType)SelectedFile.video_type_id);

    public string? AudioChannelDescription => SelectedFile == null ? null : MovieModel.GetDescription((AudioChannel)SelectedFile.audio_channel_id);

    public string? FrameRateDescription => SelectedFile == null ? null : MovieModel.GetDescription((FPS)SelectedFile.fps_id);

    public int SeriesCoverColumns => _coverLimit;

    public IEnumerable<SeriesCover> VisibleSeriesCovers => _seriesCoversReady ? _series.Skip(_firstCover).Take(_coverLimit) : Array.Empty<SeriesCover>();

    public IAsyncRelayCommand CloseCommand { get; }
    public IAsyncRelayCommand PlayCommand { get; }
    public IRelayCommand OpenImdbCommand { get; }
    public IRelayCommand PreviousCoverCommand { get; }
    public IRelayCommand NextCoverCommand { get; }
    public IAsyncRelayCommand<MovieModel> SelectMovieCommand { get; }

    public MovieDialogViewModel(IDialogCoordinator dialogCoordinator, IServiceProvider serviceProvider, IMovieService movieService, MovieModel movie, MovieModel[] series, HashSet<long> viewers, Func<Task> close, Action? restoreKeyboardFocus = null)
    {
      _dialogCoordinator = dialogCoordinator;
      _serviceProvider = serviceProvider;
      _movieService = movieService;
      _movie = movie;
      _series = series.Select(item => new SeriesCover(item, GetDetailsTitle(item), GetPoster(item), ReferenceEquals(item, movie))).ToArray();
      _viewers = viewers;
      _restoreKeyboardFocus = restoreKeyboardFocus;
      _coverLimit = Math.Max(1, Settings.SeriesCoverDisplayLimit);
      _firstCover = Math.Max(0, Array.IndexOf(series, movie) + 1 - _coverLimit);
      _selectedFile = GetDefaultFile(movie);

      CloseCommand = new AsyncRelayCommand(close);
      PlayCommand = new AsyncRelayCommand(Play, () => SelectedFile != null);
      OpenImdbCommand = new RelayCommand(OpenImdb, () => GetImdbUri() != null);
      PreviousCoverCommand = new RelayCommand(() => ShiftCovers(-1), () => _firstCover > 0);
      NextCoverCommand = new RelayCommand(() => ShiftCovers(1), () => _firstCover < _series.Length - _coverLimit);
      SelectMovieCommand = new AsyncRelayCommand<MovieModel>(SelectMovie, AsyncRelayCommandOptions.AllowConcurrentExecutions);
    }

    internal void ShowSeriesCovers()
    {
      if (!_seriesCoversReady && HasSeries)
      {
        _seriesCoversReady = true;
        OnPropertyChanged(nameof(VisibleSeriesCovers));
      }
    }

    public async Task LoadHistory()
    {
      var request = ++_historyRequest;
      ViewCount = 0;
      LastViewed = "N/A";
      LastViewerImages = Array.Empty<Uri>();
      HistoryError = null;

      if (Movie.Movie is not { } movie)
      {
        return;
      }

      try
      {
        if (Movie.IsTvShow && Movie.TvSeason == null)
        {
          return;
        }

        var history = Movie.TvSeason is { } season
          ? await _movieService.GetTvSeasonViewingHistory(season.Id)
          : await _movieService.GetMovieViewingHistory(movie.id);

        if (request != _historyRequest)
        {
          return;
        }

        ViewCount = history.Count;
        LastViewed = history.LastViewed?.ToShortDateString() ?? "N/A";
        LastViewerImages = history.LastViewerIds.Select(GetViewerImage).ToArray();
      }
      catch (Exception error)
      {
        if (request == _historyRequest)
        {
          HistoryError = $"Could not load viewing history. {error.Message}";
        }
      }
    }

    private async Task SelectMovie(MovieModel? movie)
    {
      if (movie == null || ReferenceEquals(movie, Movie))
      {
        return;
      }

      Movie = movie;
      SelectedFile = GetDefaultFile(movie);
      OnPropertyChanged(nameof(Poster));
      OnPropertyChanged(nameof(DetailsTitle));
      OnPropertyChanged(nameof(Categories));
      OnPropertyChanged(nameof(Ownership));

      foreach (var cover in _series)
      {
        cover.Opacity = ReferenceEquals(cover.Movie, movie) ? 1 : 0.5;
      }

      OpenImdbCommand.NotifyCanExecuteChanged();
      await LoadHistory();
    }

    private void ShiftCovers(int offset)
    {
      _firstCover += offset;
      OnPropertyChanged(nameof(VisibleSeriesCovers));
      PreviousCoverCommand.NotifyCanExecuteChanged();
      NextCoverCommand.NotifyCanExecuteChanged();
    }

    private Uri? GetImdbUri()
    {
      return Uri.TryCreate(Movie.Movie?.imdb_link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        ? uri
        : null;
    }

    private void OpenImdb()
    {
      if (GetImdbUri() is not { } uri)
      {
        return;
      }

      try
      {
        using var process = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
      }
      catch (Exception error)
      {
        PopupMessageView.ShowMessage("Could not open IMDb", error.Message);
      }
    }

    private static MovieFile? GetDefaultFile(MovieModel movie)
    {
      return movie.MovieFiles.OrderByDescending(file => file.video_type_id).FirstOrDefault();
    }

    internal static Uri GetPoster(MovieModel movie)
    {
      return movie.TvSeason?.ImageUri ?? movie.ImageUri ?? GetAsset("default.jpg");
    }

    internal static string GetDetailsTitle(MovieModel movie)
    {
      return string.IsNullOrWhiteSpace(movie.TvSeason?.Label) ? movie.TitleWithYear : $"{movie.TitleWithYear}{Environment.NewLine}{movie.TvSeason.Label}";
    }

    internal static Uri GetViewerImage(long userId)
    {
      var jpg = Path.Combine(Settings.UserImageFolderLocation, $"{userId}.jpg");
      var png = Path.ChangeExtension(jpg, ".png");

      if (File.Exists(jpg))
      {
        return new Uri(Path.GetFullPath(jpg));
      }

      return File.Exists(png) ? new Uri(Path.GetFullPath(png)) : GetAsset("default_user.jpg");
    }

    private static Uri GetAsset(string name)
    {
      return new Uri($"pack://application:,,,/Assets/MovieDetails/{name}");
    }

    private async Task Play()
    {
      var content = Movie;

      if (SelectedFile is not { } selectedFile || content.Movie is not { } movie)
      {
        return;
      }

      Task? playbackClosed = null;

      try
      {
        var owner = System.Windows.Application.Current.MainWindow;
        var users = await _movieService.GetMovieViewers();
        var choices = users.Select(user => new MoviePlaybackSelectionView.ViewerChoice(user.Id, user.DisplayName, GetViewerImage(user.Id))).ToArray();
        var viewerDialog = new MoviePlaybackSelectionView(choices, _viewers, owner);

        if (viewerDialog.ShowDialog() != true)
        {
          return;
        }

        var viewerIds = viewerDialog.ViewerIds;
        _viewers.Clear();
        _viewers.UnionWith(viewerIds);
        var files = content.MovieFiles;
        var season = content.TvSeason;
        var newSeasonViewing = false;
        string[] paths;

        if (season != null)
        {
          var history = await _movieService.GetTvSeasonViewingHistory(season.Id);
          var episodeDialog = new TvPlaybackSelectionView(files, history.LastViewed, owner);

          if (episodeDialog.ShowDialog() != true || episodeDialog.SelectedEpisode is not { } episode)
          {
            return;
          }

          paths = GetEpisodePaths(episode, files);
          newSeasonViewing = episodeDialog.NewViewing;
        }
        else
        {
          var versions = files.Select(file => GetVersionName(movie.unique_movie_title, file.folder)).Distinct(StringComparer.OrdinalIgnoreCase);

          if (versions.Skip(1).Any())
          {
            var versionDialog = new MoviePlaybackSelectionView(files, owner);

            if (versionDialog.ShowDialog() != true || versionDialog.SelectedFile is not { } version)
            {
              return;
            }

            selectedFile = version;
          }

          paths = new[] { selectedFile.filepath };
        }

        ProcessStartInfo? externalPlayer = null;
        Uri[]? queue = null;

        if (Settings.UseMPC && File.Exists(Settings.MPCLocation))
        {
          externalPlayer = new ProcessStartInfo(Settings.MPCLocation) { UseShellExecute = false };
          externalPlayer.ArgumentList.Add(paths[0]);

          foreach (var path in paths.Skip(1))
          {
            externalPlayer.ArgumentList.Add("/add");
            externalPlayer.ArgumentList.Add(path);
          }
        }
        else
        {
          queue = await Task.Run(() => paths.SelectMany(GetPlaybackQueue).ToArray());
        }

        if (season == null)
        {
          await _movieService.SaveMovieView(movie.id, viewerIds);
        }

        if (externalPlayer != null)
        {
          using var process = Process.Start(externalPlayer);
        }
        else
        {
          var player = _serviceProvider.GetRequiredService<MediaPlayerDialog>();
          player.DataContext = new MediaPlayerDialogViewModel
          {
            MediaQueue = queue!,
            CloseAction = () => _dialogCoordinator.HideMetroDialogAsync(this, player, player.DialogSettings)
          };

          await _dialogCoordinator.ShowMetroDialogAsync(this, player);
          playbackClosed = player.WaitUntilUnloadedAsync();
        }

        if (season != null && newSeasonViewing)
        {
          await _movieService.SaveTvSeasonView(movie.id, season.Id, viewerIds);
        }

        if ((season == null || newSeasonViewing) && ReferenceEquals(content, Movie))
        {
          await LoadHistory();
        }
      }
      catch (Exception error)
      {
        PopupMessageView.ShowMessage(content.IsTvShow ? "Could not play season" : "Could not play movie", error.Message);
      }
      finally
      {
        if (playbackClosed != null)
        {
          await playbackClosed;
        }

        _restoreKeyboardFocus?.Invoke();
      }
    }

    private static string[] GetEpisodePaths(MovieFile selectedEpisode, IReadOnlyList<MovieFile> episodes)
    {
      var selectedPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(selectedEpisode.filepath));
      var parent = Path.GetDirectoryName(selectedPath);
      var laterEpisodes = episodes
        .Where(episode => !string.IsNullOrWhiteSpace(episode.filepath)
          && StringComparer.OrdinalIgnoreCase.Compare(episode.folder, selectedEpisode.folder) > 0)
        .OrderBy(episode => episode.folder, StringComparer.OrdinalIgnoreCase)
        .Select(episode => Path.TrimEndingDirectorySeparator(Path.GetFullPath(episode.filepath)))
        .Where(path => StringComparer.OrdinalIgnoreCase.Equals(Path.GetDirectoryName(path), parent));

      return laterEpisodes.Prepend(selectedPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static Uri[] GetPlaybackQueue(string path)
    {
      if (File.Exists(path))
      {
        return new[] { new Uri(Path.GetFullPath(path)) };
      }

      var queue = Directory.EnumerateFiles(path)
        .Where(file => Settings.VideoExtensions.Contains(Path.GetExtension(file)))
        .OrderBy(file => Path.GetFileName(file), StringComparer.OrdinalIgnoreCase)
        .Select(file => new Uri(Path.GetFullPath(file)))
        .ToArray();

      if (queue.Length == 0)
      {
        throw new IOException($"No supported video files were found in {path}.");
      }

      return queue;
    }

    private static string GetVersionName(string movieTitle, string folder)
    {
      var prefix = movieTitle + ".";

      if (string.IsNullOrEmpty(folder) || !folder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
      {
        return folder ?? string.Empty;
      }

      var version = folder[prefix.Length..].Split('.').TakeWhile(piece => !VersionBreaks.Contains(piece));

      return string.Join(".", version);
    }

    public sealed class SeriesCover : ObservableObject
    {
      private double _opacity;

      public MovieModel Movie { get; }
      public string Title { get; }
      public Uri Poster { get; }

      public double Opacity
      {
        get => _opacity;
        set => SetProperty(ref _opacity, value);
      }

      public SeriesCover(MovieModel movie, string title, Uri poster, bool selected)
      {
        Movie = movie;
        Title = title;
        Poster = poster;
        _opacity = selected ? 1 : 0.5;
      }
    }
  }
}
