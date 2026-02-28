using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using WpfSqliteSample.Repositories;
using WpfSqliteSample.ViewModels;
using WpfSqliteSample.Views;

namespace WpfSqliteSample;

public partial class App : Application
{
	private readonly ServiceProvider _serviceProvider;

	public App()
	{
		var services = new ServiceCollection();
		services.AddSingleton<IItemRepository, SqliteItemRepository>();
		services.AddTransient<MainViewModel>();
		services.AddTransient<MainWindow>();

		_serviceProvider = services.BuildServiceProvider();
	}

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		_serviceProvider.GetRequiredService<MainWindow>().Show();
	}

	protected override void OnExit(ExitEventArgs e)
	{
		_serviceProvider.Dispose();
		base.OnExit(e);
	}
}

