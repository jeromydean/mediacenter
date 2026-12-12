using System.Windows;
using System.Windows.Input;
using MahApps.Metro.Controls;
using MediaCenter.Common.Models.Utilities;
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

    public ValidateImdbWindow(ContentEdit content, string exception, Window owner)
    {
      InitializeComponent();

      _content = content;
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
