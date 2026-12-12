using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaCenter.DataAccess.Services;
using MediaCenter.UI;
using MediaCenter.Utilities.Features;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.Utilities.Imdb;
using MediaCenter.Utilities.Import;
using MediaCenter.Utilities.Views;

namespace MediaCenter.Utilities.ViewModels
{
  /// <summary>
  /// The main "Utilities" window. One task runs at a time; the buttons are disabled while it runs (decision 24),
  /// and an unexpected error is written to the output box (decision 23).
  /// </summary>
  public partial class UtilitiesViewModel : ObservableObject, IOrphanCheckHost
  {
    private const string INITIAL_STATUS = "Processing Status";
    private const int IMPORT_PROGRESS_INTERVAL_MS = 250;

    private readonly IUtilitiesService _service;
    private readonly UtilitiesSettings _settings;
    private readonly Dispatcher _dispatcher;

    [ObservableProperty]
    private string _outputText = string.Empty;

    [ObservableProperty]
    private string _statusText = INITIAL_STATUS;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool _isBusy;

    public UtilitiesViewModel(IUtilitiesService service, UtilitiesSettings settings)
    {
      _service = service;
      _settings = settings;
      _dispatcher = Dispatcher.CurrentDispatcher;

      VerifyCommand = new AsyncRelayCommand(VerifyAsync);
      AddNewMoviesCommand = new AsyncRelayCommand(AddNewMoviesAsync);
      NextTenImdbCommand = new AsyncRelayCommand(NextTenImdbAsync);
      ManageSeriesCommand = new AsyncRelayCommand(() => RunAsync(ManageSeriesAsync));
      ManageCategoriesCommand = new AsyncRelayCommand(() => RunAsync(() => ManageCategoriesWindow.ShowAsync(Owner!, _service)));
      ManageOwnershipCommand = new AsyncRelayCommand(() => RunAsync(ManageOwnershipAsync));
      ManageUsersCommand = new AsyncRelayCommand(() => RunAsync(() => ManageUsersWindow.ShowAsync(Owner!, _service, _settings)));
      ManageTopMovieListCommand = new AsyncRelayCommand(() => RunAsync(ManageTopMovieListAsync));
      RemoveOrphansCommand = new AsyncRelayCommand(RemoveOrphansAsync);
    }

    public bool IsIdle => !IsBusy;

    /// <summary>
    /// The window that owns the Yes/No prompts.
    /// </summary>
    public Window? Owner { get; set; }

    public IAsyncRelayCommand VerifyCommand { get; }

    public IAsyncRelayCommand AddNewMoviesCommand { get; }

    public IAsyncRelayCommand NextTenImdbCommand { get; }

    public IAsyncRelayCommand ManageSeriesCommand { get; }

    public IAsyncRelayCommand ManageCategoriesCommand { get; }

    public IAsyncRelayCommand ManageOwnershipCommand { get; }

    public IAsyncRelayCommand ManageUsersCommand { get; }

    public IAsyncRelayCommand ManageTopMovieListCommand { get; }

    public IAsyncRelayCommand RemoveOrphansCommand { get; }

    public void AppendOutput(string text)
    {
      _dispatcher.Invoke(() => OutputText += text);
    }

    public Task<bool> ConfirmAsync(string heading, string message)
    {
      return _dispatcher.InvokeAsync(() => PopupMessageView.ShowMessage(heading, message, Owner, confirm: true)).Task;
    }

    private Task VerifyAsync()
    {
      return RunAsync(async () =>
      {
        var output = await Task.Run(() => FolderChecks.Verify(_settings.MovieFolders, _settings.RipTypes));
        OutputText = output;
      });
    }

    private async Task AddNewMoviesAsync()
    {
      IsBusy = true;
      OutputText = string.Empty;

      var progress = new ImportProgress();
      var elapsed = Stopwatch.StartNew();
      var running = true;
      var statusTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(IMPORT_PROGRESS_INTERVAL_MS), DispatcherPriority.Normal, (_, _) => UpdateImportStatus(running, elapsed, progress), _dispatcher);
      UpdateImportStatus(running, elapsed, progress);
      statusTimer.Start();

      try
      {
        await Task.Run(() => new ImportService(_service, _settings, AppendOutput, progress).RunAsync());
      }
      catch (Exception error)
      {
        AppendOutput($"Import failed: {error.Message}{Environment.NewLine}");
      }
      finally
      {
        statusTimer.Stop();
        running = false;
        UpdateImportStatus(running, elapsed, progress);
        IsBusy = false;
      }
    }

    private void UpdateImportStatus(bool running, Stopwatch elapsed, ImportProgress progress)
    {
      var status = running ? "Running" : "Stopped after";
      StatusText = $"{status} {elapsed.Elapsed.TotalMinutes:0.##} Mins --- Processed {progress.Current:n0} of {progress.Total:n0} folders in Top Level >>> {progress.TopLevel}";
    }

    /// <summary>
    /// "Next 10 IMDB": up to 10 movies and 10 TV shows still titled [MISSING]. Each is filled from IMDb (the RapidAPI service,
    /// or the title page when UseAPI is False) and shown in Validate IMDB; Accept saves it, Quit stops the batch (decision 16).
    /// </summary>
    private Task NextTenImdbAsync()
    {
      return RunAsync(async () =>
      {
        foreach (var (id, contentType) in await _service.GetNextImdbList())
        {
          var content = await _service.GetContent(id, contentType);

          if (content == null)
          {
            continue;
          }

          var exception = await FillFromImdbAsync(content);

          if (new ValidateImdbWindow(content, exception, Owner!).ShowDialog() != true)
          {
            return;
          }

          await _service.SaveContent(content);
        }
      });
    }

    private async Task<string> FillFromImdbAsync(ContentEdit content)
    {
      try
      {
        if (_settings.UseApi)
        {
          var details = await new ImdbApiClient(_settings.ImdbApiKey).GetTitleAsync(content.ImdbLink ?? string.Empty);

          return ImdbApiMapper.Fill(content, details);
        }

        await ImdbPageScraper.FillAsync(content);

        return string.Empty;
      }
      catch (Exception error)
      {
        return error.ToString();
      }
    }

    private async Task ManageSeriesAsync()
    {
      switch (SelectContentTypeWindow.Ask(Owner!))
      {
        case ContentType.Movies:
          await ManageMovieSeriesWindow.ShowAsync(Owner!, _service);
          break;

        case ContentType.TVShows:
          await ManageTvSeriesWindow.ShowAsync(Owner!, _service);
          break;
      }
    }

    private async Task ManageOwnershipAsync()
    {
      switch (SelectContentTypeWindow.Ask(Owner!))
      {
        case ContentType.Movies:
          await ManageMovieOwnershipWindow.ShowAsync(Owner!, _service);
          break;

        case ContentType.TVShows:
          await ManageTvOwnershipWindow.ShowAsync(Owner!, _service);
          break;
      }
    }

    private async Task ManageTopMovieListAsync()
    {
      var user = await ViewerSelectorWindow.ShowAsync(Owner!, _service, _settings);

      if (user != null)
      {
        await TopMovieListWindow.ShowAsync(Owner!, _service, user);
      }
    }

    private Task RemoveOrphansAsync()
    {
      OutputText = string.Empty;

      return RunAsync(() => Task.Run(() => new OrphanCheck(_service, _settings, this).RunAsync()));
    }

    private async Task RunAsync(Func<Task> work)
    {
      IsBusy = true;

      try
      {
        await work();
      }
      catch (Exception error)
      {
        AppendOutput($"{Environment.NewLine}{error}{Environment.NewLine}");
      }
      finally
      {
        IsBusy = false;
      }
    }
  }
}
