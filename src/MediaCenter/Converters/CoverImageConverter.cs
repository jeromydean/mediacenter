using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace MediaCenter.Converters
{
  public sealed class CoverImageConverter : IValueConverter
  {
    private static readonly Uri DefaultPosterUri = new Uri("pack://application:,,,/MediaCenter;component/Assets/MovieDetails/default.jpg");
    private BitmapImage? _defaultPoster;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (value is Uri { IsAbsoluteUri: true } uri && (!uri.IsFile || File.Exists(uri.LocalPath)))
      {
        try
        {
          return new BitmapImage(uri);
        }
        catch (Exception error) when (error is IOException or NotSupportedException)
        {
          return _defaultPoster ??= new BitmapImage(DefaultPosterUri);
        }
      }

      return _defaultPoster ??= new BitmapImage(DefaultPosterUri);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
      return System.Windows.Data.Binding.DoNothing;
    }
  }
}
