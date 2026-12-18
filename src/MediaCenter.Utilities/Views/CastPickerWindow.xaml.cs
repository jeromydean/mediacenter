using System.Windows;
using MediaCenter.Utilities.Imdb;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// Validate IMDB's cast picker: check the actors to keep. OK closes with true (the caller reads CastPicker.SelectedNames);
  /// Cancel or Escape closes with false and changes nothing.
  /// </summary>
  public partial class CastPickerWindow : MvcDialog
  {
    public CastPickerWindow(CastPicker picker, string titleWithYear, Window owner)
    {
      InitializeComponent();

      DataContext = picker;
      HeadingText.Text = titleWithYear;
      HeadingText.ToolTip = titleWithYear;
      Prepare(owner, Root);
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
      DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
      DialogResult = false;
    }

    protected override void OnEscape()
    {
      DialogResult = false;
    }
  }
}
