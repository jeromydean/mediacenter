using System.Windows;
using MahApps.Metro.Controls;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models;
using MediaCenter.UI;

namespace MediaCenter.Views
{
  public partial class TvPlaybackSelectionView : MetroWindow
  {
    private readonly IReadOnlyList<MovieFile> _episodes;

    public TvPlaybackSelectionView(IReadOnlyList<MovieFile> episodes, DateTime? lastViewed, Window? owner = null)
    {
      const double ORIGINAL_WIDTH = 1670;
      const double ORIGINAL_HEIGHT = 1430;

      _episodes = episodes;
      InitializeComponent();

      SourceInitialized += PopupWindowTransitions.Disable;
      Owner = owner;

      Width = Math.Min(ORIGINAL_WIDTH, (owner?.ActualWidth ?? ORIGINAL_WIDTH / 0.94) * 0.94);
      Height = Math.Min(ORIGINAL_HEIGHT, (owner?.ActualHeight ?? ORIGINAL_HEIGHT / 0.86) * 0.86);

      Quality4K.IsEnabled = episodes.Any(episode => GetQuality(episode) == ResolutionType._4K);
      QualityHd.IsEnabled = episodes.Any(episode => GetQuality(episode) == ResolutionType.HD);
      QualitySd.IsEnabled = episodes.Any(episode => GetQuality(episode) == ResolutionType.SD);

      QualityOptions.IsEnabled = Quality4K.IsEnabled || QualityHd.IsEnabled;

      Quality4K.Checked += Quality_Checked;
      QualityHd.Checked += Quality_Checked;
      QualitySd.Checked += Quality_Checked;

      if (Quality4K.IsEnabled)
      {
        Quality4K.IsChecked = true;
      }
      else if (QualityHd.IsEnabled)
      {
        QualityHd.IsChecked = true;
      }
      else
      {
        QualitySd.IsChecked = true;
      }

      NewViewingBox.IsChecked = lastViewed == null || lastViewed < DateTime.Now.AddMonths(-2);
    }

    public MovieFile? SelectedEpisode => EpisodeList.SelectedItem as MovieFile;

    public bool NewViewing => NewViewingBox.IsChecked == true;

    private static ResolutionType GetQuality(MovieFile episode)
    {
      return (VideoType)episode.video_type_id switch
      {
        VideoType._2160p => ResolutionType._4K,
        VideoType._720p or VideoType._1080p => ResolutionType.HD,
        _ => ResolutionType.SD
      };
    }

    private void Quality_Checked(object sender, RoutedEventArgs e)
    {
      var quality = Quality4K.IsChecked == true ? ResolutionType._4K
        : QualityHd.IsChecked == true ? ResolutionType.HD
        : ResolutionType.SD;

      EpisodeList.ItemsSource = _episodes.Where(episode => GetQuality(episode) == quality)
        .OrderBy(episode => episode.folder, StringComparer.OrdinalIgnoreCase);

      EpisodeList.SelectedIndex = 0;
    }

    private void EpisodeList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
      PlayButton.IsEnabled = SelectedEpisode != null;
    }

    private void Selector_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (e.Key == System.Windows.Input.Key.Escape)
      {
        e.Handled = true;
        Close();
      }
    }

    private void Play_Click(object sender, RoutedEventArgs e)
    {
      if (SelectedEpisode != null)
      {
        DialogResult = true;
      }
    }
  }
}
