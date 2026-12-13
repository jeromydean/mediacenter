using System.ComponentModel;
using MahApps.Metro.Controls;
using MediaCenter.ImdbUpdater.ViewModels;

namespace MediaCenter.ImdbUpdater.Views
{
  public partial class ImdbUpdaterWindow : MetroWindow
  {
    private readonly ImdbUpdaterViewModel _viewModel;

    public ImdbUpdaterWindow(ImdbUpdaterViewModel viewModel)
    {
      InitializeComponent();
      _viewModel = viewModel;
      DataContext = viewModel;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
      _viewModel.Shutdown();
      base.OnClosing(e);
    }
  }
}
