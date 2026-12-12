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
  /// MovieViewerCore's ManageTVOwnership: seasons listed as "show title  -  season label", both grids sorted by title. Save sends
  /// the full owned list through dbo.SetTVShowSeasonsOwned (which resets every other season) and closes.
  /// </summary>
  public partial class ManageTvOwnershipWindow : MvcDialog
  {
    private readonly IUtilitiesService _service;
    private readonly ObservableCollection<TvSeasonRow> _owned = [];
    private readonly ObservableCollection<TvSeasonRow> _notOwned = [];

    private ManageTvOwnershipWindow(Window owner, IUtilitiesService service, IReadOnlyList<CatalogTvSeason> seasons)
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

      foreach (var season in seasons)
      {
        (season.Ownership == OwnershipType.None ? _notOwned : _owned).Add(new TvSeasonRow(season));
      }

      GridTools.Sort(OwnedGrid, _owned, row => row.OwnershipTitle, GridTools.TextComparer);
      GridTools.Sort(NotOwnedGrid, _notOwned, row => row.OwnershipTitle, GridTools.TextComparer);
      UpdateCounters();
    }

    public static async Task ShowAsync(Window owner, IUtilitiesService service)
    {
      new ManageTvOwnershipWindow(owner, service, await service.GetTvSeasons()).ShowDialog();
    }

    private void Right_Click(object sender, RoutedEventArgs e)
    {
      if (OwnedGrid.SelectedItem is not TvSeasonRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(OwnedGrid, row);
      _notOwned.Add(new TvSeasonRow(row.Season));
      _owned.Remove(row);
      GridTools.Sort(NotOwnedGrid, _notOwned, item => item.OwnershipTitle, GridTools.TextComparer);
      GridTools.ScrollToContent<TvSeasonRow>(NotOwnedGrid, item => item.OwnershipTitle, row.OwnershipTitle);
      UpdateCounters();
      GridTools.FocusAfterTransfer(OwnedGrid, removedIndex);
    }

    private void Left_Click(object sender, RoutedEventArgs e)
    {
      if (NotOwnedGrid.SelectedItem is not TvSeasonRow row)
      {
        return;
      }

      var removedIndex = GridTools.IndexOf(NotOwnedGrid, row);
      row.Season.Ownership = OwnershipChoices.Selected(OwnershipBox.SelectedItem);
      _owned.Add(new TvSeasonRow(row.Season) { Ownership = MovieModel.GetDescription(row.Season.Ownership) });
      _notOwned.Remove(row);
      GridTools.Sort(OwnedGrid, _owned, item => item.OwnershipTitle, GridTools.TextComparer);
      GridTools.ScrollToContent<TvSeasonRow>(OwnedGrid, item => item.OwnershipTitle, row.OwnershipTitle);
      UpdateCounters();
      GridTools.FocusAfterTransfer(NotOwnedGrid, removedIndex);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
      try
      {
        await _service.SaveTvSeasonOwnership(_owned.Select(row => row.Season).ToList());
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
        GridTools.ScrollToContent<TvSeasonRow>(NotOwnedGrid, row => row.OwnershipTitle, GridTools.TypeAhead(e.Text[0]));
        e.Handled = true;
      }
      else if (OwnedGrid.IsKeyboardFocusWithin)
      {
        GridTools.ScrollToContent<TvSeasonRow>(OwnedGrid, row => row.OwnershipTitle, GridTools.TypeAhead(e.Text[0]));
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
