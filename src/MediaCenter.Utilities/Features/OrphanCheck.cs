using System.IO;
using System.Text;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Features
{
  /// <summary>
  /// What Remove Orphans needs from the window: appending to the output box and asking Yes/No.
  /// </summary>
  public interface IOrphanCheckHost
  {
    void AppendOutput(string text);

    Task<bool> ConfirmAsync(string heading, string message);
  }

  /// <summary>
  /// "Remove Orphans" from MovieViewerCore's MovieUtilities: same sections, wording, order, and prompts.
  /// Change from MovieViewerCore (decision 13): a TV show is kept when it still has episodes or seasons, counted by show.
  /// </summary>
  public sealed class OrphanCheck
  {
    private const string DELETE_HEADING = "Delete?";
    private const string IMAGE_PATTERN = "*.jpg";

    private readonly IUtilitiesService _service;
    private readonly UtilitiesSettings _settings;
    private readonly IOrphanCheckHost _host;
    private readonly StringBuilder _pending = new();

    public OrphanCheck(IUtilitiesService service, UtilitiesSettings settings, IOrphanCheckHost host)
    {
      _service = service;
      _settings = settings;
      _host = host;
    }

    public async Task RunAsync()
    {
      // Build movie orphan lists: database folders and paths not found under the movie folders.
      var movieFoldersByName = new Dictionary<string, long>();
      var movieFoldersByPath = new Dictionary<string, long>();

      foreach (var directory in await _service.GetMovieDirectories())
      {
        movieFoldersByName.Add(directory.Folder, directory.Id);
        movieFoldersByPath.Add(directory.FilePath, directory.Id);
      }

      foreach (var folder in _settings.MovieFolders)
      {
        foreach (var movieDirectory in new DirectoryInfo(folder).GetDirectories())
        {
          movieFoldersByName.Remove(movieDirectory.Name);
          movieFoldersByPath.Remove(movieDirectory.FullName);
        }
      }

      // Build TV orphan lists: show, season, episode folder, and episode path entries not found under the TV folders.
      var tv = await _service.GetTvDirectories();

      foreach (var folder in _settings.TvShowFolders)
      {
        foreach (var showDirectory in new DirectoryInfo(folder).GetDirectories())
        {
          tv.TvShows.Remove(showDirectory.Name);

          foreach (var seasonDirectory in showDirectory.GetDirectories())
          {
            tv.TvShowSeasons.Remove(showDirectory.Name + seasonDirectory.Name);

            foreach (var definitionDirectory in seasonDirectory.GetDirectories())
            {
              foreach (var episodeDirectory in definitionDirectory.GetDirectories())
              {
                tv.TvShowFileFolders.Remove(episodeDirectory.Name);
                tv.TvShowFileFilePaths.Remove(episodeDirectory.FullName);
              }
            }
          }
        }
      }

      await OfferDelete("1a. DB tv episode folder path orphans", tv.TvShowFileFilePaths, "Delete these orphaned DB tv folder paths?", _service.DeleteTvShowFile);
      await OfferDelete("1b. DB tv episode folder orphans", tv.TvShowFileFolders, "Delete these orphaned DB tv folders?", _service.DeleteTvShowFile);

      // Keep season orphans that still have episodes associated with them.
      foreach (var (key, seasonId) in tv.TvShowSeasons.ToArray())
      {
        if (await _service.GetTvShowFileCountBySeason(seasonId) > 0)
        {
          tv.TvShowSeasons.Remove(key);
        }
      }

      await OfferDelete("1c. DB tv season orphans", tv.TvShowSeasons, "Delete these orphaned DB tv seasons?", _service.DeleteTvShowSeason);

      // Keep TV show orphans that still have episodes or seasons associated with them.
      foreach (var (key, showId) in tv.TvShows.ToArray())
      {
        if (await _service.GetTvShowFileCountByShow(showId) > 0 || await _service.GetTvShowSeasonCount(showId) > 0)
        {
          tv.TvShows.Remove(key);
        }
      }

      await OfferDelete("1d. DB tv show orphans", tv.TvShows, "Delete these orphaned DB tv shows?", _service.DeleteTvShow);

      await OfferDelete("1e. DB movie folder orphans", movieFoldersByName, "Delete these orphaned DB movie folders?", _service.DeleteMovieFile);
      await OfferDelete("1f. DB movie folder path orphans", movieFoldersByPath, "Delete these orphaned DB movie folder paths?", _service.DeleteMovieFile);

      // Movie title orphans, and TV shows and seasons left orphaned by the deletions above.
      await OfferDelete("2a. DB TV Show Season orphans", await _service.GetTvSeasonsMissingEpisodes(), "Delete these orphaned DB TV Show Seasons?", _service.DeleteTvShowSeason);
      await OfferDelete("2b. DB TV Show orphans", await _service.GetTvShowsMissingSeasons(), "Delete these orphaned DB TV Shows?", _service.DeleteTvShow);
      await OfferDelete("2c. DB movie title orphans", await _service.GetMovieUniqueTitlesMissingFolders(), "Delete these orphaned DB movie titles?", _service.DeleteMovie);

      // Image files with no movie or show, and movies or shows with no image file.
      var movieImages = await _service.GetMovieImageFileNames();
      var tvShowImages = await _service.GetTvShowImageFileNames();
      var imageOrphans = new List<string>();

      foreach (var imageFile in new DirectoryInfo(_settings.ContentImageFolderLocation).GetFiles(IMAGE_PATTERN))
      {
        if (!movieImages.Remove(imageFile.Name) && !tvShowImages.Remove(imageFile.Name))
        {
          imageOrphans.Add(imageFile.Name);
        }
      }

      AddSection("3. Image File orphans", imageOrphans);
      AddSection("4a. TV Shows missing image file", tvShowImages);
      AddSection("4b. Movies missing image file", movieImages);

      // Movies and TV shows missing a category.
      AddSection("5a. TV Shows missing category", await _service.GetTvShowsNotCategorized());
      AddSection("5b. Movies missing category", await _service.GetMoviesNotCategorized());

      _pending.AppendLine(Environment.NewLine + "Orphan check complete.");
      FlushOutput();
    }

    private async Task OfferDelete(string heading, IReadOnlyDictionary<string, long> orphans, string question, Func<long, Task> delete)
    {
      if (orphans.Count == 0)
      {
        return;
      }

      AddSection(heading, orphans.Keys);
      FlushOutput();

      if (await _host.ConfirmAsync(DELETE_HEADING, question))
      {
        foreach (var id in orphans.Values)
        {
          await delete(id);
        }
      }
    }

    private void AddSection(string heading, IEnumerable<string> items)
    {
      var list = items.ToList();

      if (list.Count == 0)
      {
        return;
      }

      _pending.AppendLine(Environment.NewLine + heading);

      foreach (var item in list)
      {
        _pending.AppendLine(item);
      }
    }

    private void FlushOutput()
    {
      _host.AppendOutput(_pending.ToString());
      _pending.Clear();
    }
  }
}
