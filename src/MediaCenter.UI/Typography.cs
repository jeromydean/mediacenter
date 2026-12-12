using FontFamily = System.Windows.Media.FontFamily;

namespace MediaCenter.UI;

public static class Typography
{
  public const double TEXT_SCALE = 1.20;
  public const double BUTTON_SCALE = TEXT_SCALE * 1.10;

  public static FontFamily Verdana { get; } = new("Verdana");
  public static FontFamily MicrosoftSansSerif { get; } = new("Microsoft Sans Serif");

  public static double CompactBodySize => 15 * TEXT_SCALE;

  public static double DetailsTitleSize => 25 * TEXT_SCALE;

  public static double HoverVotesSize => 30 * TEXT_SCALE;

  public static double MenuSize => 12 * TEXT_SCALE;

  public static double HoverBodySize => 26 * TEXT_SCALE;

  public static double HoverEmphasisSize => 38 * TEXT_SCALE;

  public static double BodySize => 21 * TEXT_SCALE;

  public static double SecondaryLabelSize => 19 * TEXT_SCALE;

  public static double ActionButtonSize => 16 * BUTTON_SCALE;

  public static double MessageSize => 17 * TEXT_SCALE;

  public static double CompactActionButtonSize => 14 * BUTTON_SCALE;

  public static double FilePickerSize => 18.3333 * TEXT_SCALE;

  public static double DetailsBodySize => 22 * TEXT_SCALE;

  public static double RatingSize => 23 * TEXT_SCALE;

  public static double LinkSize => 16 * TEXT_SCALE;
}
