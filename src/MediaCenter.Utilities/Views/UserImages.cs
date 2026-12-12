using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's LoadUserImages/GetUserImage: every file in UserImageFolderLocation named by a user ID; users without one
  /// show default_user.jpg.
  /// </summary>
  public sealed class UserImages
  {
    private static readonly ImageSource DEFAULT_IMAGE = Load(new Uri("pack://application:,,,/Assets/default_user.jpg"));

    private readonly Dictionary<long, ImageSource> _images = [];

    public UserImages(string folder)
    {
      if (!Directory.Exists(folder))
      {
        return;
      }

      foreach (var path in Directory.GetFiles(folder, "*.*"))
      {
        try
        {
          _images.TryAdd(long.Parse(Path.GetFileNameWithoutExtension(path)), Load(new Uri(path)));
        }
        catch
        {
        }
      }
    }

    public ImageSource Get(long userId)
    {
      return _images.TryGetValue(userId, out var image) ? image : DEFAULT_IMAGE;
    }

    private static ImageSource Load(Uri uri)
    {
      var image = new BitmapImage();
      image.BeginInit();
      image.CacheOption = BitmapCacheOption.OnLoad;
      image.UriSource = uri;
      image.EndInit();
      image.Freeze();

      return image;
    }
  }
}
