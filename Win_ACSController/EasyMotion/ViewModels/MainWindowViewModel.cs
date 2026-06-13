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
        }

        private void InitializeMotionControls()
        {
            //MotionStatus = new ObservableCollection<MotionSettingModel>(MotionSettingDatas.Where(_ => _.Type == "STATUS"));
            //MotionDashboardViewModel = new MotionDashboardControlModel(_Messenger, _AcsControllerService);
            AxisData.Clear();

            for (int i = 0; i < 10; i++)
            {
                int index = i;

                string axisName = string.Empty;
                if (index == 0)
                    axisName = "X";
                else if (index == 1)
                    axisName = "Y";
                else if (index == 2)
                    axisName = "Z";
                else if (index == 3)
                    axisName = "R";
                AxisData.Add(new AxisSettingItemViewModel
                {
                    Index = index,
                    AxisNo = index,
                    Name = axisName,
                    IsEnabled = false,
                    IsReverse = false,
                    EnableCommand = new RelayCommand(() =>
                    {
                        var item = AxisData[index];

                        if (!IsConnected)
                            return;
                        var axis = GetAxisByNo(item.AxisNo);
                        if (axis == ACS.SPiiPlusNET.Axis.ACSC_NONE)
                            return;
                        if (item.IsEnabled)
                            _MotionControlService.EnableAxis(axis);
                        else
                            _MotionControlService.DisableAxis(axis);
                    }),
                    ReverseCommand = new RelayCommand(() =>
                    {
                        var item = AxisData[index];

                        // TODO: 後續接入 axis reverse 邏輯
                    })
                });
            }
        }

        private ACS.SPiiPlusNET.Axis GetAxisByNo(int axisNo)
        {
            if (axisNo >= 0 && axisNo <= 9)
                return (ACS.SPiiPlusNET.Axis)axisNo;
            return ACS.SPiiPlusNET.Axis.ACSC_NONE;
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
        private ObservableCollection<AxisSettingItemViewModel> _AxisData = new ObservableCollection<AxisSettingItemViewModel>();

        private int _OptionPageIndex = 0;
        private string _IP = "10.0.0.100";
        private int _Port = 701;

        #endregion

        #region Properties

        public ObservableCollection<AxisSettingItemViewModel> AxisData
        {
            get => _AxisData;
            set => SetProperty(ref _AxisData, value);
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
        public RelayCommand HomeAxisAllCommand { get; private set; }

        #endregion
    }
}
