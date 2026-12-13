using System.IO;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;
using MediaInfo.Analysis;
using MediaInfo.Analysis.Results;

namespace MediaCenter.Utilities.Import
{
  /// <summary>
  /// Port of MovieViewerCore's TryGetVideoFileInfo: reads every video file in a folder with MediaInfo and sums or averages
  /// the results into one movie file or episode row. Kept from MovieViewerCore: values read before a failing file stay counted,
  /// the last file read sets the audio and video details, and a failing file is reported to the output and skipped.
  /// Changed (decision 28): the aspect ratio is the real display ratio instead of MediaInfo's category enum.
  /// </summary>
  public static class VideoFileReader
  {
    private const string NOT_AVAILABLE = "N/A";
    private const double BYTES_PER_KILOBIT_UNIT = 1024;
    private const long BYTES_PER_MEGABYTE_STEP = 1024;
    private const double MEGABYTES_PER_GIGABYTE = 1024;

    /// <summary>
    /// MediaInfo's analyzer (MediaInfo.Wrapper.Core 26.10+), which replaced the obsolete MediaInfoWrapper. AsLegacy() exposes
    /// the same properties MovieViewerCore read; the first audio and video stream are still used, not the analyzer's "best" ones.
    /// </summary>
    private static readonly IMediaInfoAnalyzer ANALYZER = MediaInfoAnalyzer.CreateDefault(MediaAnalysisOptions.Default, null);

    public static async Task<VideoFileInfo> ReadAsync(DirectoryInfo directory, FileInfo[] files, VideoType videoType, VideoCodec videoCodec, IReadOnlyCollection<string> videoExtensions, Action<string> output)
    {
      var videoFile = new VideoFileInfo();
      var audioBitrates = new List<int>();
      var videoBitrates = new List<int>();
      var runtime = TimeSpan.Zero;
      long filesize = 0;
      var audioBitrateType = string.Empty;

      foreach (var file in files.Where(file => videoExtensions.Contains(file.Extension)))
      {
        var mediaInfo = (await ANALYZER.AnalyzeAsync(file.FullName, CancellationToken.None)).AsLegacy();

        if (!mediaInfo.HasVideo)
        {
          continue;
        }

        try
        {
          var audio = mediaInfo.AudioStreams[0];
          var video = mediaInfo.VideoStreams[0];

          audioBitrates.Add(Convert.ToInt32(audio.Bitrate));
          videoBitrates.Add(Convert.ToInt32(video.Bitrate));

          runtime += video.Duration;
          filesize += file.Length;
          audioBitrateType = MediaInfoMappings.DescribeBitrateMode((int)audio.BitrateMode);

          videoFile.AudioChannel = MediaInfoMappings.ToAudioChannel(audio.Channel);
          videoFile.AudioFormat = MediaInfoMappings.ToAudioFormat(string.IsNullOrWhiteSpace(audio.CodecName) ? audio.Format : audio.CodecName);
          videoFile.AspectRatio = MediaInfoMappings.FormatAspectRatio(mediaInfo.AspectRatio, video.Width, video.Height);
          videoFile.Fps = MediaInfoMappings.ToFps(video.FrameRate.ToString());
          videoFile.Resolution = $"{video.Width}x{video.Height}";
          videoFile.Crf = MediaInfoMappings.ParseCrf(mediaInfo.Text);
        }
        catch (Exception error)
        {
          output($"{file.FullName}{Environment.NewLine}{error}{Environment.NewLine}{Environment.NewLine}{Environment.NewLine}");
        }
      }

      videoFile.VideoCodec = videoCodec;
      videoFile.VideoType = videoType;
      videoFile.Folder = directory.Name;
      videoFile.FilePath = directory.FullName;
      ApplySummary(videoFile, audioBitrates, videoBitrates, runtime, filesize, audioBitrateType);

      return videoFile;
    }

    /// <summary>
    /// MovieViewerCore's bitrate, runtime, and size formatting, including its rounding (banker's rounding, whole megabytes before formatting).
    /// </summary>
    internal static void ApplySummary(VideoFileInfo videoFile, IReadOnlyList<int> audioBitrates, IReadOnlyList<int> videoBitrates, TimeSpan runtime, long filesize, string audioBitrateType)
    {
      videoFile.AudioBitrate = audioBitrates.Count > 0 ? string.Format("{0} kb/s {1}", Math.Round(audioBitrates.Average() / BYTES_PER_KILOBIT_UNIT, 0), audioBitrateType) : NOT_AVAILABLE;
      videoFile.VideoBitrate = videoBitrates.Count > 0 ? string.Format("{0:n0} kb/s", Math.Round(videoBitrates.Average() / BYTES_PER_KILOBIT_UNIT, 0)) : NOT_AVAILABLE;
      videoFile.Runtime = Convert.ToInt64(runtime.TotalMinutes);

      double size = filesize / BYTES_PER_MEGABYTE_STEP / BYTES_PER_MEGABYTE_STEP;

      if (size < MEGABYTES_PER_GIGABYTE)
      {
        videoFile.Filesize = string.Format("{0} MB", Math.Round(size, 0));
      }
      else
      {
        videoFile.Filesize = string.Format("{0} GB", Math.Round(size / MEGABYTES_PER_GIGABYTE, 2));
      }
    }
  }
}
