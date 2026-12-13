using System.IO;
using System.Text;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;
using MediaCenter.Utilities.Parsing;

namespace MediaCenter.Utilities.Import
{
  /// <summary>
  /// Import progress, read by the status timer while the import runs on a background thread.
  /// </summary>
  public sealed class ImportProgress
  {
    private volatile int _current;
    private volatile int _total;
    private volatile string _topLevel = string.Empty;

    public int Current
    {
      get => _current;
      set => _current = value;
    }

    public int Total
    {
      get => _total;
      set => _total = value;
    }

    public string TopLevel
    {
      get => _topLevel;
      set => _topLevel = value;
    }
  }

  /// <summary>
  /// "Add New Movies" from MovieViewerCore's MovieUtilities: TV shows first, then movies, saving only folders not already in
  /// the database. Output text, ordering, and per-folder error handling follow MovieViewerCore; movie files are saved grouped
  /// by movie, one transaction per movie, as in its latest version. Changed: no hardcoded skip folder (decision 10).
  /// </summary>
  public sealed class ImportService
  {
    private const string SAVING_PREFIX = "Saving:  ---  ";
    private const string NEW_SHOW_CATEGORY_ERROR = "Adding new TV shows to the Catalog category";

    private readonly IUtilitiesService _service;
    private readonly UtilitiesSettings _settings;
    private readonly Action<string> _output;
    private readonly ImportProgress _progress;

    public ImportService(IUtilitiesService service, UtilitiesSettings settings, Action<string> output, ImportProgress progress)
    {
      _service = service;
      _settings = settings;
      _output = output;
      _progress = progress;
    }

    public async Task RunAsync()
    {
      await ImportTvShowsAsync();
      await ImportMoviesAsync();
    }

    private async Task ImportTvShowsAsync()
    {
      var showsToSave = new Dictionary<string, ContentEdit>();
      var seasonsToSave = new Dictionary<string, PendingSeason>();
      var filesToSave = new Dictionary<string, PendingEpisode>();

      var knownShows = new Dictionary<string, long>();
      var knownSeasons = new Dictionary<string, (long Id, long TvShowId)>();
      var knownEpisodeFolders = new HashSet<string>();

      var showFoldersToSave = new OrderedSet();
      var seasonFoldersToSave = new OrderedSet();
      var episodeFoldersToSave = new OrderedSet();

      foreach (var show in await _service.GetTvShows())
      {
        knownShows.Add(show.UniqueTitle, show.Id);

        foreach (var season in show.Seasons)
        {
          knownSeasons.Add(show.UniqueTitle + season.Label, (season.Id, show.Id));

          foreach (var folder in season.EpisodeFolders)
          {
            knownEpisodeFolders.Add(folder);
          }
        }
      }

      var newShowNames = new HashSet<string>(knownShows.Keys);
      var newSeasonKeys = new HashSet<string>(knownSeasons.Keys);

      foreach (var folder in _settings.TvShowFolders)
      {
        var showDirectories = new DirectoryInfo(folder).GetDirectories();
        _progress.Current = 0;
        _progress.Total = showDirectories.Length;

        foreach (var showDirectory in showDirectories)
        {
          _progress.Current += 1;
          _progress.TopLevel = showDirectory.FullName;

          if (newShowNames.Add(showDirectory.Name))
          {
            var show = new ContentEdit
            {
              ContentType = ContentType.TVShows,
              UniqueTitle = showDirectory.Name,
              ImdbLink = NfoImdbLinkReader.TryGetImdbLink(showDirectory.GetFiles())
            };

            showFoldersToSave.Add(showDirectory.FullName);
            showsToSave.Add(showDirectory.Name, show);
          }

          foreach (var seasonDirectory in showDirectory.GetDirectories())
          {
            var seasonKey = showDirectory.Name + seasonDirectory.Name;

            if (newSeasonKeys.Add(seasonKey))
            {
              seasonFoldersToSave.Add(seasonDirectory.FullName);
              seasonsToSave.Add(seasonKey, new PendingSeason(showDirectory.Name, seasonDirectory.Name));
            }

            // Outside the try, as in MovieViewerCore: an unreadable season folder stops the import.
            var definitionDirectories = seasonDirectory.GetDirectories();

            try
            {
              foreach (var definitionDirectory in definitionDirectories)
              {
                foreach (var episodeDirectory in definitionDirectory.GetDirectories())
                {
                  try
                  {
                    if (!knownEpisodeFolders.Add(episodeDirectory.Name))
                    {
                      continue;
                    }

                    var info = FolderNameParser.Parse(episodeDirectory.Name, false, _settings.RipTypes);
                    var file = await VideoFileReader.ReadAsync(episodeDirectory, episodeDirectory.GetFiles(), info.VideoType, info.VideoCodec, _settings.VideoExtensions, _output);

                    episodeFoldersToSave.Add(episodeDirectory.FullName);
                    filesToSave.Add(episodeDirectory.Name, new PendingEpisode(seasonKey, file));
                  }
                  catch (Exception error)
                  {
                    WriteError(episodeDirectory.FullName, error);
                  }
                }
              }
            }
            catch (Exception error)
            {
              WriteError(seasonDirectory.FullName, error);
            }
          }
        }
      }

      WriteSaving(showFoldersToSave);
      WriteSaving(seasonFoldersToSave);
      WriteSaving(episodeFoldersToSave);

      var newShowIds = new List<long>();

      foreach (var show in showsToSave.Values)
      {
        try
        {
          await _service.SaveContent(show);
          knownShows.Add(show.UniqueTitle, show.Id);
          newShowIds.Add(show.Id);
        }
        catch (Exception error)
        {
          WriteError(show.UniqueTitle, error);
        }
      }

      // New TV shows go into the Catalog category (decision 30).
      if (newShowIds.Count > 0)
      {
        try
        {
          await _service.AddTvShowsToCategory(Category.Catalog, newShowIds);
        }
        catch (Exception error)
        {
          WriteError(NEW_SHOW_CATEGORY_ERROR, error);
        }
      }

      foreach (var (seasonKey, season) in seasonsToSave)
      {
        try
        {
          if (!knownShows.TryGetValue(season.ShowName, out var showId) || showId <= 0)
          {
            throw new Exception("TV Show not found in dbTVShows list or Id was invalid.");
          }

          var seasonId = await _service.InsertTvSeason(showId, season.Label);
          knownSeasons.Add(seasonKey, (seasonId, showId));
        }
        catch (Exception error)
        {
          WriteError(seasonKey, error);
        }
      }

      foreach (var episode in filesToSave.Values)
      {
        try
        {
          if (!knownSeasons.TryGetValue(episode.SeasonKey, out var season) || season.Id <= 0)
          {
            throw new Exception("TV Show Season not found in dbTVShowSeasons list or Id was invalid.");
          }

          await _service.InsertTvShowFile(season.TvShowId, season.Id, episode.File);
        }
        catch (Exception error)
        {
          WriteError(episode.File.Folder, error);
        }
      }
    }

    private async Task ImportMoviesAsync()
    {
      var moviesByTitle = new Dictionary<string, ContentEdit>(StringComparer.Ordinal);
      var knownFolders = new HashSet<string>(StringComparer.Ordinal);
      var newFilesByMovie = new Dictionary<ContentEdit, List<VideoFileInfo>>();

      foreach (var movie in await _service.GetMovies())
      {
        if (!string.IsNullOrEmpty(movie.UniqueTitle))
        {
          moviesByTitle.TryAdd(movie.UniqueTitle, new ContentEdit { Id = movie.Id, ContentType = ContentType.Movies, UniqueTitle = movie.UniqueTitle });
        }

        foreach (var folder in movie.Folders)
        {
          knownFolders.Add(folder);
        }
      }

      foreach (var folder in _settings.MovieFolders)
      {
        var directories = new DirectoryInfo(folder).GetDirectories();
        _progress.Current = 0;
        _progress.Total = directories.Length;
        _progress.TopLevel = folder;

        foreach (var directory in directories)
        {
          _progress.Current += 1;

          if (knownFolders.Contains(directory.Name))
          {
            continue;
          }

          try
          {
            var info = FolderNameParser.Parse(directory.Name, true, _settings.RipTypes);
            var files = directory.GetFiles();

            if (!moviesByTitle.TryGetValue(info.UniqueTitle, out var movie))
            {
              movie = new ContentEdit
              {
                ContentType = ContentType.Movies,
                UniqueTitle = info.UniqueTitle,
                Year = info.Year,
                ImdbLink = NfoImdbLinkReader.TryGetImdbLink(files)
              };
            }

            var movieFile = await VideoFileReader.ReadAsync(directory, files, info.VideoType, info.VideoCodec, _settings.VideoExtensions, _output);

            if (!newFilesByMovie.TryGetValue(movie, out var newFiles))
            {
              newFiles = [];
              newFilesByMovie.Add(movie, newFiles);
            }

            newFiles.Add(movieFile);
            moviesByTitle.TryAdd(info.UniqueTitle, movie);
            knownFolders.Add(directory.Name);
          }
          catch (Exception error)
          {
            _output($"{directory.FullName}{Environment.NewLine}{error}{Environment.NewLine}{Environment.NewLine}");
          }
        }
      }

      if (newFilesByMovie.Count > 0)
      {
        var messages = new StringBuilder();

        foreach (var file in newFilesByMovie.Values.SelectMany(files => files))
        {
          messages.AppendLine(SAVING_PREFIX + file.FilePath);
        }

        _output(messages.ToString());
      }

      foreach (var (movie, files) in newFilesByMovie)
      {
        try
        {
          await _service.SaveImportedMovieFiles(movie, files);
        }
        catch (Exception error)
        {
          _output($"{movie.UniqueTitle}{Environment.NewLine}{error}{Environment.NewLine}{Environment.NewLine}");
        }
      }
    }

    private void WriteSaving(IEnumerable<string> folders)
    {
      foreach (var folder in folders)
      {
        _output(SAVING_PREFIX + folder + Environment.NewLine);
      }
    }

    private void WriteError(string name, Exception error)
    {
      _output($"{name}{Environment.NewLine}{error}{Environment.NewLine}{Environment.NewLine}{Environment.NewLine}");
    }

    private sealed record PendingSeason(string ShowName, string Label);

    private sealed record PendingEpisode(string SeasonKey, VideoFileInfo File);

    private sealed class OrderedSet : List<string>
    {
      private readonly HashSet<string> _seen = [];

      public new void Add(string item)
      {
        if (_seen.Add(item))
        {
          base.Add(item);
        }
      }
    }
  }
}
