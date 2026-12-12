using System.Windows;
using System.Windows.Input;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's ManageUsers, replicated (decision 17): Add New, double-click a user to edit, no delete, pictures read
  /// from the user image folder.
  /// </summary>
  public partial class ManageUsersWindow : MvcDialog
  {
    private const int TILE_MARGIN = 3;

    private readonly IUtilitiesService _service;
    private readonly UserImages _images;

    private ManageUsersWindow(Window owner, IUtilitiesService service, UserImages images, IReadOnlyList<UserEdit> users)
    {
      InitializeComponent();
      Prepare(owner, Root);

      _service = service;
      _images = images;
      Fill(users);
    }

    public static async Task ShowAsync(Window owner, IUtilitiesService service, UtilitiesSettings settings)
    {
      new ManageUsersWindow(owner, service, new UserImages(settings.UserImageFolderLocation), await service.GetUsers()).ShowDialog();
    }

    private void Fill(IReadOnlyList<UserEdit> users)
    {
      Users.Children.Clear();

      foreach (var user in users)
      {
        AddTile(user);
      }
    }

    private void AddTile(UserEdit user)
    {
      var tile = new UserTile(user, _images.Get(user.Id), checkable: false) { Margin = new Thickness(TILE_MARGIN) };
      tile.MouseDoubleClick += Tile_MouseDoubleClick;
      Users.Children.Add(tile);
      UserCount.Text = $"Count: {Users.Children.Count:n0}";
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
      var user = new UserEdit();

      if (AddEditUserWindow.Show(this, user) && await SaveAsync(user))
      {
        AddTile(user);
      }
    }

    private async void Tile_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
      var user = ((UserTile)sender).User;

      if (AddEditUserWindow.Show(this, user) && await SaveAsync(user))
      {
        Fill(await _service.GetUsers());
      }
    }

    private async Task<bool> SaveAsync(UserEdit user)
    {
      try
      {
        await _service.SaveUser(user);

        return true;
      }
      catch (Exception error)
      {
        ShowMessage(error.Message);

        return false;
      }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
      Close();
    }
  }
}
