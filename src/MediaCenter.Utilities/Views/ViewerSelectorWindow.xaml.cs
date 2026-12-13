using System.Windows;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's ViewerSelector for Manage Top Movie List: click users to check them; Ready needs exactly one.
  /// </summary>
  public partial class ViewerSelectorWindow : MvcDialog
  {
    private const int TILE_MARGIN = 3;

    private ViewerSelectorWindow(Window owner, IReadOnlyList<UserEdit> users, UserImages images)
    {
      InitializeComponent();
      Prepare(owner, Root);

      foreach (var user in users)
      {
        Viewers.Children.Add(new UserTile(user, images.Get(user.Id), checkable: true) { Margin = new Thickness(TILE_MARGIN) });
      }
    }

    public UserEdit? SelectedUser { get; private set; }

    public static async Task<UserEdit?> ShowAsync(Window owner, IUtilitiesService service, UtilitiesSettings settings)
    {
      var window = new ViewerSelectorWindow(owner, await service.GetUsers(), new UserImages(settings.UserImageFolderLocation));
      window.ShowDialog();

      return window.SelectedUser;
    }

    private void Ready_Click(object sender, RoutedEventArgs e)
    {
      var checkedUsers = Viewers.Children.OfType<UserTile>().Where(tile => tile.IsChecked).ToList();

      if (checkedUsers.Count == 1)
      {
        SelectedUser = checkedUsers[0].User;
        Close();
      }
      else
      {
        ShowMessage("Invalid # of users selected.");
      }
    }
  }
}
