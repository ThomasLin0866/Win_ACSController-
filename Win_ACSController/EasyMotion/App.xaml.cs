using CommunityToolkit.Mvvm.Messaging;
using EasyMotion.Services;
using EasyMotion.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using Win_ACSController_472.Adapt;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Service;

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

            ConfigureServices(services);

            _serviceProvider = services.BuildServiceProvider();

            MainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow.Show();
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<IMessenger>(_ => WeakReferenceMessenger.Default);

            services.AddSingleton<IAcsApiAdapt, AcsApiAdapt>();
            services.AddSingleton<IBufferControlService, BufferControlService>();
            services.AddSingleton<IMotionControlService, MotionControlService>();
            services.AddSingleton<IIOControlService, IOControlService>();
            services.AddSingleton<IEasyMotionService, EasyMotionService>();

            services.AddSingleton<EasyMotionSettingsService>();

            services.AddSingleton<MainWindowViewModel>();
            services.AddSingleton<MainWindow>();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_serviceProvider != null)
            {
                _serviceProvider.Dispose();
            }

            base.OnExit(e);
        }
    }
}
