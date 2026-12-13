using System.Windows;
using MediaCenter.DataAccess.Services;
using MediaCenter.UI;
using MediaCenter.Utilities.ViewModels;
using MediaCenter.Utilities.Views;
using Microsoft.Extensions.DependencyInjection;

namespace MediaCenter.Utilities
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
      var window = provider.GetRequiredService<UtilitiesWindow>();
      MainWindow = window;
      window.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
      services.AddSingleton(_ => UtilitiesSettings.Load());
      services.AddTransient<IUnitOfWorkProvider, UnitOfWorkProvider>();
      services.AddTransient<IUtilitiesService, UtilitiesService>();
      services.AddTransient<UtilitiesViewModel>();
      services.AddTransient<UtilitiesWindow>();
    }
  }
}
