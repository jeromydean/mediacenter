using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's EditTVSeries: season order and custom labels. Blank labels become "N/A", and saving never changes
  /// season ownership (it sends NULL ownership), as in MovieViewerCore's latest version.
  /// </summary>
  public partial class EditTvSeriesWindow : MvcDialog
  {
    private const string DEFAULT_DISPLAY_LABEL = "N/A";
    private const int MAX_LABEL_LENGTH = 200;

    private readonly IUtilitiesService _service;
    private readonly ObservableCollection<TvSeasonRow> _rows = [];
    private bool _saved;

    private EditTvSeriesWindow(Window owner, IUtilitiesService service, CatalogTvShow show)
    {
      InitializeComponent();
      Prepare(owner, Root);

      _service = service;
      SeriesTitleBox.Text = show.TitleWithYear;
      SeasonsGrid.ItemsSource = _rows;
      GridTools.FocusOnMouseEnter(SeasonsGrid);

      foreach (var season in show.Seasons.OrderBy(season => season.Position).ThenBy(season => season.Label, GridTools.TextComparer))
      {
        _rows.Add(new TvSeasonRow(season) { CustomLabel = GetDisplayLabel(season.DisplayLabel) });
      }
    }

    /// <summary>
    /// Returns true when saved.
    /// </summary>
    public static bool Show(Window owner, IUtilitiesService service, CatalogTvShow show)
    {
      var window = new EditTvSeriesWindow(owner, service, show);
      window.ShowDialog();

      return window._saved;
    }

    internal static string GetDisplayLabel(string? value)
    {
      return string.IsNullOrWhiteSpace(value) ? DEFAULT_DISPLAY_LABEL : value;
    }

    private void Auto_Click(object sender, RoutedEventArgs e)
    {
      CommitEdits();

      for (var i = 0; i < SeasonsGrid.Items.Count; i++)
      {
        ((TvSeasonRow)SeasonsGrid.Items[i]).Position = i + 1;
      }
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
      CommitEdits();

      if (SeasonsGrid.SelectedItem is not TvSeasonRow row)
      {
        return;
      }

      var neighborIndex = GridTools.IndexOf(SeasonsGrid, row) + direction;

      if (neighborIndex < 0 || neighborIndex >= _rows.Count)
      {
        return;
      }

      ((TvSeasonRow)SeasonsGrid.Items[neighborIndex]).Position = row.Position;
      row.Position += direction;
      GridTools.Sort(SeasonsGrid, _rows, item => item.Position);
      SeasonsGrid.ScrollIntoView(row);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
      CommitEdits();
      var messages = new StringBuilder();

      foreach (var row in _rows)
      {
        if (GetDisplayLabel(row.CustomLabel).Length > MAX_LABEL_LENGTH)
        {
          messages.AppendLine("Custom Label must be 200 characters or fewer.");
        }
      }

      if (messages.Length > 0)
      {
        ShowMessage(messages.ToString());

        return;
      }

      try
      {
        foreach (var row in SeasonsGrid.Items.Cast<TvSeasonRow>())
        {
          row.Season.Position = row.Position;
          row.Season.DisplayLabel = GetDisplayLabel(row.CustomLabel);
          await _service.SaveTvSeasonMetadata(row.Season);
        }

        _saved = true;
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

    private void CommitEdits()
    {
      SeasonsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);
    }
  }
}
