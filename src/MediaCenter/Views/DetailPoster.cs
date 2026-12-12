using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Image = System.Windows.Controls.Image;

namespace MediaCenter.Views
{
  public static class DetailPoster
  {
    private static readonly Lazy<BitmapImage> Placeholder = new(() =>
      new BitmapImage(new Uri("pack://application:,,,/MediaCenter;component/Assets/MovieDetails/default.jpg")));

    public static readonly DependencyProperty UriProperty = DependencyProperty.RegisterAttached(
      "Uri", typeof(Uri), typeof(DetailPoster), new PropertyMetadata(null, PosterChanged));

    public static readonly DependencyProperty DecodeWidthProperty = DependencyProperty.RegisterAttached(
      "DecodeWidth", typeof(int), typeof(DetailPoster), new PropertyMetadata(0));

    public static Uri? GetUri(Image image) => (Uri?)image.GetValue(UriProperty);

    public static void SetUri(Image image, Uri? value) => image.SetValue(UriProperty, value);

    public static int GetDecodeWidth(Image image) => (int)image.GetValue(DecodeWidthProperty);

    public static void SetDecodeWidth(Image image, int value) => image.SetValue(DecodeWidthProperty, value);

    private static async void PosterChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
      var image = (Image)sender;
      image.Source = Placeholder.Value;

      if (e.NewValue is not Uri uri)
      {
        return;
      }

      try
      {
        if (!uri.IsFile)
        {
          image.Source = new BitmapImage(uri);

          return;
        }

        var decodeWidth = GetDecodeWidth(image);
        var poster = await Task.Run(() =>
        {
          using var stream = File.OpenRead(uri.LocalPath);
          var bitmap = new BitmapImage();
          bitmap.BeginInit();
          bitmap.StreamSource = stream;
          bitmap.CacheOption = BitmapCacheOption.OnLoad;
          bitmap.DecodePixelWidth = decodeWidth;
          bitmap.EndInit();
          bitmap.Freeze();

          return bitmap;
        });

        if (ReferenceEquals(GetUri(image), uri))
        {
          image.Source = poster;
        }
      }
      catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException)
      {
        System.Diagnostics.Debug.WriteLine(error.Message);
      }
    }
  }
}
