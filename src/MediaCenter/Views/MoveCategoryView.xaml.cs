using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using MahApps.Metro.Controls;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models;
using MediaCenter.ViewModels;
using MediaCenter.UI;

namespace MediaCenter.Views
{
  public partial class MoveCategoryView : MetroWindow
  {
    private const double REFERENCE_WIDTH = 800;
    private const double REFERENCE_HEIGHT = 766;

    private readonly MovieModel _movie;
    private readonly MainViewModel _viewModel;
    private bool _saving;

    public MoveCategoryView(MovieModel movie, MainViewModel viewModel, Window owner)
    {
      _movie = movie;
      _viewModel = viewModel;
      InitializeComponent();
      SourceInitialized += PopupWindowTransitions.Disable;

      Owner = owner;
      var scale = Math.Min(Math.Max(1, owner.ActualHeight / 1080), Math.Min(owner.ActualWidth * 0.94 / REFERENCE_WIDTH, owner.ActualHeight * 0.90 / REFERENCE_HEIGHT));
      Width = REFERENCE_WIDTH * scale;
      Height = REFERENCE_HEIGHT * scale;

      CategoryBox.ItemsSource = Enum.GetValues<Category>().Select(category =>
      {
        var name = category.ToString();
        var description = typeof(Category).GetField(name)?.GetCustomAttribute<DescriptionAttribute>()?.Description;

        return new KeyValuePair<long, string>((long)category, description ?? name);
      });

      SourceBox.ItemsSource = movie.MovieFiles;
      DestinationBox.ItemsSource = Settings.MovieFolders;

      if (movie.MovieFiles.Count == 1)
      {
        SourceBox.SelectedIndex = 0;
      }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
      base.OnClosing(e);

      if (_saving)
      {
        e.Cancel = true;
      }
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (e.Key == Key.Escape)
      {
        e.Handled = true;
        Close();
      }
    }

    private async void Move_Click(object sender, RoutedEventArgs e)
    {
      if (CategoryBox.SelectedValue is not long categoryId)
      {
        PopupMessageView.ShowMessage("Move to Category", "Select a category.", this);

        return;
      }

      var movieFile = SourceBox.SelectedItem as MovieFile;
      var destination = DestinationBox.SelectedItem as string;
      var moveFolder = movieFile != null || destination != null;

      if (moveFolder && (string.IsNullOrWhiteSpace(movieFile?.filepath) || string.IsNullOrWhiteSpace(destination)))
      {
        PopupMessageView.ShowMessage("Move to Category", "Select a movie folder and a destination.", this);

        return;
      }

      _saving = true;
      Fields.IsEnabled = false;

      try
      {
        await _viewModel.MoveMovieToCategory(_movie, categoryId, movieFile, destination);
        _saving = false;
        DialogResult = true;
      }
      catch (Exception error)
      {
        PopupMessageView.ShowMessage("Could not move to category", error.Message, this);
      }
      finally
      {
        _saving = false;
        Fields.IsEnabled = true;
      }
    }
  }
}
