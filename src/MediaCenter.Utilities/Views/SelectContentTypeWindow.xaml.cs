using System.Windows;
using MediaCenter.Common.Enums;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's SelectMovieOrTVShow: Movies, TV Shows, or Escape to cancel.
  /// </summary>
  public partial class SelectContentTypeWindow : MvcDialog
  {
    public SelectContentTypeWindow(Window owner)
    {
      InitializeComponent();
      Prepare(owner, Root);
    }

    public ContentType? SelectedContentType { get; private set; }

    public static ContentType? Ask(Window owner)
    {
      var window = new SelectContentTypeWindow(owner);
      window.ShowDialog();

      return window.SelectedContentType;
    }

    private void Movies_Click(object sender, RoutedEventArgs e)
    {
      SelectedContentType = ContentType.Movies;
      Close();
    }

    private void TvShows_Click(object sender, RoutedEventArgs e)
    {
      SelectedContentType = ContentType.TVShows;
      Close();
    }
  }
}
