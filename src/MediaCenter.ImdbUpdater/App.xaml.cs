using System.Windows;
using MediaCenter.DataAccess.Services;
using MediaCenter.ImdbUpdater.Updating;
using MediaCenter.ImdbUpdater.ViewModels;
using MediaCenter.ImdbUpdater.Views;
using MediaCenter.UI;
using Microsoft.Extensions.DependencyInjection;

namespace MediaCenter.ImdbUpdater
{
  public partial class App : Application
  {
    protected override void OnStartup(StartupEventArgs e)
    {
      base.OnStartup(e);
      ThemeResources.Apply(this);

      var services = new ServiceCollection();
      ConfigureServices(services);

      var provider = services.BuildServiceProvider();
      var window = provider.GetRequiredService<ImdbUpdaterWindow>();
      MainWindow = window;
      window.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
      services.AddSingleton(_ => ImdbUpdaterSettings.Load());
      services.AddTransient<IUnitOfWorkProvider, UnitOfWorkProvider>();
      services.AddTransient<IUtilitiesService, UtilitiesService>();
      services.AddSingleton<IImdbUpdaterBackend, ImdbUpdaterBackend>();
      services.AddTransient<ImdbUpdaterViewModel>();
      services.AddTransient<ImdbUpdaterWindow>();
    }
  }
}
