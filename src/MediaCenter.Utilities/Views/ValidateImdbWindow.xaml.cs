using System.Windows;
using System.Windows.Input;
using MahApps.Metro.Controls;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.DataAccess.Services;
using MediaCenter.UI;
using MediaCenter.Utilities.Imdb;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's ValidateIMDB form: Accept validates and closes with true; Quit or Escape closes with false.
  /// </summary>
  public partial class ValidateImdbWindow : MetroWindow
  {
    private readonly ContentEdit _content;
    private readonly IUtilitiesService _service;

    public ValidateImdbWindow(ContentEdit content, string exception, IUtilitiesService service, Window owner)
    {
      InitializeComponent();

      _content = content;
      _service = service;
      Owner = owner;
      SourceInitialized += PopupWindowTransitions.Disable;
      WindowFit.Apply(this, Root, resizable: false, WindowFit.DIALOG_SCALE);

      var fields = ImdbValidation.ToFields(content);
      UniqueTitleBox.Text = fields.UniqueTitle;
      TitleBox.Text = fields.Title;
      ImdbBox.Text = fields.ImdbLink;
      YearBox.Text = fields.Year;
      RatingBox.Text = fields.Rating;
      MpaaRatingBox.Text = fields.MpaaRating;
      VotesBox.Text = fields.Votes;
      CastBox.Text = fields.Cast;
      LanguagesBox.Text = fields.Languages;
      GenresBox.Text = fields.Genres;
      RuntimeBox.Text = fields.Runtime;
      DirectorsBox.Text = fields.Directors;
      WritersBox.Text = fields.Writers;
      SummaryBox.Text = fields.Summary;
      ExceptionsBox.Text = exception;
      PickCastButton.IsEnabled = content.ImdbCast.Count > 0;
    }

    /// <summary>
    /// Opens the cast picker with every actor from the IMDb fill; OK replaces the Cast box with the checked names.
    /// </summary>
    private async void PickCast_Click(object sender, RoutedEventArgs e)
    {
      PickCastButton.IsEnabled = false;

      try
      {
        var libraryTitles = await _service.GetCastLibraryTitles(_content.ImdbCast);
        var picker = new CastPicker(_content.ImdbCast, ImdbValidation.CastBoxNames(CastBox.Text), libraryTitles, _content.ContentType, _content.Id);

        if (new CastPickerWindow(picker, _content.TitleWithYear, this).ShowDialog() == true)
        {
          CastBox.Text = ImdbValidation.JoinNames(picker.SelectedNames);
        }
      }
      catch (Exception error)
      {
        ExceptionsBox.Text = error.ToString();
      }
      finally
      {
        PickCastButton.IsEnabled = _content.ImdbCast.Count > 0;
      }
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
      var fields = new ImdbFields(UniqueTitleBox.Text, TitleBox.Text, ImdbBox.Text, YearBox.Text, RatingBox.Text, MpaaRatingBox.Text, VotesBox.Text,
        CastBox.Text, LanguagesBox.Text, GenresBox.Text, RuntimeBox.Text, DirectorsBox.Text, WritersBox.Text, SummaryBox.Text);
      var (valid, exceptions) = ImdbValidation.Apply(_content, fields);
      ExceptionsBox.Text = exceptions;

      if (valid)
      {
        DialogResult = true;
      }
    }

    private void Quit_Click(object sender, RoutedEventArgs e)
    {
      DialogResult = false;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
      if (e.Key == Key.Escape)
      {
        e.Handled = true;
        DialogResult = false;
      }
    }
  }
}
