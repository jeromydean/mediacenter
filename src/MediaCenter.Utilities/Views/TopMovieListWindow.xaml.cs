using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's ManageUserTopMovieList: the user's ranked list on the left, every other movie on the right; Save replaces
  /// the user's list (dbo.UpdateUserTopMovieList) and closes.
  /// </summary>
  public partial class TopMovieListWindow : MvcDialog
  {
    private readonly IUtilitiesService _service;
    private readonly long _userId;
    private readonly ObservableCollection<MovieRow> _topList = [];
    private readonly ObservableCollection<MovieRow> _available = [];

    private TopMovieListWindow(Window owner, IUtilitiesService service, UserEdit user, IReadOnlyList<CatalogMovie> movies, IReadOnlyList<MoviePosition> positions)
    {
      InitializeComponent();
      Prepare(owner, Root);

      _service = service;
      _userId = user.Id;
      TopListHeading.Text = user.DisplayName + "'s Top Movie List";
      TopListGrid.ItemsSource = _topList;
      AvailableGrid.ItemsSource = _available;
      GridTools.FocusOnMouseEnter(TopListGrid);
      GridTools.FocusOnMouseEnter(AvailableGrid);
      PreviewTextInput += Window_PreviewTextInput;

      var moviesById = movies.ToDictionary(movie => movie.Id);
      var listed = positions.Select(position => position.MovieId).ToHashSet();

      foreach (var position in positions)
      {
        if (moviesById.TryGetValue(position.MovieId, out var movie))
        {
          _topList.Add(new MovieRow(movie, position.Position));
        }
      }

      foreach (var movie in movies.Where(movie => !listed.Contains(movie.Id)))
      {
        _available.Add(new MovieRow(movie));
      }

      UpdateCounters();
    }

    public static async Task ShowAsync(Window owner, IUtilitiesService service, UserEdit user)
    {
      var movies = await service.GetMovies();
      var positions = await service.GetUserTopMovieList(user.Id);

      new TopMovieListWindow(owner, service, user, movies, positions).ShowDialog();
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
      if (TopListGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var neighborIndex = GridTools.IndexOf(TopListGrid, row) + direction;

      if (neighborIndex < 0 || neighborIndex >= _topList.Count)
      {
        return;
      }

      ((MovieRow)TopListGrid.Items[neighborIndex]).Position = row.Position;
      row.Position += direction;
      GridTools.Sort(TopListGrid, _topList, item => item.Position);
      TopListGrid.ScrollIntoView(row);
    }

    private void Right_Click(object sender, RoutedEventArgs e)
    {
      if (TopListGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(TopListGrid, row);
      _available.Add(new MovieRow(row.Movie));
      _topList.Remove(row);
      GridTools.Sort(AvailableGrid, _available, item => item.Folder, GridTools.TextComparer);
      GridTools.ScrollToContent<MovieRow>(AvailableGrid, item => item.Folder, row.Folder);

      for (var i = 0; i < _topList.Count; i++)
      {
        ((MovieRow)TopListGrid.Items[i]).Position = i + 1;
      }

      UpdateCounters();
      GridTools.FocusAfterTransfer(TopListGrid, removedIndex);
    }

    private void Left_Click(object sender, RoutedEventArgs e)
    {
      if (AvailableGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(AvailableGrid, row);
      _topList.Add(new MovieRow(row.Movie, _topList.Count + 1));
      _available.Remove(row);
      GridTools.ScrollToContent<MovieRow>(TopListGrid, item => item.Folder, row.Folder);
      UpdateCounters();
      GridTools.FocusAfterTransfer(AvailableGrid, removedIndex);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
      if (_topList.Count == 0)
      {
        ShowMessage("No Movies added to you list." + Environment.NewLine);

        return;
      }

      try
      {
        await _service.SaveUserTopMovieList(_userId, TopListGrid.Items.Cast<MovieRow>().Select(row => new MoviePosition(row.Movie.Id, row.Position)).ToList());
        Close();
      }
      catch (Exception error)
      {
        ShowMessage(error.Message);
      }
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
      else if (TopListGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<MovieRow>(TopListGrid, row => row.Folder, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
    }

    private void UpdateCounters()
    {
      TopListCount.Text = $"Count: {_topList.Count:n0}";
      AvailableCount.Text = $"Count: {_available.Count:n0}";
    }
  }
}
