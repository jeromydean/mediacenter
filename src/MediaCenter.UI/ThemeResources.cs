using System.Windows;
using System.Windows.Controls.Primitives;

namespace MediaCenter.UI;

public static class ThemeResources
{
  private const string FONT_SIZE_KEY_PREFIX = "MahApps.Font.Size.";
  private const string BUTTON_FONT_SIZE_KEY_PREFIX = "MahApps.Font.Size.Button";
  private const string DIALOG_BUTTON_FONT_SIZE_KEY = "MahApps.Font.Size.Dialog.Button";

  /// <summary>
  /// Scales the MahApps theme font sizes by the shared typography scales and turns off popup animations.
  /// Call from Application.OnStartup after Theme.xaml has been merged into the application resources.
  /// </summary>
  public static void Apply(Application application)
  {
    ScaleThemeFonts(application.Resources);

    application.Resources[SystemParameters.MenuPopupAnimationKey] = PopupAnimation.None;
    application.Resources[SystemParameters.ComboBoxPopupAnimationKey] = PopupAnimation.None;
    application.Resources[SystemParameters.ToolTipPopupAnimationKey] = PopupAnimation.None;
  }

  private static void ScaleThemeFonts(ResourceDictionary resources)
  {
    // Theme.xaml is merged into the application resources and merges the MahApps dictionaries itself,
    // so look two levels down: the same MahApps dictionaries MediaCenter scaled before the extraction.
    var fontSizeKeys = resources.MergedDictionaries
      .SelectMany(theme => theme.MergedDictionaries.Prepend(theme))
      .SelectMany(dictionary => dictionary.Keys.OfType<string>())
      .Where(key => key.StartsWith(FONT_SIZE_KEY_PREFIX, StringComparison.Ordinal))
      .Distinct()
      .ToArray();

    foreach (var key in fontSizeKeys)
    {
      if (resources[key] is double fontSize)
      {
        var isButtonFont = key.StartsWith(BUTTON_FONT_SIZE_KEY_PREFIX, StringComparison.Ordinal)
                           || key == DIALOG_BUTTON_FONT_SIZE_KEY;
        resources[key] = fontSize * (isButtonFont ? Typography.BUTTON_SCALE : Typography.TEXT_SCALE);
      }
    }
  }
}
