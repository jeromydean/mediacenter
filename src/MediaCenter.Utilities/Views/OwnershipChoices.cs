using MediaCenter.Common.Enums;
using MediaCenter.Common.Models;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// The "Content Type" choices on the ownership windows: OwnershipType by description, defaulting to the third (BluRay), as in MovieViewerCore.
  /// </summary>
  public static class OwnershipChoices
  {
    public const int DEFAULT_INDEX = 2;

    public static IReadOnlyList<KeyValuePair<string, OwnershipType>> All { get; } =
      Enum.GetValues<OwnershipType>().Select(type => new KeyValuePair<string, OwnershipType>(MovieModel.GetDescription(type), type)).ToList();

    public static OwnershipType Selected(object? selectedItem)
    {
      return ((KeyValuePair<string, OwnershipType>)selectedItem!).Value;
    }
  }
}
