using System.Windows;
using MahApps.Metro.Controls.Dialogs;
using MediaCenter.DataAccess.Services;
using MediaCenter.Services;
using MediaCenter.ViewModels;
using MediaCenter.Views;
using Microsoft.Extensions.DependencyInjection;

namespace MediaCenter;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
  protected override void OnStartup(StartupEventArgs e)
  {
    ScaleThemeFonts();

    Resources[SystemParameters.MenuPopupAnimationKey] = System.Windows.Controls.Primitives.PopupAnimation.None;
    Resources[SystemParameters.ComboBoxPopupAnimationKey] = System.Windows.Controls.Primitives.PopupAnimation.None;
    Resources[SystemParameters.ToolTipPopupAnimationKey] = System.Windows.Controls.Primitives.PopupAnimation.None;

    ServiceCollection serviceCollection = new ServiceCollection();
    ConfigureServices(serviceCollection);

    IServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();

    MainView mainView = serviceProvider.GetRequiredService<MainView>();
    mainView.ShowOnPreferredMonitor();
  }

  private void ScaleThemeFonts()
  {
    var fontSizes = Resources.MergedDictionaries
      .SelectMany(dictionary => dictionary.Keys.OfType<string>())
      .Where(key => key.StartsWith("MahApps.Font.Size.", StringComparison.Ordinal))
      .Distinct()
      .ToArray();

    foreach (var key in fontSizes)
    {
      if (Resources[key] is double fontSize)
      {
        var isButtonFont = key.StartsWith("MahApps.Font.Size.Button", StringComparison.Ordinal)
                           || key == "MahApps.Font.Size.Dialog.Button";
        Resources[key] = fontSize * (isButtonFont ? Typography.BUTTON_SCALE : Typography.TEXT_SCALE);
      }
    }
  }

  private static void ConfigureServices(IServiceCollection services)
  {
    services.AddTransient<IMovieService, MovieService>(_ => new MovieService(Settings.ContentImageFolderLocation, new UnitOfWorkProvider()));
    
    services.AddTransient<IUnitOfWorkProvider, UnitOfWorkProvider>();

    services.AddTransient<MainViewModel>();
    services.AddTransient<MainView>();

    services.AddTransient<MovieDialogViewModel>();
    services.AddTransient<MovieDialogView>();

    services.AddTransient<MediaPlayerDialogViewModel>();
    services.AddTransient<MediaPlayerDialog>();

    services.AddSingleton<IDialogCoordinator>(DialogCoordinator.Instance);
    services.AddSingleton<IViewService, ViewService>();

    //may need to make this lazy....  sometimes it takes a while to load
    services.AddSingleton<IVLCProvider, VLCProvider>();
  }
}