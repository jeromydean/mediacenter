using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's ManageCategories, replicated (decision 14): movies only, Save keeps the window open with no confirmation,
  /// and Save does nothing when the category grid is empty. Change (decision 32): Save also updates the in-memory categories, so
  /// switching categories shows what was saved.
  /// </summary>
  public partial class ManageCategoriesWindow : MvcDialog
  {
    private readonly IUtilitiesService _service;
    private readonly IReadOnlyList<CatalogMovie> _movies;
    private readonly ObservableCollection<MovieRow> _inCategory = [];
    private readonly ObservableCollection<MovieRow> _movieList = [];

    private ManageCategoriesWindow(Window owner, IUtilitiesService service, IReadOnlyList<CatalogMovie> movies)
    {
      InitializeComponent();
      Prepare(owner, Root);

      _service = service;
      _movies = movies;
      InCategoryGrid.ItemsSource = _inCategory;
      MovieListGrid.ItemsSource = _movieList;
      GridTools.FocusOnMouseEnter(InCategoryGrid);
      GridTools.FocusOnMouseEnter(MovieListGrid);
      PreviewTextInput += Window_PreviewTextInput;

      CategoryBox.ItemsSource = Enum.GetValues<Category>().Select(category => new KeyValuePair<string, Category>(MovieModel.GetDescription(category), category)).ToList();
      CategoryBox.SelectedIndex = 0;
    }

    public static async Task ShowAsync(Window owner, IUtilitiesService service)
    {
      new ManageCategoriesWindow(owner, service, await service.GetMovies()).ShowDialog();
    }

    private Category SelectedCategory => ((KeyValuePair<string, Category>)CategoryBox.SelectedItem).Value;

    private void CategoryBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
      _inCategory.Clear();
      _movieList.Clear();

      foreach (var movie in _movies)
      {
        (movie.Categories.Contains(SelectedCategory) ? _inCategory : _movieList).Add(new MovieRow(movie));
      }

      UpdateCounters();
    }

    private void Right_Click(object sender, RoutedEventArgs e)
    {
      Transfer(InCategoryGrid, _inCategory, MovieListGrid, _movieList);
    }

    private void Left_Click(object sender, RoutedEventArgs e)
    {
      Transfer(MovieListGrid, _movieList, InCategoryGrid, _inCategory);
    }

    private void Transfer(System.Windows.Controls.DataGrid fromGrid, ObservableCollection<MovieRow> from, System.Windows.Controls.DataGrid toGrid, ObservableCollection<MovieRow> to)
    {
      if (fromGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(fromGrid, row);
      to.Add(new MovieRow(row.Movie));
      from.Remove(row);
      GridTools.Sort(toGrid, to, item => item.Folder, GridTools.TextComparer);
      GridTools.ScrollToContent<MovieRow>(toGrid, item => item.Folder, row.Folder);
      UpdateCounters();
      GridTools.FocusAfterTransfer(fromGrid, removedIndex);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
      if (CategoryBox.SelectedIndex < 0 || _inCategory.Count == 0)
      {
        return;
      }

      var category = SelectedCategory;

      try
      {
        await _service.SaveMovieCategories(category, _inCategory.Select(row => row.Movie.Id).ToList());

        foreach (var row in _inCategory.Where(row => !row.Movie.Categories.Contains(category)))
        {
          row.Movie.Categories.Add(category);
        }

        foreach (var row in _movieList)
        {
          row.Movie.Categories.Remove(category);
        }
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

      if (InCategoryGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<MovieRow>(InCategoryGrid, row => row.Folder, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
      else if (MovieListGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<MovieRow>(MovieListGrid, row => row.Folder, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
    }

    private void UpdateCounters()
    {
      InCategoryCount.Text = $"Count: {_inCategory.Count:n0}";
      MovieListCount.Text = $"Count: {_movieList.Count:n0}";
    }
  }
}
