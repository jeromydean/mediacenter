using System.Windows;
using System.Windows.Input;
using MahApps.Metro.Controls.Dialogs;
using MediaCenter.ViewModels;

namespace MediaCenter.Views
{
  public partial class MovieDialogView : CustomDialog
  {
    public MovieDialogView()
      : base(new MetroDialogSettings { AnimateShow = false, AnimateHide = false })
    {
      InitializeComponent();
    }

    internal void RestoreKeyboardFocus()
    {
      Dispatcher.InvokeAsync(() =>
      {
        if (IsLoaded && IsVisible)
        {
          FocusManager.SetFocusedElement(FocusManager.GetFocusScope(this), this);
          Keyboard.Focus(this);
        }
      }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private async void MovieDialog_Loaded(object sender, RoutedEventArgs e)
    {
      if (DataContext is MovieDialogViewModel viewModel)
      {
        Focus();
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);

        if (IsLoaded && ReferenceEquals(DataContext, viewModel))
        {
          viewModel.ShowSeriesCovers();
          await viewModel.LoadHistory();
        }
      }
    }

    private void SeriesCovers_SizeChanged(object sender, SizeChangedEventArgs e)
    {
      const double POSTER_ASPECT_RATIO = 285.0 / 200;

      if (e.WidthChanged && e.NewSize.Width > 0 && DataContext is MovieDialogViewModel viewModel)
      {
        var slotWidth = e.NewSize.Width / viewModel.SeriesCoverColumns;
        SeriesStrip.Height = Math.Min(slotWidth * POSTER_ASPECT_RATIO, SeriesStrip.MaxHeight);
      }
    }

    private void MovieDialog_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (e.Key == Key.Escape && DataContext is MovieDialogViewModel viewModel)
      {
        e.Handled = true;
        viewModel.CloseCommand.Execute(null);
      }
    }
  }
}
