using CommunityToolkit.Mvvm.Messaging;
using EasyMotion.ViewModels;
using System.Windows;

namespace EasyMotion
{
    /// <summary>
    /// MainWindow.xaml 的互動邏輯
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly IMessenger _messenger;

        public MainWindow()
        {
            InitializeComponent();

            _messenger = WeakReferenceMessenger.Default;

            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm)
            {
                ctrlXY.SetMessenger(_messenger);
                ctrlZR.SetMessenger(_messenger);
                ctrlXY.SetAxisDatas(vm.MotionAxisDatas);
                ctrlZR.SetAxisDatas(vm.MotionAxisDatas);
            }
        }
    }
}
