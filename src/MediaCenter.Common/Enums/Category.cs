using System.ComponentModel;

namespace MediaCenter.Common.Enums
{
  public enum Category
  {
    [Description("Kids")]
    Kids = 1,
    [Description("Middle School")]
    MiddleSchool = 2,
    [Description("New Release")]
    NewRelease = 3,
    [Description("Catalog")]
    Catalog = 4,
    [Description("High School")]
    HighSchool = 5
  }
}
