using System.Windows.Controls;
using System.Windows.Media;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// A user picture with the display name under it. In the Viewer Selector a click toggles the check mark; in Manage Users the
  /// tile is taller (255) and a double-click edits the user.
  /// </summary>
  public partial class UserTile : UserControl
  {
    private const double SELECTOR_HEIGHT = 230;
    private const double MANAGE_HEIGHT = 255;

    private bool _isChecked;

    public UserTile(UserEdit user, ImageSource picture, bool checkable)
    {
      InitializeComponent();

      User = user;
      Picture.Source = picture;
      NameText.Text = user.DisplayName;
      Tile.Height = checkable ? SELECTOR_HEIGHT : MANAGE_HEIGHT;
      Height = Tile.Height;

      if (checkable)
      {
        MouseLeftButtonUp += (_, _) => IsChecked = !IsChecked;
      }
    }

    public UserEdit User { get; }

    public bool IsChecked
    {
      get => _isChecked;
      set
      {
        _isChecked = value;
        CheckMark.Visibility = value ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
      }
    }
  }
}
