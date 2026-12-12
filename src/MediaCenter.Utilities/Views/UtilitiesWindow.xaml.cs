using MahApps.Metro.Controls;
using MediaCenter.UI;
using MediaCenter.Utilities.ViewModels;

namespace MediaCenter.Utilities.Views
{
  public partial class UtilitiesWindow : MetroWindow
  {
    public UtilitiesWindow(UtilitiesViewModel viewModel)
    {
      InitializeComponent();

      SourceInitialized += PopupWindowTransitions.Disable;
      viewModel.Owner = this;
      DataContext = viewModel;
      WindowFit.Apply(this, Root, resizable: true);
    }
  }
}
