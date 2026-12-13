using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using System.Windows.Input;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's AddEditMovieSeries. Changes: the title must be unique on edit too (decision 15), and "Available Movies"
  /// lists movies not in any series as currently saved (decision 32).
  /// </summary>
  public partial class AddEditMovieSeriesWindow : MvcDialog
  {
    private readonly IUtilitiesService _service;
    private readonly MovieSeriesEdit _series;
    private readonly ObservableCollection<MovieRow> _inSeries = [];
    private readonly ObservableCollection<MovieRow> _available = [];
    private bool _saved;

    private AddEditMovieSeriesWindow(Window owner, IUtilitiesService service, IReadOnlyDictionary<long, CatalogMovie> movies, IReadOnlyList<MovieSeriesEdit> allSeries, MovieSeriesEdit? series)
    {
      InitializeComponent();
      Prepare(owner, Root);

      _service = service;
      _series = series ?? new MovieSeriesEdit();
      InSeriesGrid.ItemsSource = _inSeries;
      AvailableGrid.ItemsSource = _available;
      GridTools.FocusOnMouseEnter(InSeriesGrid);
      GridTools.FocusOnMouseEnter(AvailableGrid);
      PreviewTextInput += Window_PreviewTextInput;

      SeriesTitleBox.Text = _series.SeriesTitle;

      foreach (var link in _series.Positions)
      {
        if (movies.TryGetValue(link.MovieId, out var movie))
        {
          _inSeries.Add(new MovieRow(movie, link.Position));
        }
      }

      var inAnySeries = allSeries.SelectMany(item => item.Positions).Select(position => position.MovieId).ToHashSet();

      foreach (var movie in movies.Values.Where(movie => !inAnySeries.Contains(movie.Id)))
      {
        _available.Add(new MovieRow(movie));
      }

      UpdateCounters();
    }

    /// <summary>
    /// Returns the saved series, or null when cancelled.
    /// </summary>
    public static Task<MovieSeriesEdit?> ShowAsync(Window owner, IUtilitiesService service, IReadOnlyDictionary<long, CatalogMovie> movies, IReadOnlyList<MovieSeriesEdit> allSeries, MovieSeriesEdit? series)
    {
      var window = new AddEditMovieSeriesWindow(owner, service, movies, allSeries, series);
      window.ShowDialog();

      return Task.FromResult(window._saved ? window._series : null);
    }

    private void Up_Click(object sender, RoutedEventArgs e)
    {
      MovePosition(-1);
    }

    private void Down_Click(object sender, RoutedEventArgs e)
    {
      MovePosition(1);
    }

    private void MovePosition(int direction)
    {
      if (InSeriesGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var index = GridTools.IndexOf(InSeriesGrid, row);
      var neighborIndex = index + direction;

      if (neighborIndex < 0 || neighborIndex >= _inSeries.Count)
      {
        return;
      }

      var neighbor = (MovieRow)InSeriesGrid.Items[neighborIndex];
      neighbor.Position = row.Position;
      row.Position += direction;
      GridTools.Sort(InSeriesGrid, _inSeries, item => item.Position);
      InSeriesGrid.ScrollIntoView(row);
    }

    private void Right_Click(object sender, RoutedEventArgs e)
    {
      if (InSeriesGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(InSeriesGrid, row);
      _available.Add(new MovieRow(row.Movie));
      _inSeries.Remove(row);
      GridTools.Sort(AvailableGrid, _available, item => item.Folder, GridTools.TextComparer);
      GridTools.ScrollToContent<MovieRow>(AvailableGrid, item => item.Folder, row.Folder);

      for (var i = 0; i < _inSeries.Count; i++)
      {
        ((MovieRow)InSeriesGrid.Items[i]).Position = i + 1;
      }

      UpdateCounters();
      GridTools.FocusAfterTransfer(InSeriesGrid, removedIndex);
    }

    private void Left_Click(object sender, RoutedEventArgs e)
    {
      if (AvailableGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(AvailableGrid, row);
      _inSeries.Add(new MovieRow(row.Movie, _inSeries.Count + 1));
      _available.Remove(row);
      GridTools.ScrollToContent<MovieRow>(InSeriesGrid, item => item.Folder, row.Folder);
      UpdateCounters();
      GridTools.FocusAfterTransfer(AvailableGrid, removedIndex);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
      try
      {
        if (!await ValidateFieldsAsync())
        {
          return;
        }

        var edited = new MovieSeriesEdit { Id = _series.Id, SeriesTitle = SeriesTitleBox.Text.Trim() };
        edited.Positions.AddRange(InSeriesGrid.Items.Cast<MovieRow>().Select(row => new MoviePosition(row.Movie.Id, row.Position)));
        await _service.SaveMovieSeries(edited);

        _series.Id = edited.Id;
        _series.SeriesTitle = edited.SeriesTitle;
        _series.Positions.Clear();
        _series.Positions.AddRange(edited.Positions);
        _saved = true;
        Close();
      }
      catch (Exception error)
      {
        ShowMessage(error.Message);
      }
    }

    private async Task<bool> ValidateFieldsAsync()
    {
      var messages = new StringBuilder();

      if (string.IsNullOrWhiteSpace(SeriesTitleBox.Text))
      {
        messages.AppendLine("Series Title invalid.");
      }

      if (!await _service.IsMovieSeriesTitleUnique(_series.Id, SeriesTitleBox.Text.Trim()))
      {
        messages.AppendLine("Series Title not unique.");
      }

      if (_inSeries.Count == 0)
      {
        messages.AppendLine("No Movies added to Series.");
      }

      if (messages.Length > 0)
      {
        ShowMessage(messages.ToString());
      }

      return messages.Length == 0;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
      Close();
    }

    private void Window_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
      if (!GridTools.IsTypeAheadKey(e.Text))
      {
        return;
      }

      if (AvailableGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<MovieRow>(AvailableGrid, row => row.Folder, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
      else if (InSeriesGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<MovieRow>(InSeriesGrid, row => row.Folder, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
    }

    private void UpdateCounters()
    {
      InSeriesCount.Text = $"Count: {_inSeries.Count:n0}";
      AvailableCount.Text = $"Count: {_available.Count:n0}";
    }
  }
}
