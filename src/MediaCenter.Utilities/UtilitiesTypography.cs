using MediaCenter.UI;

namespace MediaCenter.Utilities
{
  /// <summary>
  /// MovieViewerCore's font sizes scaled by MediaCenter's typography (decision 25): text 1.2×, buttons 1.32×.
  /// </summary>
  public static class UtilitiesTypography
  {
    private const double MVC_12_POINT = 16;
    private const double MVC_DEFAULT_TEXT = 12;

    public static double ButtonSize => MVC_12_POINT * Typography.BUTTON_SCALE;

    public static double LabelSize => MVC_12_POINT * Typography.TEXT_SCALE;

    public static double OutputSize => MVC_DEFAULT_TEXT * Typography.TEXT_SCALE;
  }
}
