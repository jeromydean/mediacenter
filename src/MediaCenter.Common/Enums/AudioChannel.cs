using System.ComponentModel;

namespace MediaCenter.Common.Enums
{
  public enum AudioChannel
  {
    [Description("Mono")]
    Mono = 1,
    [Description("Stereo")]
    Stereo = 2,
    [Description("3 Channel (Left, Center, Right)")]
    _3CH = 3,
    [Description("4 Channel (Left, Center, Right, Back Center)")]
    _4CH = 4,
    [Description("5.1 Surround")]
    _51 = 5,
    // 7 channels (6 + LFE). Was labeled "7.1 Surround"; relabeled December 2026 with dbo.AudioChannel (decision 35).
    [Description("6.1 Surround")]
    _61 = 6,
    // 8 channels (7 + LFE). Was labeled "8.1 Surround"; relabeled December 2026 with dbo.AudioChannel (decision 35).
    [Description("7.1 Surround")]
    _71 = 7
  }
}
