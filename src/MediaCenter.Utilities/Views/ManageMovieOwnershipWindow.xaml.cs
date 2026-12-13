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
  /// MovieViewerCore's ManageMovieOwnership: movies moved to Owned take the selected Content Type; Save sends the full owned
  /// list (dbo.SetMoviesOwned resets every other movie to unowned) and closes.
  /// </summary>
  public partial class ManageMovieOwnershipWindow : MvcDialog
  {
    private readonly IUtilitiesService _service;
    private readonly ObservableCollection<MovieRow> _owned = [];
    private readonly ObservableCollection<MovieRow> _notOwned = [];

    private ManageMovieOwnershipWindow(Window owner, IUtilitiesService service, IReadOnlyList<CatalogMovie> movies)
    {
      InitializeComponent();
      Prepare(owner, Root);

      _service = service;
      OwnedGrid.ItemsSource = _owned;
      NotOwnedGrid.ItemsSource = _notOwned;
      GridTools.FocusOnMouseEnter(OwnedGrid);
      GridTools.FocusOnMouseEnter(NotOwnedGrid);
      PreviewTextInput += Window_PreviewTextInput;

      OwnershipBox.ItemsSource = OwnershipChoices.All;
      OwnershipBox.SelectedIndex = OwnershipChoices.DEFAULT_INDEX;

      foreach (var movie in movies)
      {
        (movie.Ownership == OwnershipType.None ? _notOwned : _owned).Add(new MovieRow(movie));
      }

      UpdateCounters();
    }

    public static async Task ShowAsync(Window owner, IUtilitiesService service)
    {
      new ManageMovieOwnershipWindow(owner, service, await service.GetMovies()).ShowDialog();
    }

    private void Right_Click(object sender, RoutedEventArgs e)
    {
      if (OwnedGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(OwnedGrid, row);
      _notOwned.Add(new MovieRow(row.Movie));
      _owned.Remove(row);
      GridTools.Sort(NotOwnedGrid, _notOwned, item => item.Folder, GridTools.TextComparer);
      GridTools.ScrollToContent<MovieRow>(NotOwnedGrid, item => item.Folder, row.Folder);
      UpdateCounters();
      GridTools.FocusAfterTransfer(OwnedGrid, removedIndex);
    }

    private void Left_Click(object sender, RoutedEventArgs e)
    {
      if (NotOwnedGrid.SelectedItem is not MovieRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(NotOwnedGrid, row);
      row.Movie.Ownership = OwnershipChoices.Selected(OwnershipBox.SelectedItem);
      _owned.Add(new MovieRow(row.Movie) { Ownership = MovieModel.GetDescription(row.Movie.Ownership) });
      _notOwned.Remove(row);
      GridTools.Sort(OwnedGrid, _owned, item => item.Folder, GridTools.TextComparer);
      GridTools.ScrollToContent<MovieRow>(OwnedGrid, item => item.Folder, row.Folder);
      UpdateCounters();
      GridTools.FocusAfterTransfer(NotOwnedGrid, removedIndex);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
      try
      {
        await _service.SaveMovieOwnership(_owned.Select(row => row.Movie).ToList());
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

      if (NotOwnedGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<MovieRow>(NotOwnedGrid, row => row.Folder, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
      else if (OwnedGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<MovieRow>(OwnedGrid, row => row.Folder, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
    }

    private void UpdateCounters()
    {
      OwnedCount.Text = $"Count: {_owned.Count:n0}";
      NotOwnedCount.Text = $"Count: {_notOwned.Count:n0}";
    }
  }
}
