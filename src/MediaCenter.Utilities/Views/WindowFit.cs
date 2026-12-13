using System.Windows;
using System.Windows.Media;
using MahApps.Metro.Controls;
using MediaCenter.UI;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// Opens a window at its designed size, scaled down uniformly when the screen's work area is smaller (design answer A).
  /// The root element carries the design size (Width and Height); SizeToContent sizes the window around it.
  /// </summary>
  public static class WindowFit
  {
    /// <summary>
    /// Sub-dialogs are laid out in MovieViewerCore's designer pixels (125% scaling) and drawn 1.2× larger to fit
    /// MediaCenter's text (decision 31): 1.2 ÷ 1.25 = 0.96.
    /// </summary>
    public const double DIALOG_SCALE = Typography.TEXT_SCALE / MVC_DESIGN_SCALE;

    private const double MVC_DESIGN_SCALE = 1.25;
    private const double WINDOW_BORDER = 2;

    public static void Apply(Window window, FrameworkElement root, bool resizable, double designScale = 1)
    {
      window.SizeToContent = SizeToContent.WidthAndHeight;
      window.WindowStartupLocation = WindowStartupLocation.Manual;

      // Work out the scale up front from the design size and the window chrome, which does not scale with the content.
      var workArea = SystemParameters.WorkArea;
      var chromeHeight = 2 * WINDOW_BORDER + (window is MetroWindow { ShowTitleBar: true } metro ? metro.TitleBarHeight : 0);
      var fit = Math.Min(1, Math.Min((workArea.Width - 2 * WINDOW_BORDER) / (root.Width * designScale), (workArea.Height - chromeHeight) / (root.Height * designScale)));
      var scale = designScale * fit;

      if (scale != 1)
      {
        root.LayoutTransform = new ScaleTransform(scale, scale);
      }

      window.Loaded += (_, _) => Place(window, root, resizable);
    }

    private static void Place(Window window, FrameworkElement root, bool resizable)
    {
      var workArea = SystemParameters.WorkArea;

      if (resizable)
      {
        // Keep the opening size, then let the content stretch with the window, as MovieViewerCore's anchored controls did.
        var width = window.ActualWidth;
        var height = window.ActualHeight;
        window.SizeToContent = SizeToContent.Manual;
        window.Width = width;
        window.Height = height;
        root.Width = double.NaN;
        root.Height = double.NaN;
      }

      var owner = window.Owner;

      if (owner != null && owner.IsVisible)
      {
        // Centered on the owner, as MovieViewerCore's CenterParent dialogs were, but kept inside the work area.
        window.Left = Clamp(owner.Left + (owner.ActualWidth - window.ActualWidth) / 2, workArea.Left, workArea.Right - window.ActualWidth);
        window.Top = Clamp(owner.Top + (owner.ActualHeight - window.ActualHeight) / 2, workArea.Top, workArea.Bottom - window.ActualHeight);
      }
      else
      {
        window.Left = workArea.Left + Math.Max(0, (workArea.Width - window.ActualWidth) / 2);
        window.Top = workArea.Top + Math.Max(0, (workArea.Height - window.ActualHeight) / 2);
      }
    }

    private static double Clamp(double value, double minimum, double maximum)
    {
      return Math.Max(minimum, Math.Min(value, Math.Max(minimum, maximum)));
    }
  }
}
