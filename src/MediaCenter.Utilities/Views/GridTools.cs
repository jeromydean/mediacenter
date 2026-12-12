using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Media;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's DataGridView helpers for WPF DataGrids: type-ahead search (Utilities.HandleLastKeyDownTimer and
  /// ScrollToContent), focus on mouse enter, keeping the next row selected after a transfer (FocusGridAfterTransfer), and sorting.
  /// </summary>
  public static class GridTools
  {
    private const int TYPE_AHEAD_WINDOW_MS = 1000;

    private static DateTime _lastKeyPressed = DateTime.MinValue;
    private static string _typedSoFar = string.Empty;

    /// <summary>
    /// The grid takes keyboard focus when the mouse enters it, as in MovieViewerCore.
    /// </summary>
    public static void FocusOnMouseEnter(DataGrid grid)
    {
      grid.MouseEnter += (_, _) => FocusGrid(grid);
    }

    /// <summary>
    /// Keys typed within a second of each other build up one search; a later key starts a new one.
    /// </summary>
    public static string TypeAhead(char key)
    {
      var now = DateTime.Now;
      _typedSoFar = _lastKeyPressed.AddMilliseconds(TYPE_AHEAD_WINDOW_MS) > now ? _typedSoFar + key : key.ToString();
      _lastKeyPressed = now;

      return _typedSoFar;
    }

    public static bool IsTypeAheadKey(string text)
    {
      return text.Length == 1 && (char.IsLetterOrDigit(text[0]) || text[0] == '.');
    }

    /// <summary>
    /// Selects the first row whose text starts with the key (case-insensitive) and scrolls it to the top.
    /// </summary>
    public static void ScrollToContent<T>(DataGrid grid, Func<T, string> cellText, string key)
    {
      var lowerKey = key.ToLower();

      foreach (var item in grid.Items.OfType<T>())
      {
        if (item != null && cellText(item).ToLower().StartsWith(lowerKey))
        {
          SelectAndShow(grid, item, scrollToTop: true);

          return;
        }
      }
    }

    /// <summary>
    /// After a transfer out of the grid: focus it and select the row that took the removed row's place, or the last row.
    /// </summary>
    public static void FocusAfterTransfer(DataGrid grid, int removedIndex)
    {
      FocusGrid(grid);
      var rows = grid.Items.Cast<object>().ToList();

      if (grid.Columns.Count == 0 || rows.Count == 0)
      {
        return;
      }

      var next = removedIndex < rows.Count ? rows[removedIndex] : rows[^1];
      SelectAndShow(grid, next, scrollToTop: false);
      FocusCell(grid, next);
    }

    /// <summary>
    /// Sorts the rows in place by the key, as DataGridView.Sort did, and clears any header-click sort.
    /// </summary>
    public static void Sort<T, TKey>(DataGrid grid, ObservableCollection<T> rows, Func<T, TKey> key, IComparer<TKey>? comparer = null)
    {
      grid.Items.SortDescriptions.Clear();

      foreach (var column in grid.Columns)
      {
        column.SortDirection = null;
      }

      var sorted = rows.OrderBy(key, comparer ?? Comparer<TKey>.Default).ToList();

      for (var target = 0; target < sorted.Count; target++)
      {
        var current = rows.IndexOf(sorted[target]);

        if (current != target)
        {
          rows.Move(current, target);
        }
      }
    }

    public static IComparer<string> TextComparer => StringComparer.CurrentCulture;

    public static int IndexOf(DataGrid grid, object item)
    {
      return grid.Items.IndexOf(item);
    }

    private static void SelectAndShow(DataGrid grid, object item, bool scrollToTop)
    {
      grid.SelectedItem = item;

      if (grid.Columns.Count > 0)
      {
        grid.CurrentCell = new DataGridCellInfo(item, grid.Columns[0]);
      }

      grid.ScrollIntoView(item);

      if (scrollToTop && FindScrollViewer(grid) is { } scrollViewer)
      {
        grid.UpdateLayout();
        scrollViewer.ScrollToVerticalOffset(grid.Items.IndexOf(item));
      }
    }

    private static void FocusGrid(DataGrid grid)
    {
      if (!grid.IsKeyboardFocusWithin)
      {
        grid.Focus();
      }
    }

    private static void FocusCell(DataGrid grid, object item)
    {
      grid.UpdateLayout();

      if (grid.ItemContainerGenerator.ContainerFromItem(item) is DataGridRow row
          && grid.Columns[0].GetCellContent(row)?.Parent is DataGridCell cell)
      {
        cell.Focus();
      }
    }

    private static ScrollViewer? FindScrollViewer(System.Windows.DependencyObject element)
    {
      for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
      {
        var child = VisualTreeHelper.GetChild(element, i);

        if (child is ScrollViewer viewer)
        {
          return viewer;
        }

        if (FindScrollViewer(child) is { } nested)
        {
          return nested;
        }
      }

      return null;
    }
  }
}
