using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's ManageMovieSeries: series on the left (sorted by title), the selected series' movies on the right,
  /// Add New and Edit (or double-click) open Add/Edit Movie Series.
  /// </summary>
  public partial class ManageMovieSeriesWindow : MvcDialog
  {
    private readonly IUtilitiesService _service;
    private readonly Dictionary<long, CatalogMovie> _movies;
    private readonly List<MovieSeriesEdit> _allSeries;
    private readonly ObservableCollection<SeriesRow> _seriesRows = [];
    private readonly ObservableCollection<MovieRow> _movieRows = [];

    private ManageMovieSeriesWindow(Window owner, IUtilitiesService service, IReadOnlyList<CatalogMovie> movies, IReadOnlyList<MovieSeriesEdit> series)
    {
      InitializeComponent();
      Prepare(owner, Root);

      _service = service;
      _movies = movies.ToDictionary(movie => movie.Id);
      _allSeries = series.OrderBy(item => item.SeriesTitle, GridTools.TextComparer).ToList();

      SeriesGrid.ItemsSource = _seriesRows;
      MoviesGrid.ItemsSource = _movieRows;
      GridTools.FocusOnMouseEnter(SeriesGrid);
      GridTools.FocusOnMouseEnter(MoviesGrid);
      PreviewTextInput += Window_PreviewTextInput;

      foreach (var item in _allSeries)
      {
        _seriesRows.Add(new SeriesRow(item));
      }

      UpdateCounters();
    }

    public static async Task ShowAsync(Window owner, IUtilitiesService service)
    {
      var movies = await service.GetMovies();
      var series = await service.GetMovieSeries();

      new ManageMovieSeriesWindow(owner, service, movies, series).ShowDialog();
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
      var series = await AddEditMovieSeriesWindow.ShowAsync(this, _service, _movies, _allSeries, null);

      if (series != null)
      {
        _allSeries.Add(series);
        _seriesRows.Add(new SeriesRow(series));
        GridTools.Sort(SeriesGrid, _seriesRows, row => row.SeriesTitle, GridTools.TextComparer);
        UpdateCounters();
      }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
      if (SeriesGrid.SelectedItem is not SeriesRow row)
      {
        return;
      }

      if (await AddEditMovieSeriesWindow.ShowAsync(this, _service, _movies, _allSeries, row.Series) != null)
      {
        // The row shows the series object, so re-adding it refreshes the title, as MovieViewerCore's grid refresh did.
        var index = _seriesRows.IndexOf(row);
        _seriesRows[index] = new SeriesRow(row.Series);
        SeriesGrid.SelectedItem = _seriesRows[index];
        GridTools.Sort(SeriesGrid, _seriesRows, item => item.SeriesTitle, GridTools.TextComparer);
        UpdateCounters();
      }
    }

    private void SeriesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
      if (e.OriginalSource is FrameworkElement { DataContext: SeriesRow })
      {
        Edit_Click(sender, e);
      }
    }

    private void SeriesGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
      _movieRows.Clear();

      if (SeriesGrid.SelectedItem is SeriesRow row)
      {
        foreach (var link in row.Series.Positions)
        {
          if (_movies.TryGetValue(link.MovieId, out var movie))
          {
            _movieRows.Add(new MovieRow(movie, link.Position));
          }
        }
      }

      UpdateCounters();
    }

    private void Window_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
      if (!GridTools.IsTypeAheadKey(e.Text))
      {
        return;
      }

      if (SeriesGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<SeriesRow>(SeriesGrid, row => row.SeriesTitle, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
      else if (MoviesGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<MovieRow>(MoviesGrid, row => row.Folder, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
    }

    private void UpdateCounters()
    {
      SeriesCount.Text = $"Count: {_seriesRows.Count:n0}";
      MoviesCount.Text = $"Count: {_movieRows.Count:n0}";
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
      Close();
    }
  }
}
