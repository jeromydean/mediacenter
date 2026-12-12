using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's ManageTVSeries. Changes (decision 12): the list is sorted by title, and the two filters combine
  /// (a show is listed when it matches either checked filter; with neither checked, every show is listed).
  /// </summary>
  public partial class ManageTvSeriesWindow : MvcDialog
  {
    private readonly IUtilitiesService _service;
    private readonly List<CatalogTvShow> _shows;
    private readonly ObservableCollection<TvShowRow> _rows = [];

    private ManageTvSeriesWindow(Window owner, IUtilitiesService service, IReadOnlyList<CatalogTvShow> shows)
    {
      InitializeComponent();
      Prepare(owner, Root);

      _service = service;
      _shows = shows.ToList();
      SeriesGrid.ItemsSource = _rows;
      GridTools.FocusOnMouseEnter(SeriesGrid);
      PreviewTextInput += Window_PreviewTextInput;
      Refill();
    }

    public static async Task ShowAsync(Window owner, IUtilitiesService service)
    {
      new ManageTvSeriesWindow(owner, service, await service.GetTvShows()).ShowDialog();
    }

    private void Refill()
    {
      var missingPosition = MissingPositionBox.IsChecked == true;
      var missingLabel = MissingLabelBox.IsChecked == true;

      bool Matches(CatalogTvShow show)
      {
        if (!missingPosition && !missingLabel)
        {
          return true;
        }

        return (missingPosition && show.Seasons.Any(season => season.Position == 0))
               || (missingLabel && show.Seasons.Any(season => string.IsNullOrWhiteSpace(season.DisplayLabel)));
      }

      _rows.Clear();

      foreach (var row in _shows.Where(Matches).Select(show => new TvShowRow(show)).OrderBy(row => row.Title, GridTools.TextComparer))
      {
        _rows.Add(row);
      }

      SeriesCount.Text = $"Count: {_rows.Count:n0}";
    }

    private void Filter_Click(object sender, RoutedEventArgs e)
    {
      Refill();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
      if (SeriesGrid.SelectedItem is TvShowRow row && EditTvSeriesWindow.Show(this, _service, row.Show))
      {
        Refill();
      }
    }

    private void SeriesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
      if (e.OriginalSource is FrameworkElement { DataContext: TvShowRow })
      {
        Edit_Click(sender, e);
      }
    }

    private void Window_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
      if (GridTools.IsTypeAheadKey(e.Text) && SeriesGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<TvShowRow>(SeriesGrid, row => row.Title, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
      Close();
    }
  }
}
