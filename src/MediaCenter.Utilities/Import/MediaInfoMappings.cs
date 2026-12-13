using System.Text.RegularExpressions;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models;

namespace MediaCenter.Utilities.Import
{
  /// <summary>
  /// Ports of MovieViewerCore's CalcAudioChannel, CalcAudioFormat, CalcFPS, and ParseCRFValue, pinned by golden-master tests.
  /// Unknown values throw, as in MovieViewerCore, so the import reports the file instead of guessing.
  /// </summary>
  public static class MediaInfoMappings
  {
    private const string NOT_AVAILABLE = "N/A";

    public static AudioChannel ToAudioChannel(int channel)
    {
      switch (channel)
      {
        case 1:
          return AudioChannel.Mono;

        case 2:
          return AudioChannel.Stereo;

        case 3:
          return AudioChannel._3CH;

        case 4:
          return AudioChannel._4CH;

        case 5:
        case 6:
          return AudioChannel._51;

        case 7:
          return AudioChannel._61;

        case 8:
          return AudioChannel._71;

        default:
          throw new Exception(channel.ToString());
      }
    }

    public static AudioFormat ToAudioFormat(string format)
    {
      switch (format)
      {
        case "AAC":
          return AudioFormat.AAC;

        case "AC-3":
        case "AC3":
          return AudioFormat.AC3;

        case "DTS":
          return AudioFormat.DTS;

        case "FLAC":
          return AudioFormat.FLAC;

        case "MP3":
        case "MPEG Layer 3":
          return AudioFormat.MP3;

        case "MPEG Audio":
        case "MPEG AUDIO":
          return AudioFormat.MPEG;

        case "PCM":
          return AudioFormat.PCM;

        case "Dolby TrueHD":
        case "MLP FBA":
        case "THD":
        case "TrueHD":
          return AudioFormat.TrueHD;

        case "Vorbis":
        case "VORBIS":
          return AudioFormat.Vorbis;

        case "WMA":
          return AudioFormat.WMA;

        default:
          throw new Exception(format);
      }
    }

    public static FPS ToFps(string fps)
    {
      switch (fps)
      {
        case "15":
          return FPS._15_000;

        case "17.982":
          return FPS._17_982;

        case "17.986":
          return FPS._17_986;

        case "18":
          return FPS._18_000;

        case "18.927":
        case "18.928":
          return FPS._18_927;

        case "19.18":
          return FPS._19_180;

        case "19.405":
        case "19.409":
          return FPS._19_405;

        case "19.973":
          return FPS._19_973;

        case "19.98":
        case "20":
          return FPS._20_000;

        case "22.037":
        case "22.041":
          return FPS._22_037;

        case "23.976":
          return FPS._23_976;

        case "24":
        case "24.331":
        case "24.041":
          return FPS._24_000;

        case "25":
        case "24.975":
          return FPS._25_000;

        case "29.801":
        case "29.847":
        case "29.852":
        case "29.97":
          return FPS._29_970;

        case "59.88":
        case "59.94":
        case "60":
          return FPS._59_940;

        default:
          throw new Exception(fps);
      }
    }

    public static string ParseCrf(string mediaText)
    {
      var crf = NOT_AVAILABLE;

      if (mediaText.Contains("crf"))
      {
        var afterCrf = Regex.Split(mediaText, "crf=");

        if (afterCrf.Length > 1)
        {
          crf = Regex.Split(afterCrf[1], " ")[0];
        }
      }

      return crf;
    }

    public static string DescribeBitrateMode(int bitrateMode)
    {
      return MovieModel.GetDescription((AudioBitrateMode)bitrateMode);
    }

    /// <summary>
    /// The display aspect ratio as "{0:0.00}:1" (decision 28). MovieViewerCore formatted MediaInfo's AspectRatio category enum here,
    /// which saved its index ("0.00:1", "5.00:1"). Accepts "16:9", "2.40:1", "2.39", or "1.778", and falls back to width ÷ height.
    /// </summary>
    public static string? FormatAspectRatio(string? mediaInfoAspectRatio, int width, int height)
    {
      var ratio = ParseRatio(mediaInfoAspectRatio);

      const decimal NEAR_WIDESCREEN = 1.77m;
      const decimal WIDESCREEN = 1.78m;

      if (ratio is not > 0 && width > 0 && height > 0)
      {
        ratio = (decimal)width / height;
      }

      // Resolutions a few pixels short of 16:9 (720x406, 624x352, 1916x1080) are saved as 16:9 (decision 36).
      if (ratio is > 0 && Math.Round(ratio.Value, 2, MidpointRounding.AwayFromZero) == NEAR_WIDESCREEN)
      {
        ratio = WIDESCREEN;
      }

      return ratio is > 0 ? string.Format("{0:0.00}:1", ratio.Value) : null;
    }

    private static decimal? ParseRatio(string? text)
    {
      if (string.IsNullOrWhiteSpace(text))
      {
        return null;
      }

      var parts = text.Trim().Split(':');
      var invariant = System.Globalization.CultureInfo.InvariantCulture;

      if (parts.Length == 2
          && decimal.TryParse(parts[0], System.Globalization.NumberStyles.Number, invariant, out var numerator)
          && decimal.TryParse(parts[1], System.Globalization.NumberStyles.Number, invariant, out var denominator)
          && denominator > 0)
      {
        return numerator / denominator;
      }

      if (parts.Length == 1 && decimal.TryParse(parts[0], System.Globalization.NumberStyles.Number, invariant, out var value))
      {
        return value;
      }

      return null;
    }
  }
}
