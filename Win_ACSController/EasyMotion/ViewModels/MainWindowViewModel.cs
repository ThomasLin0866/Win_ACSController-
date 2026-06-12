using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using Win_ACSController_472.Adapt;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Service;
using Win_SuperBBase_DLL.Model.SQLite;
using Win_SuperBBase_DLL.ViewModel;

namespace EasyMotion.ViewModels
{
    public class MainWindowViewModel : NotifyObjectBase
    {
        public MainWindowViewModel(IMessenger messenger)
        {
            _Messenger = messenger;

            _AcsApiAdapt = new AcsApiAdapt();
            _BufferControlService = new BufferControlService(_AcsApiAdapt);
            _MotionControlService = new MotionControlService(_AcsApiAdapt);
            _IOControlService = new IOControlService(_AcsApiAdapt);
            _AcsControllerService = new AcsControllerService(_AcsApiAdapt, _BufferControlService, _MotionControlService, _IOControlService, _Messenger);

            InitializeMotionControls();
            InitializeCommands();
        }

        public void InitializeCommands()
        {
            ChangePageCommand = new RelayCommand<string>(_ =>
            {
                if (_ is string flag)
                {
                    switch (flag)
                    {
                        case "Setup": OptionPageIndex = 1; break;
                        case "Motion": OptionPageIndex = 0; break;
                        default: break;
                    }
                }
            });

            ExitCommand = new RelayCommand(() =>
            {
                if (IsConnected)
                {
                    _AcsControllerService.CloseConnection();
                }
                Application.Current.Shutdown();
            });


            ConnectCommand = new RelayCommand(() =>
            {
                bool success = true;
                if (IsConnected)
                {
                    _AcsControllerService.CloseConnection();
                }
                else
                {
                    success = _AcsControllerService.OpenTcpIpConnection(IP, Port);
                    InitializeMotionControls();
                }
                OnPropertyChanged(nameof(IsConnected));
                OnPropertyChanged(nameof(ConnectContent));
            });

            GoCommand = new RelayCommand<string>(_ =>
            {
                if (_ is string flag)
                {
                    switch (flag)
                    {
                        case "RelatePos1":
                            {
                                break;
                            }
                        case "RelatePos2":
                            {
                                break;
                            }
                        case "AbsPos1":
                            {
                                break;
                            }
                        case "AbsPos2":
                            {
                                break;
                            }
                    }
                }
            });

            EnabledAxisCommand = new RelayCommand<AxisSettingItemViewModel>(item =>
            {
                if (item == null) return;

                // 這一版先只更新 UI 設定資料
                // 第二版再把它同步套進 EasyMotionDashboardControlModel / AxisDatas
                item.IsEnabled = !item.IsEnabled;
            });

            ReverseAxisCommand = new RelayCommand<AxisSettingItemViewModel>(item =>
            {
                if (item == null) return;

                item.IsReverse = !item.IsReverse;
            });
        }

        private void InitializeMotionControls()
        {
            //MotionStatus = new ObservableCollection<MotionSettingModel>(MotionSettingDatas.Where(_ => _.Type == "STATUS"));
            //MotionDashboardViewModel = new MotionDashboardControlModel(_Messenger, _AcsControllerService);
            EnabledXYZR.Clear();

            for (int i = 0; i < 10; i++)
            {
                string axisName = string.Empty;
                if (i == 0)
                    axisName = "X";
                else if (i == 1)
                    axisName = "Y";
                else if (i == 2)
                    axisName = "Z";
                else if (i == 3)
                    axisName = "R";
                EnabledXYZR.Add(new AxisSettingItemViewModel
                {
                    Index = i,
                    AxisNo = i,
                    Name = axisName,
                    IsEnabled = false,
                    IsReverse = false
                });
            }
        }

        #region Fields

        private readonly IMessenger _Messenger;
        private bool _Disposed = false;

        private readonly IAcsApiAdapt _AcsApiAdapt;
        private readonly IAcsControllerService _AcsControllerService;
        private readonly BufferControlService _BufferControlService;
        private readonly MotionControlService _MotionControlService;
        private readonly IOControlService _IOControlService;
        private ObservableCollection<MotionSettingModel> _MotionStatus = new ObservableCollection<MotionSettingModel>();
        private ObservableCollection<AxisSettingItemViewModel> _EnabledXYZR = new ObservableCollection<AxisSettingItemViewModel>();

        private int _OptionPageIndex = 0;
        private string _IP = "10.0.0.100";
        private int _Port = 701;

        #endregion

        #region Properties

        public ObservableCollection<AxisSettingItemViewModel> EnabledXYZR
        {
            get => _EnabledXYZR;
            set => SetProperty(ref _EnabledXYZR, value);
        }

        public string IP
        {
            get => _IP;
            set { SetProperty(ref _IP, value); }
        }

        public int Port
        {
            get => _Port;
            set { SetProperty(ref _Port, value); }
        }

        public bool VisMotionPage => OptionPageIndex == 0;
        public bool VisSettingPage => OptionPageIndex == 1;

        public int OptionPageIndex
        {
            get { return _OptionPageIndex; }
            set
            {
                SetProperty(ref _OptionPageIndex, value);
                OnPropertyChanged(nameof(VisMotionPage));
                OnPropertyChanged(nameof(VisSettingPage));
            }
        }

        public bool IsConnected => _AcsControllerService.IsConnected;

        public ObservableCollection<MotionSettingModel> MotionStatus
        {
            get => _MotionStatus;
            set { SetProperty(ref _MotionStatus, value); }
        }

        public string ConnectContent => IsConnected ? "Disconnect" : "Connect";

        #endregion

        #region Commands

        public RelayCommand<string> ChangePageCommand { get; private set; }
        public RelayCommand ExitCommand { get; private set; }
        public RelayCommand<string> GoCommand { get; private set; }
        public RelayCommand ConnectCommand { get; private set; }

        public RelayCommand<AxisSettingItemViewModel> EnabledAxisCommand { get; private set; }
        public RelayCommand<AxisSettingItemViewModel> ReverseAxisCommand { get; private set; }

        #endregion
    }
}
