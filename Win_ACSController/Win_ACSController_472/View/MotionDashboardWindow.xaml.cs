using CommunityToolkit.Mvvm.Messaging;
using System.Windows;
using Win_ACSController_472.ViewModel.ControlModel;

namespace Win_ACSController_472.View
{
    /// <summary>
    /// MotionDashboardWindow.xaml 的互動邏輯
    /// </summary>
    public partial class MotionDashboardWindow : Window
    {
        private IMessenger _Messenger;

        public MotionDashboardWindow(IMessenger messenger = null, MotionDashboardControlModel motionDashboardControlModel = null)
        {
            InitializeComponent();
            _Messenger = messenger ?? WeakReferenceMessenger.Default;
            MotionDashboardControlModel = motionDashboardControlModel ?? new MotionDashboardControlModel(_Messenger);
            this.DataContext = MotionDashboardControlModel;
        }

        public MotionDashboardControlModel MotionDashboardControlModel { get; private set; }
    }
}
