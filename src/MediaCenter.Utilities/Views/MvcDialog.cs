using System.Windows;
using System.Windows.Input;
using MahApps.Metro.Controls;
using MediaCenter.UI;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// Base for the sub-dialogs: MovieViewerCore's fixed-size, no-control-box forms, laid out in its designer pixels and scaled by
  /// WindowFit.DIALOG_SCALE (decision 31). Escape runs OnEscape, as MovieViewerCore's KeyPreview handlers did.
  /// </summary>
  public class MvcDialog : MetroWindow
  {
    public MvcDialog()
    {
      TitleCharacterCasing = System.Windows.Controls.CharacterCasing.Normal;
      ShowInTaskbar = false;
      ShowIconOnTitleBar = false;
      ShowMinButton = false;
      ShowMaxRestoreButton = false;
      ShowCloseButton = false;
      ResizeMode = ResizeMode.NoResize;
      WindowTransitionsEnabled = false;
      SetResourceReference(BorderBrushProperty, "WindowOutlineBrush");
      SourceInitialized += PopupWindowTransitions.Disable;
      PreviewKeyDown += Dialog_PreviewKeyDown;
    }

    /// <summary>
    /// Call after InitializeComponent with the dialog's root element (sized in MovieViewerCore's designer pixels).
    /// </summary>
    protected void Prepare(Window? owner, FrameworkElement root, double designScale = WindowFit.DIALOG_SCALE)
    {
      if (owner is { IsLoaded: true })
      {
        Owner = owner;
      }

      // MovieViewerCore's forms with no caption and no control box had no title bar at all.
      ShowTitleBar = !string.IsNullOrEmpty(Title);

      WindowFit.Apply(this, root, resizable: false, designScale);
    }

    /// <summary>
    /// MovieViewerCore's MessageBox.Show(text) with no caption.
    /// </summary>
    protected void ShowMessage(string message)
    {
      PopupMessageView.ShowMessage(string.Empty, message, this);
    }

    protected virtual void OnEscape()
    {
      Close();
    }

    private void Dialog_PreviewKeyDown(object sender, KeyEventArgs e)
    {
      if (e.Key == Key.Escape)
      {
        e.Handled = true;
        OnEscape();
      }
    }
  }
}
