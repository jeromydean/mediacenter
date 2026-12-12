using MediaCenter.Common.Models.Utilities;
using MediaCenter.Utilities.Import;
using MediaCenter.Utilities.Tests.GoldenData;

namespace MediaCenter.Utilities.Tests.Import
{
  public class MediaInfoMappingsTests
  {
    private static readonly Mappings GOLDEN = Golden.ReadJson<Mappings>("import-mappings.json");

    [Fact]
    public void AudioChannelsMatchMovieViewerCore()
    {
      AssertAllMatch(GOLDEN.AudioChannels, input => (long)MediaInfoMappings.ToAudioChannel(int.Parse(input)));
    }

    [Fact]
    public void AudioFormatsMatchMovieViewerCore()
    {
      AssertAllMatch(GOLDEN.AudioFormats, input => (long)MediaInfoMappings.ToAudioFormat(input));
    }

    [Fact]
    public void FrameRatesMatchMovieViewerCore()
    {
      AssertAllMatch(GOLDEN.FrameRates, input => (long)MediaInfoMappings.ToFps(input));
    }

    [Fact]
    public void CrfMatchesMovieViewerCore()
    {
      AssertAllMatch(GOLDEN.Crf, MediaInfoMappings.ParseCrf);
    }

    [Fact]
    public void BitrateModeDescriptionsMatchMovieViewerCore()
    {
      AssertAllMatch(GOLDEN.BitrateModeDescriptions, input => MediaInfoMappings.DescribeBitrateMode(int.Parse(input)));
    }

    [Theory]
    [InlineData("16:9", 1920, 1080, "1.78:1")]
    [InlineData("2.40:1", 1920, 800, "2.40:1")]
    [InlineData("2.39", 1920, 804, "2.39:1")]
    [InlineData("1.778", 1920, 1080, "1.78:1")]
    [InlineData("4:3", 720, 480, "1.33:1")]
    [InlineData("", 1920, 800, "2.40:1")]
    [InlineData(null, 3840, 1600, "2.40:1")]
    [InlineData("Unknown", 1280, 720, "1.78:1")]
    [InlineData(null, 0, 0, null)]
    [InlineData("1.773", 720, 406, "1.78:1")]
    [InlineData(null, 720, 406, "1.78:1")]
    [InlineData(null, 624, 352, "1.78:1")]
    [InlineData(null, 1916, 1080, "1.78:1")]
    [InlineData(null, 1908, 1080, "1.78:1")]
    [InlineData(null, 720, 410, "1.76:1")]
    [InlineData(null, 720, 403, "1.79:1")]
    public void AspectRatioUsesTheDisplayRatioThenTheResolution(string? mediaInfoAspectRatio, int width, int height, string? expected)
    {
      using var culture = Golden.UseRecordingCulture();

      Assert.Equal(expected, MediaInfoMappings.FormatAspectRatio(mediaInfoAspectRatio, width, height));
    }

    [Fact]
    public void SummaryMatchesMovieViewerCoreFormatting()
    {
      using var culture = Golden.UseRecordingCulture();
      var file = new VideoFileInfo();

      // Two parts: averages are rounded half to even, minutes too, and size uses whole megabytes before formatting.
      VideoFileReader.ApplySummary(file, [655360, 655360], [6291456, 6292480], TimeSpan.FromMinutes(118.5), 4_692_000_000, "CBR");

      Assert.Equal("640 kb/s CBR", file.AudioBitrate);
      Assert.Equal("6,144 kb/s", file.VideoBitrate);
      Assert.Equal(118, file.Runtime);
      Assert.Equal("4.37 GB", file.Filesize);
    }

    [Fact]
    public void SummaryWithNoVideoFilesIsNotAvailable()
    {
      var file = new VideoFileInfo();

      VideoFileReader.ApplySummary(file, [], [], TimeSpan.Zero, 0, string.Empty);

      Assert.Equal("N/A", file.AudioBitrate);
      Assert.Equal("N/A", file.VideoBitrate);
      Assert.Equal(0, file.Runtime);
      Assert.Equal("0 MB", file.Filesize);
    }

    private static void AssertAllMatch(Dictionary<string, string> golden, Func<string, object> map)
    {
      using var culture = Golden.UseRecordingCulture();
      var mismatches = new List<string>();

      foreach (var (input, expected) in golden)
      {
        string actual;

        try
        {
          actual = map(input).ToString()!;
        }
        catch (Exception error)
        {
          actual = $"!{error.GetType().FullName}: {error.Message}";
        }

        if (actual != expected)
        {
          mismatches.Add($"'{input}': expected [{expected}] got [{actual}]");
        }
      }

      Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
    }

    private sealed record Mappings(
      Dictionary<string, string> AudioChannels,
      Dictionary<string, string> AudioFormats,
      Dictionary<string, string> FrameRates,
      Dictionary<string, string> Crf,
      Dictionary<string, string> BitrateModeDescriptions);
  }
}
