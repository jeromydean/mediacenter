using System.Diagnostics;
using MediaCenter.Common;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Media;
using ScrollBar = System.Windows.Controls.Primitives.ScrollBar;
using MenuItem = System.Windows.Controls.MenuItem;
using MediaCenter.Common.Models;
using MahApps.Metro.Controls;
using MediaCenter.ViewModels;
using MediaCenter.UI;

namespace MediaCenter.Views
{
  /// <summary>
  /// Interaction logic for MainView.xaml
  /// </summary>
  public partial class MainView : MetroWindow
  {
    private static readonly TimeSpan SearchEdgePollInterval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan StartupSpinnerMinimumDuration = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan SearchLeaveDelay = TimeSpan.FromMilliseconds(250);
    private const int COVER_COLUMNS = 9;
    private const int COVER_ROWS = 3;
    private const double COVER_MARGIN_TOTAL = 6;
    private const double COVER_ASPECT_RATIO = 285.0 / 200;
    private const int SEARCH_EDGE_PIXELS = 6;

    public static readonly DependencyProperty CoverWidthProperty = DependencyProperty.Register(
      nameof(CoverWidth), typeof(double), typeof(MainView), new PropertyMetadata(200d));
    public static readonly DependencyProperty CoverHeightProperty = DependencyProperty.Register(
      nameof(CoverHeight), typeof(double), typeof(MainView), new PropertyMetadata(340d));

    public static readonly DependencyProperty IsStartupSpinnerMinimumActiveProperty = DependencyProperty.Register(
      nameof(IsStartupSpinnerMinimumActive), typeof(bool), typeof(MainView), new PropertyMetadata(true));

    public bool IsStartupSpinnerMinimumActive => (bool)GetValue(IsStartupSpinnerMinimumActiveProperty);

    public static readonly DependencyProperty HistoryPosterWidthProperty = DependencyProperty.Register(
      nameof(HistoryPosterWidth), typeof(double), typeof(MainView), new PropertyMetadata(200d));
    public static readonly DependencyProperty HistoryPosterHeightProperty = DependencyProperty.Register(
      nameof(HistoryPosterHeight), typeof(double), typeof(MainView), new PropertyMetadata(286d));
    public static readonly DependencyProperty HistoryAvatarSizeProperty = DependencyProperty.Register(
      nameof(HistoryAvatarSize), typeof(double), typeof(MainView), new PropertyMetadata(220d));

    public double HistoryPosterWidth => (double)GetValue(HistoryPosterWidthProperty);

    public double HistoryPosterHeight => (double)GetValue(HistoryPosterHeightProperty);

    public double HistoryAvatarSize => (double)GetValue(HistoryAvatarSizeProperty);

    public double CoverWidth => (double)GetValue(CoverWidthProperty);

    public double CoverHeight => (double)GetValue(CoverHeightProperty);

    private const double COVER_POPUP_WIDTH = 860;
    private const uint SWP_NO_Z_ORDER = 0x0004;
    private const uint SWP_NO_ACTIVATE = 0x0010;

    private readonly Popup _coverPopup;
    private System.Windows.Controls.ScrollViewer? _coverScrollViewer;
    private FrameworkElement? _hoveredCover;
    private readonly DispatcherTimer _startupSpinnerTimer = new DispatcherTimer { Interval = StartupSpinnerMinimumDuration };
    private readonly DispatcherTimer _searchEdgeTimer = new DispatcherTimer { Interval = SearchEdgePollInterval };
    private bool _wasAtSearchEdge;
    private DateTime _searchLastHovered;
    private long _coverMenuOpening;
    private bool _savingTopList;
    private int _coverPageTransition;

    public MainView(MainViewModel dataContext)
    {
      DataContext = dataContext;
      InitializeComponent();
      _coverPopup = (Popup)Resources["CoverPopup"];
      Deactivated += (_, _) => HideCoverPopup();
      dataContext.PropertyChanged += ScrollToPageStart;
      dataContext.CoverPageTransition = SwitchCoverPage;
      SizeChanged += (_, args) =>
      {
        var width = args.NewSize.Width;
        var posterWidth = Math.Clamp(Math.Round(width / 10), 175, 315);
        SetCurrentValue(HistoryPosterWidthProperty, posterWidth);
        SetCurrentValue(HistoryPosterHeightProperty, Math.Round(posterWidth * (450.0 / 315)));
        SetCurrentValue(HistoryAvatarSizeProperty, Math.Round(posterWidth * 1.1));
      };
      _searchEdgeTimer.Tick += UpdateSearchEdge;
      _startupSpinnerTimer.Tick += (_, _) => FinishStartupSpinnerMinimum();

      if (dataContext.IsInitialSearchPending)
      {
        TopListButtonFrame.Visibility = Visibility.Collapsed;
        PreviousViewsButtonFrame.Visibility = Visibility.Collapsed;
        PinSearchFrame.Visibility = Visibility.Collapsed;
        _searchLastHovered = DateTime.UtcNow;
        SearchFlyoutSurface.Visibility = Visibility.Visible;
      }

      Loaded += (_, _) =>
      {
        _searchEdgeTimer.Start();
        CompositionTarget.Rendering += StartCatalogAfterFirstFrame;

        if (dataContext.IsInitialSearchPending)
        {
          _ = Dispatcher.InvokeAsync(() => SearchTitleBox.Focus(), DispatcherPriority.Input);
        }
      };

      Closed += (_, _) =>
      {
        CompositionTarget.Rendering -= StartCatalogAfterFirstFrame;
        _searchEdgeTimer.Stop();
        _startupSpinnerTimer.Stop();
        dataContext.PropertyChanged -= ScrollToPageStart;
        dataContext.CoverPageTransition = null;
      };
    }

    private void StartCatalogAfterFirstFrame(object? sender, EventArgs e)
    {
      CompositionTarget.Rendering -= StartCatalogAfterFirstFrame;

      if (DataContext is MainViewModel viewModel)
      {
        _ = Dispatcher.InvokeAsync(() => viewModel.ViewLoadedCommand.Execute(null), DispatcherPriority.Background);
        _ = Dispatcher.InvokeAsync(viewModel.PrepareFirstMovieDialog, DispatcherPriority.ApplicationIdle);
      }
    }

    public void ShowOnPreferredMonitor()
    {
      if (Settings.FullScreen)
      {
        WindowStyle = WindowStyle.None;
        ShowTitleBar = false;
        ShowMinButton = false;
        ShowMaxRestoreButton = false;
        ShowCloseButton = false;
        IgnoreTaskbarOnMaximize = true;
        ResizeMode = ResizeMode.NoResize;
      }

      var preferredMonitor = System.Windows.Forms.Screen.AllScreens.LastOrDefault(monitor => !monitor.Primary);

      if (preferredMonitor != null)
      {
        WindowStartupLocation = WindowStartupLocation.Manual;
        var handle = new WindowInteropHelper(this).EnsureHandle();
        var workArea = Settings.FullScreen ? preferredMonitor.Bounds : preferredMonitor.WorkingArea;

        // Both the monitor bounds and HWND coordinates are in device pixels.
        SetWindowPos(handle, IntPtr.Zero, workArea.Left, workArea.Top, workArea.Width, workArea.Height, SWP_NO_Z_ORDER | SWP_NO_ACTIVATE);
      }

      WindowState = WindowState.Maximized;
      Show();
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    private void CoverGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
      UpdateCoverDimensions();
    }

    private void CoverScrollViewer_Loaded(object sender, RoutedEventArgs e)
    {
      var viewer = (System.Windows.Controls.ScrollViewer)sender;
      _coverScrollViewer = viewer;
      viewer.ApplyTemplate();

      if (viewer.Template?.FindName("PART_VerticalScrollBar", viewer) is ScrollBar bar)
      {
        bar.MouseEnter -= CoverScrollBar_MouseEnter;
        bar.MouseEnter += CoverScrollBar_MouseEnter;
        bar.MouseLeave -= CoverScrollBar_MouseLeave;
        bar.MouseLeave += CoverScrollBar_MouseLeave;
        bar.IsMouseCaptureWithinChanged -= CoverScrollBar_IsMouseCaptureWithinChanged;
        bar.IsMouseCaptureWithinChanged += CoverScrollBar_IsMouseCaptureWithinChanged;
        UpdateCoverScrollBarOpacity(bar);
      }

      UpdateCoverDimensions();
    }

    private static void CoverScrollBar_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
      ((ScrollBar)sender).Opacity = 1;
    }

    private static void CoverScrollBar_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
      UpdateCoverScrollBarOpacity((ScrollBar)sender);
    }

    private static void CoverScrollBar_IsMouseCaptureWithinChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
      UpdateCoverScrollBarOpacity((ScrollBar)sender);
    }

    private static void UpdateCoverScrollBarOpacity(ScrollBar bar)
    {
      bar.Opacity = bar.IsMouseOver || bar.IsMouseCaptureWithin ? 1 : 0;
    }

    private void UpdateCoverDimensions()
    {
      var size = GetCoverSize(CoverGrid.ActualWidth, CoverGrid.ActualHeight);

      if (size.IsEmpty)
      {
        return;
      }

      SetCurrentValue(CoverWidthProperty, size.Width);
      SetCurrentValue(CoverHeightProperty, size.Height);
    }

    private static System.Windows.Size GetCoverSize(double availableWidth, double availableHeight)
    {
      var maxWidth = Math.Floor(availableWidth / COVER_COLUMNS) - COVER_MARGIN_TOTAL;
      var maxHeight = Math.Floor(availableHeight / COVER_ROWS) - COVER_MARGIN_TOTAL;

      if (maxWidth <= 0 || maxHeight <= 0)
      {
        return System.Windows.Size.Empty;
      }

      var height = Math.Min(Math.Floor(maxWidth * COVER_ASPECT_RATIO), maxHeight);

      return new System.Windows.Size(maxWidth, height);
    }

    private void StartupLoadingArc_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
      if (e.NewValue is true
          && IsStartupSpinnerMinimumActive
          && DataContext is MainViewModel { IsInitialSearchPending: true })
      {
        Dispatcher.InvokeAsync(() =>
        {
          if (StartupLoadingArc.IsVisible && IsStartupSpinnerMinimumActive)
          {
            _startupSpinnerTimer.Start();
          }
        }, DispatcherPriority.Loaded);
      }
    }

    private void FinishStartupSpinnerMinimum()
    {
      _startupSpinnerTimer.Stop();
      SetCurrentValue(IsStartupSpinnerMinimumActiveProperty, false);
    }

    private bool IsSearchOpen => SearchFlyoutSurface.Visibility == Visibility.Visible;

    private bool IsSearchPinned =>
      PinSearch.IsChecked == true || DataContext is MainViewModel { IsInitialSearchPending: true };

    private void MainView_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
      if (IsSearchOpen && !IsSearchPinned && !SearchFlyoutSurface.IsMouseOver && System.Windows.Input.Mouse.Captured == null)
      {
        SearchFlyoutSurface.Visibility = Visibility.Collapsed;
      }
    }

    private void UpdateSearchEdge(object? sender, EventArgs e)
    {
      if (!IsActive
          || WindowState != WindowState.Maximized
          || DataContext is MainViewModel { ViewMovieDialogCommand: CommunityToolkit.Mvvm.Input.IAsyncRelayCommand { IsRunning: true } })
      {
        _wasAtSearchEdge = false;

        return;
      }

      var monitor = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle);
      var bounds = Settings.FullScreen ? monitor.Bounds : monitor.WorkingArea;
      var pointer = System.Windows.Forms.Cursor.Position;
      var atEdge = pointer.X >= bounds.Left
        && pointer.X < bounds.Right
        && pointer.Y >= bounds.Top
        && pointer.Y < bounds.Top + SEARCH_EDGE_PIXELS;
      var now = DateTime.UtcNow;

      if (atEdge && !_wasAtSearchEdge && !IsSearchOpen)
      {
        HideCoverPopup();
        OpenSearch();
      }

      if (atEdge || SearchFlyoutSurface.IsMouseOver || System.Windows.Input.Mouse.Captured != null)
      {
        _searchLastHovered = now;
      }
      else if (IsSearchOpen && !IsSearchPinned && now - _searchLastHovered >= SearchLeaveDelay)
      {
        SearchFlyoutSurface.Visibility = Visibility.Collapsed;
      }

      _wasAtSearchEdge = atEdge;
    }

    private void Cover_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
      HideCoverPopup();
      _hoveredCover = (FrameworkElement)sender;
      ShowCoverPopup();
    }

    private void Cover_MouseLeave(object sender, RoutedEventArgs e)
    {
      if (ReferenceEquals(sender, _hoveredCover))
      {
        HideCoverPopup();
      }
    }

    private void Cover_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
      if (sender is FrameworkElement { DataContext: MovieModel movie }
          && DataContext is MainViewModel viewModel
          && viewModel.ViewMovieDialogCommand.CanExecute(movie))
      {
        viewModel.ViewMovieDialogCommand.Execute(movie);
      }
    }

    private async void CoverMenu_Opened(object sender, RoutedEventArgs e)
    {
      var menu = (System.Windows.Controls.ContextMenu)sender;
      var opening = ++_coverMenuOpening;
      var add = (System.Windows.Controls.MenuItem)menu.Items[0];
      var remove = (System.Windows.Controls.MenuItem)menu.Items[1];
      var move = (System.Windows.Controls.MenuItem)menu.Items[2];
      var moveUp = (MenuItem)menu.Items[3];
      var moveDown = (MenuItem)menu.Items[4];
      var topListView = DataContext is MainViewModel { ShowingTopList: true } ? Visibility.Visible : Visibility.Collapsed;
      moveUp.Visibility = topListView;
      moveDown.Visibility = topListView;
      moveUp.IsEnabled = false;
      moveDown.IsEnabled = false;

      add.IsEnabled = false;
      remove.IsEnabled = false;

      var model = (menu.PlacementTarget as FrameworkElement)?.DataContext as MovieModel;
      move.IsEnabled = model?.Movie != null;

      if (model?.Movie == null || DataContext is not MainViewModel viewModel || _savingTopList)
      {
        return;
      }

      if (viewModel.ShowingTopList)
      {
        remove.IsEnabled = true;
        SetTopListMoveLimit(moveUp, viewModel.GetTopListMoveLimit(model, -1));
        SetTopListMoveLimit(moveDown, viewModel.GetTopListMoveLimit(model, 1));

        return;
      }

      try
      {
        var ids = await viewModel.GetTopMovieIds();

        if (opening == _coverMenuOpening && menu.IsOpen && !_savingTopList)
        {
          var isOnList = ids.Contains(model.Movie.id);
          add.IsEnabled = !isOnList;
          remove.IsEnabled = isOnList;
        }
      }
      catch (Exception error)
      {
        if (opening == _coverMenuOpening && menu.IsOpen)
        {
          ShowCoverActionError("Could not load the Top List.", error);
        }
      }
    }

    private async void AddToTopList_Click(object sender, RoutedEventArgs e)
    {
      await SetTopListMembership(sender, true);
    }

    private async void RemoveFromTopList_Click(object sender, RoutedEventArgs e)
    {
      await SetTopListMembership(sender, false);
    }

    private async Task SetTopListMembership(object sender, bool isOnTopList)
    {
      var model = GetCoverMenuMovie(sender);

      if (_savingTopList || model?.Movie == null || DataContext is not MainViewModel viewModel)
      {
        return;
      }

      _savingTopList = true;

      try
      {
        await viewModel.SetTopMovieMembership(model.Movie.id, isOnTopList);
      }
      catch (Exception error)
      {
        ShowCoverActionError("Could not save the Top List change.", error);
      }
      finally
      {
        _savingTopList = false;
      }
    }

    private static void SetTopListMoveLimit(MenuItem item, int maximum)
    {
      var steps = (MahApps.Metro.Controls.NumericUpDown)item.Tag;
      steps.Maximum = Math.Max(1, maximum);
      steps.Value = 1;
      item.IsEnabled = maximum > 0;
    }

    private void TopListSteps_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
      e.Handled = true;
    }

    private async void MoveTopListUp_Click(object sender, RoutedEventArgs e)
    {
      await MoveTopListMovie(sender, -1);
    }

    private async void MoveTopListDown_Click(object sender, RoutedEventArgs e)
    {
      await MoveTopListMovie(sender, 1);
    }

    private async Task MoveTopListMovie(object sender, int offset)
    {
      var movie = GetCoverMenuMovie(sender);

      if (_savingTopList || movie == null || DataContext is not MainViewModel viewModel)
      {
        return;
      }

      _savingTopList = true;

      try
      {
        var steps = (MahApps.Metro.Controls.NumericUpDown)((MenuItem)sender).Tag;
        await viewModel.MoveTopListMovie(movie, offset * (int)(steps.Value ?? 1));
      }
      catch (Exception error)
      {
        ShowCoverActionError("Could not save the Top List position.", error);
      }
      finally
      {
        _savingTopList = false;
      }
    }

    private void MoveToCategory_Click(object sender, RoutedEventArgs e)
    {
      var model = GetCoverMenuMovie(sender);

      if (model?.Movie != null && DataContext is MainViewModel viewModel)
      {
        var dialog = new MoveCategoryView(model, viewModel, this);
        dialog.ShowDialog();
      }
    }

    private static MovieModel? GetCoverMenuMovie(object sender)
    {
      return sender is System.Windows.Controls.MenuItem { Parent: System.Windows.Controls.ContextMenu { PlacementTarget: FrameworkElement cover } }
        ? cover.DataContext as MovieModel
        : null;
    }

    private void ShowCoverActionError(string message, Exception error)
    {
      PopupMessageView.ShowMessage("MediaCenter", $"{message}{Environment.NewLine}{error.Message}", this);
    }

    private void ShowCoverPopup()
    {
      if (_hoveredCover is not { IsLoaded: true, IsMouseOver: true, DataContext: MovieModel movie } cover)
      {
        return;
      }

      var topLeft = cover.PointToScreen(new System.Windows.Point());
      var bottomRight = cover.PointToScreen(new System.Windows.Point(cover.ActualWidth, cover.ActualHeight));
      var screenCenter = new System.Drawing.Point((int)((topLeft.X + bottomRight.X) / 2), (int)((topLeft.Y + bottomRight.Y) / 2));
      var workArea = System.Windows.Forms.Screen.FromPoint(screenCenter).WorkingArea;
      var workAreaStart = cover.PointFromScreen(new System.Windows.Point(workArea.Left, workArea.Top));
      var workAreaEnd = cover.PointFromScreen(new System.Windows.Point(workArea.Right, workArea.Bottom));
      var roomAbove = Math.Max(0, -workAreaStart.Y);
      var roomBelow = Math.Max(0, workAreaEnd.Y - cover.ActualHeight);
      var availableHeight = Math.Max(roomAbove, roomBelow);
      var availableWidth = workAreaEnd.X - workAreaStart.X;

      if (availableHeight <= 0 || availableWidth <= 0)
      {
        return;
      }

      var summary = movie.Summary;
      var summaryLimit = Settings.SummaryTrimSize;

      if (!string.IsNullOrWhiteSpace(summary) && summaryLimit >= 0 && summary.Length > summaryLimit)
      {
        summary = summary[..summaryLimit] + "...";
      }

      var content = (Border)_coverPopup.Child;
      content.Width = Math.Min(COVER_POPUP_WIDTH, availableWidth);
      content.DataContext = new
      {
        movie.TitleWithYear,
        movie.Movie,
        movie.RuntimeMinutes,
        movie.MpaaRatingDescription,
        movie.GenreList,
        movie.LanguageList,
        movie.ActorList,
        movie.DirectorList,
        movie.WriterList,
        TrimmedSummary = summary,
        ContentWidth = Math.Max(1, content.Width - content.Padding.Left - content.Padding.Right - content.BorderThickness.Left - content.BorderThickness.Right)
      };
      content.MaxHeight = availableHeight;
      _coverPopup.CustomPopupPlacementCallback = (popupSize, targetSize, _) =>
      {
        var left = Math.Clamp(0, workAreaStart.X, Math.Max(workAreaStart.X, workAreaEnd.X - popupSize.Width));
        var placeAbove = popupSize.Height <= roomAbove || roomAbove >= roomBelow;
        var top = placeAbove ? -popupSize.Height : targetSize.Height;

        return new[] { new CustomPopupPlacement(new System.Windows.Point(left, top), PopupPrimaryAxis.Horizontal) };
      };
      _coverPopup.PlacementTarget = cover;
      _coverPopup.IsOpen = true;
    }

    private void HideCoverPopup()
    {
      _coverPopup.IsOpen = false;
      _coverPopup.PlacementTarget = null;
      _hoveredCover = null;
    }

    private async void MainView_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (DataContext is not MainViewModel viewModel)
      {
        return;
      }

      var key = e.Key;

      if (viewModel.ActiveMovieDialog is { } details)
      {
        if (key == System.Windows.Input.Key.Escape && !details.PlayCommand.IsRunning)
        {
          e.Handled = true;
          await details.CloseCommand.ExecuteAsync(null);
        }

        return;
      }

      var control = System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control;

      if (key == System.Windows.Input.Key.Escape || (control && key == System.Windows.Input.Key.Q))
      {
        e.Handled = true;

        if (PopupMessageView.ShowMessage("Exit", "Do you really want to exit?", this, confirm: true))
        {
          Close();
        }
      }
      else if (control && key == System.Windows.Input.Key.R)
      {
        e.Handled = true;
        await viewModel.ReloadCatalog();
      }
      else if (key == System.Windows.Input.Key.Enter && IsSearchOpen)
      {
        e.Handled = true;
        await ApplySearch(viewModel);
      }
    }

    private async void ApplySearch_Click(object sender, RoutedEventArgs e)
    {
      if (DataContext is MainViewModel viewModel)
      {
        await ApplySearch(viewModel);
      }
    }

    private async Task ApplySearch(MainViewModel viewModel)
    {
      var initialSearch = viewModel.IsInitialSearchPending;

      if (initialSearch)
      {
        SearchDiagnostics.Write("Startup Apply clicked.");
      }

      if (await viewModel.ApplySearch())
      {
        FinishStartupSpinnerMinimum();
        TopListButtonFrame.Visibility = Visibility.Visible;
        PreviousViewsButtonFrame.Visibility = Visibility.Visible;
        PinSearchFrame.Visibility = Visibility.Visible;

        if (PinSearch.IsChecked != true)
        {
          SearchFlyoutSurface.Visibility = Visibility.Collapsed;
        }

        if (initialSearch)
        {
          SearchDiagnostics.Write("First cover grid render started.");
          var renderTimer = Stopwatch.StartNew();
          await Dispatcher.Yield(DispatcherPriority.Loaded);
          SearchDiagnostics.Write($"First cover grid WPF layout/render pass completed in {renderTimer.ElapsedMilliseconds} ms. Items: {CoverGrid.Items.Count}.");
        }
      }
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
      if (DataContext is MainViewModel viewModel)
      {
        viewModel.ClearSearch();
      }
    }

    private async void TopList_Click(object sender, RoutedEventArgs e)
    {
      if (DataContext is MainViewModel viewModel
          && await viewModel.ShowTopList()
          && PinSearch.IsChecked != true)
      {
        SearchFlyoutSurface.Visibility = Visibility.Collapsed;
      }
    }

    private async void PreviousViews_Click(object sender, RoutedEventArgs e)
    {
      if (DataContext is MainViewModel viewModel && await viewModel.ShowPreviousViews() && PinSearch.IsChecked != true)
      {
        SearchFlyoutSurface.Visibility = Visibility.Collapsed;
      }
    }

    private void PagingBar_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
      if (PinPaging.IsChecked == true || !PagingBar.IsKeyboardFocusWithin)
      {
        return;
      }

      if (PreviousViewsList.IsVisible)
      {
        PreviousViewsList.Focus();
      }
      else if (CoverGrid.IsVisible)
      {
        CoverGrid.Focus();
      }
      else
      {
        Focus();
      }
    }

    private async Task SwitchCoverPage(Action applyPage)
    {
      var transition = ++_coverPageTransition;
      HideCoverPopup();
      CoverGrid.Opacity = 0;
      CoverGrid.IsHitTestVisible = false;

      try
      {
        var rendered = new TaskCompletionSource();
        EventHandler onRendering = (_, _) => rendered.TrySetResult();
        System.Windows.Media.CompositionTarget.Rendering += onRendering;

        try
        {
          await Task.WhenAny(rendered.Task, Task.Delay(50));
        }
        finally
        {
          System.Windows.Media.CompositionTarget.Rendering -= onRendering;
        }

        await Dispatcher.Yield(DispatcherPriority.Background);

        if (transition == _coverPageTransition)
        {
          applyPage();
          await Dispatcher.Yield(DispatcherPriority.Loaded);
        }
      }
      finally
      {
        if (transition == _coverPageTransition)
        {
          CoverGrid.Opacity = 1;
          CoverGrid.IsHitTestVisible = true;
        }
      }
    }

    private async void PageNumber_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
      if (sender is System.Windows.Controls.TextBox { IsKeyboardFocusWithin: true } box
          && DataContext is MainViewModel viewModel
          && int.TryParse(box.Text, out var page))
      {
        await viewModel.GoToPageAsync(page);
      }
    }

    private void PageNumber_LostKeyboardFocus(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e)
    {
      ((System.Windows.Controls.TextBox)sender).GetBindingExpression(System.Windows.Controls.TextBox.TextProperty)?.UpdateTarget();
    }

    private void ScrollToPageStart(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
      if (e.PropertyName != nameof(MainViewModel.VisibleContent) && e.PropertyName != nameof(MainViewModel.VisiblePreviousViews))
      {
        return;
      }

      Dispatcher.InvokeAsync(() =>
      {
        _coverScrollViewer?.ScrollToTop();

        if (PreviousViewsList.Items.Count > 0)
        {
          PreviousViewsList.ScrollIntoView(PreviousViewsList.Items[0]);
        }
      }, DispatcherPriority.Loaded);
    }

    private void Button_Click(object sender, System.Windows.RoutedEventArgs e)
    {
      OpenSearch();
    }

    private void OpenSearch()
    {
      _searchLastHovered = DateTime.UtcNow;
      SearchFlyoutSurface.Visibility = Visibility.Visible;
      Dispatcher.InvokeAsync(() => SearchTitleBox.Focus(), DispatcherPriority.Input);
    }
  }
}