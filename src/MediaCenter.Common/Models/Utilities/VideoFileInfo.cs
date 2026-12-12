using MediaCenter.Common.Enums;

namespace MediaCenter.Common.Models.Utilities
{
  /// <summary>
  /// A movie file or TV episode folder as the import reads it and saves it.
  /// </summary>
  public sealed class VideoFileInfo
  {
    public long Id { get; set; }
    public string Folder { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long Runtime { get; set; }
    public string? Resolution { get; set; }
    public string? AspectRatio { get; set; }
    public string? Filesize { get; set; }
    public string? Crf { get; set; }
    public string? AudioBitrate { get; set; }
    public string? VideoBitrate { get; set; }
    public VideoCodec VideoCodec { get; set; }
    public AudioFormat AudioFormat { get; set; }
    public VideoType VideoType { get; set; }
    public AudioChannel AudioChannel { get; set; }
    public FPS Fps { get; set; }
  }
}
