using System.Windows;

namespace MediaCenter.Views
{
  public partial class PopupMessageView : Window
  {
    private readonly bool _confirm;

    private PopupMessageView(string heading, string message, bool confirm)
    {
      _confirm = confirm;
      InitializeComponent();

      SourceInitialized += PopupWindowTransitions.Disable;
      Heading.Text = heading;
      Message.Text = message;
      AcceptButton.Content = confirm ? "Yes" : "OK";

      CancelButton.Visibility = confirm ? Visibility.Visible : Visibility.Collapsed;
    }

    internal static bool ShowMessage(string heading, string message, Window? owner = null, bool confirm = false)
    {
      var dialog = new PopupMessageView(heading, message, confirm);
      var window = owner ?? System.Windows.Application.Current.MainWindow;

      if (window?.IsVisible == true)
      {
        dialog.Owner = window;
      }
      else
      {
        dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
      }

      return dialog.ShowDialog() == true;
    }

    protected override void OnContentRendered(EventArgs e)
    {
      base.OnContentRendered(e);
      Activate();

      System.Windows.Input.FocusManager.SetFocusedElement(this, AcceptButton);
      System.Windows.Input.Keyboard.Focus(AcceptButton);
    }

    private void Popup_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (_confirm && e.Key is System.Windows.Input.Key.Y or System.Windows.Input.Key.N)
      {
        e.Handled = true;
        DialogResult = e.Key == System.Windows.Input.Key.Y;
      }
      else if (e.Key == System.Windows.Input.Key.Escape)
      {
        e.Handled = true;
        Close();
      }
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
      DialogResult = true;
    }
  }
}
