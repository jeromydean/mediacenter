using System.ComponentModel;

namespace MediaCenter.Common.Enums
{
  public enum AudioBitrateMode : byte
  {
    [Description("CQ")]
    Cq = 0,
    [Description("CBR")]
    Cbr = 1,
    [Description("VBR")]
    Vbr = 2
  }
}
