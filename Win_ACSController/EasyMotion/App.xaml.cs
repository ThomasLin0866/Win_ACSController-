using CommunityToolkit.Mvvm.Messaging;
using EasyMotion.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace EasyMotion
{
    /// <summary>
    /// App.xaml 的互動邏輯
    /// </summary>
    public partial class App : Application
    {
        private ServiceProvider _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();
            services.AddSingleton<IMessenger>(_ => WeakReferenceMessenger.Default);
            services.AddTransient<MainWindowViewModel>();
            _serviceProvider = services.BuildServiceProvider();

            var vm = _serviceProvider.GetRequiredService<MainWindowViewModel>();
            var shell = new MainWindow
            {
                DataContext = vm
            };

            MainWindow = shell;
            shell.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _serviceProvider.Dispose();
            base.OnExit(e);
        }
    }
}
