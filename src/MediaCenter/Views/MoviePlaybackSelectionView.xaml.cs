using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MahApps.Metro.Controls;
using MediaCenter.Common.Models;
using MediaCenter.UI;

namespace MediaCenter.Views
{
  public partial class MoviePlaybackSelectionView : MetroWindow
  {
    public MoviePlaybackSelectionView(IReadOnlyList<ViewerChoice> viewers, HashSet<long> previousViewers, Window? owner = null)
    {
      const double ORIGINAL_WIDTH = 1708;
      const double ORIGINAL_HEIGHT = 1426;

      InitializeComponent();
      SourceInitialized += PopupWindowTransitions.Disable;

      Owner = owner;
      Title = "Select Viewers";
      SelectorHeading.Text = Title;

      Width = Math.Min(ORIGINAL_WIDTH, (owner?.ActualWidth ?? ORIGINAL_WIDTH / 0.94) * 0.94);
      Height = Math.Min(ORIGINAL_HEIGHT, (owner?.ActualHeight ?? ORIGINAL_HEIGHT / 0.86) * 0.86);

      SizeToContent = SizeToContent.Manual;

      Choices.ClearValue(HeightProperty);
      Choices.ItemContainerStyle = (Style)Choices.Resources["ViewerTile"];
      Choices.ItemsPanel = (ItemsPanelTemplate)Choices.Resources["ViewerPanel"];
      Choices.PreviewMouseWheel += ViewerChoices_PreviewMouseWheel;

      ScrollViewer.SetHorizontalScrollBarVisibility(Choices, ScrollBarVisibility.Disabled);

      Choices.SelectionMode = System.Windows.Controls.SelectionMode.Multiple;
      Choices.ItemTemplate = (DataTemplate)Choices.Resources["ViewerTemplate"];
      Choices.ItemsSource = viewers;

      foreach (var viewer in viewers.Where(viewer => previousViewers.Contains(viewer.Id)))
      {
        Choices.SelectedItems.Add(viewer);
      }

      ContinueButton.IsEnabled = Choices.SelectedItems.Count > 0;
    }

    public MoviePlaybackSelectionView(IEnumerable<MovieFile> files, Window? owner = null)
    {
      const double ORIGINAL_WIDTH = 1399;
      const double ORIGINAL_HEIGHT = 1204;

      InitializeComponent();
      SourceInitialized += PopupWindowTransitions.Disable;

      Owner = owner;
      Title = "Select version to play:";

      Width = Math.Min(ORIGINAL_WIDTH, (owner?.ActualWidth ?? ORIGINAL_WIDTH / 0.94) * 0.94);
      Height = Math.Min(ORIGINAL_HEIGHT, (owner?.ActualHeight ?? ORIGINAL_HEIGHT / 0.90) * 0.90);

      SizeToContent = SizeToContent.Manual;

      SelectorHeading.Text = Title;
      SelectorHeading.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
      SelectorHeading.Margin = new Thickness(8, 31, 8, 36);

      Choices.Margin = new Thickness(8, 0, 8, 0);
      Choices.BorderThickness = new Thickness(1);
      Choices.ClearValue(HeightProperty);
      Choices.SetResourceReference(BackgroundProperty, "MahApps.Brushes.ThemeBackground");
      Choices.SetResourceReference(ItemsControl.ItemContainerStyleProperty, "PlaybackFolderRow");

      ScrollViewer.SetVerticalScrollBarVisibility(Choices, ScrollBarVisibility.Auto);
      ScrollViewer.SetHorizontalScrollBarVisibility(Choices, ScrollBarVisibility.Auto);

      Choices.DisplayMemberPath = nameof(MovieFile.folder);
      Choices.ItemsSource = files.OrderBy(file => file.folder, StringComparer.OrdinalIgnoreCase);
      Choices.SelectedIndex = 0;
    }

    public long[] ViewerIds => Choices.SelectedItems.Cast<ViewerChoice>().Select(viewer => viewer.Id).ToArray();

    public MovieFile? SelectedFile => Choices.SelectedItem as MovieFile;

    private void ViewerChoices_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
      var scrollViewer = FindViewerScrollViewer(Choices);

      if (scrollViewer == null || scrollViewer.ScrollableHeight <= 0)
      {
        return;
      }

      var wheelSteps = (double)e.Delta / System.Windows.Input.Mouse.MouseWheelDeltaForOneLine;
      scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - wheelSteps * Settings.CoverGridMouseWheelDelta);
      e.Handled = true;
    }

    private static ScrollViewer? FindViewerScrollViewer(DependencyObject parent)
    {
      for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
      {
        var child = VisualTreeHelper.GetChild(parent, index);
        var scrollViewer = child as ScrollViewer ?? FindViewerScrollViewer(child);

        if (scrollViewer != null)
        {
          return scrollViewer;
        }
      }

      return null;
    }


    private void Choices_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
      if (ContinueButton != null)
      {
        ContinueButton.IsEnabled = Choices.SelectedItems.Count > 0;
      }
    }

    private void Selector_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (e.Key == System.Windows.Input.Key.Escape)
      {
        e.Handled = true;
        Close();
      }
    }

    private void Continue_Click(object sender, RoutedEventArgs e)
    {
      DialogResult = true;
    }

    public sealed record ViewerChoice(long Id, string Name, Uri Image);
  }
}
