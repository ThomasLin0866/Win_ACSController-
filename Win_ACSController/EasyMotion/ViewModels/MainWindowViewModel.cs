using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EasyMotion.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace EasyMotion.ViewModels
{
    public class MainWindowViewModel : NotifyObjectBase, IRecipient<AxisData>
    {
        public MainWindowViewModel(IMessenger messenger)
        {
            _Messenger = messenger;
            _Messenger.Register<AxisData>(this);

            _easyMotionService = new EasyMotionService();
            _easyMotionService.AxisStatesUpdated += OnAxisStatesUpdated;
            _easyMotionService.ConnectionStateChanged += OnConnectionStateChanged;
            _easyMotionService.ErrorOccurred += OnErrorOccurred;
            _easyMotionService.BufferStatesUpdated += OnBufferStatesUpdated;

            InitializeMotionControls();
            InitializeCommands();
        }

        public void InitializeCommands()
        {
            ChangePageCommand = new RelayCommand<string>(flag =>
            {
                if (string.IsNullOrWhiteSpace(flag))
                    return;

                switch (flag)
                {
                    case "Setup":
                        OptionPageIndex = 1;
                        break;
                    case "Motion":
                        OptionPageIndex = 0;
                        break;
                }
            });

            GoCommand = new RelayCommand<string>(flag =>
            {
                if (string.IsNullOrWhiteSpace(flag) || !_easyMotionService.IsConnected)
                    return;

                switch (flag)
                {
                    case "RelatePos1":
                        _easyMotionService.MoveRelative(GetAxisByPanelIndex(0), RelatePos1_0);
                        _easyMotionService.MoveRelative(GetAxisByPanelIndex(1), RelatePos1_1);
                        _easyMotionService.MoveRelative(GetAxisByPanelIndex(2), RelatePos1_2);
                        _easyMotionService.MoveRelative(GetAxisByPanelIndex(3), RelatePos1_3);
                        break;

                    case "RelatePos2":
                        _easyMotionService.MoveRelative(GetAxisByPanelIndex(0), RelatePos2_0);
                        _easyMotionService.MoveRelative(GetAxisByPanelIndex(1), RelatePos2_1);
                        _easyMotionService.MoveRelative(GetAxisByPanelIndex(2), RelatePos2_2);
                        _easyMotionService.MoveRelative(GetAxisByPanelIndex(3), RelatePos2_3);
                        break;

                    case "AbsPos1":
                        _easyMotionService.MoveAbsolute(GetAxisByPanelIndex(0), AbsPos1_0);
                        _easyMotionService.MoveAbsolute(GetAxisByPanelIndex(1), AbsPos1_1);
                        _easyMotionService.MoveAbsolute(GetAxisByPanelIndex(2), AbsPos1_2);
                        _easyMotionService.MoveAbsolute(GetAxisByPanelIndex(3), AbsPos1_3);
                        break;

                    case "AbsPos2":
                        _easyMotionService.MoveAbsolute(GetAxisByPanelIndex(0), AbsPos2_0);
                        _easyMotionService.MoveAbsolute(GetAxisByPanelIndex(1), AbsPos2_1);
                        _easyMotionService.MoveAbsolute(GetAxisByPanelIndex(2), AbsPos2_2);
                        _easyMotionService.MoveAbsolute(GetAxisByPanelIndex(3), AbsPos2_3);
                        break;
                }
            });

            ExitCommand = new RelayCommand(() =>
            {
                if (IsConnected)
                {
                    _easyMotionService.Disconnect();
                }
                Application.Current.Shutdown();
            });


            ConnectCommand = new RelayCommand(() =>
            {
                bool success = true;
                if (IsConnected)
                {
                    _easyMotionService.Disconnect();
                }
                else
                {
                    success = _easyMotionService.Connect(IP, Port);
                    InitializeMotionControls();
                }
                OnPropertyChanged(nameof(IsConnected));
                OnPropertyChanged(nameof(ConnectContent));
            });

            StopCommand = new RelayCommand(() =>
            {
                if (!IsConnected)
                    return;
                _easyMotionService.HaltAll();
            });

            HomeAllCommand = new RelayCommand(() =>
            {
                _Messenger?.Send("HomeAll 尚未實作");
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
                    EnabledAxisCommand = new RelayCommand(() =>
                    {
                        var item = AxisData[index];
                        if (item == null)
                            return;

                        bool targetEnabled = item.IsEnabled;

                        try
                        {
                            if (!IsConnected)
                                throw new InvalidOperationException("ACS 尚未連線。");

                            var axis = GetAxisByNo(item.AxisNo);
                            if (axis == Axis.ACSC_NONE)
                                throw new InvalidOperationException($"AxisNo {item.AxisNo} 無對應有效軸。");

                            if (targetEnabled)
                                _easyMotionService.EnableAxis(axis);
                            else
                                _easyMotionService.DisableAxis(axis);

                            item.IsEnabled = targetEnabled;
                        }
                        catch (Exception ex)
                        {
                            item.IsEnabled = !targetEnabled;
                            _Messenger?.Send($"Axis {item.AxisNo} Enable/Disable 失敗: {ex.Message}");
                        }
                    }),
                    ReverseCommand = new RelayCommand(() =>
                    {
                        var item = AxisData[index];
                        if (item == null || !IsConnected)
                            return;

                        // TODO: 後續接入 axis reverse 邏輯
                    }),
                    RunBufferCommand = new RelayCommand(() =>
                    {
                        var item = AxisData[index];
                        if (item == null || !IsConnected)
                            return;

                        bool targetProgramBufferRunning = item.IsProgramBufferRunning;

                        try
                        {
                            if (!IsConnected)
                                throw new InvalidOperationException("ACS 尚未連線。");

                            var bufferNo = (ProgramBuffer)item.AxisNo;
                            var state = _easyMotionService.GetProgramState(bufferNo);

                            bool isRunning =
                            (((int)state & (int)ProgramStates.ACSC_PST_RUN) != 0) ||
                            (((int)state & (int)ProgramStates.ACSC_PST_SUSPEND) != 0);

                            if (isRunning)
                                _easyMotionService.StopBufferProgram(bufferNo);
                            else
                                _easyMotionService.RunBufferProgram(bufferNo);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send($"RunBufferCommand failed: {ex.Message}");
                        }
                    })
                });
            }

            MotionAxisDatas = new ObservableCollection<AxisData>
            {
                new AxisData { MotionAxis = MotionAxis.X, MotionForward = MotionForward.Halt, IsInverse = false },
                new AxisData { MotionAxis = MotionAxis.Y, MotionForward = MotionForward.Halt, IsInverse = false },
                new AxisData { MotionAxis = MotionAxis.Z, MotionForward = MotionForward.Halt, IsInverse = false },
                new AxisData { MotionAxis = MotionAxis.R, MotionForward = MotionForward.Halt, IsInverse = false },
            };
        }

        #region Event Handlers

        public void Receive(AxisData axisData)
        {
            if (axisData == null)
                return;

            var axis = MapMotionAxis(axisData.MotionAxis);
            if (axis == Axis.ACSC_NONE)
                return;

            if (axisData.MotionForward == MotionForward.Halt)
            {
                _easyMotionService.HaltAxis(axis);
                return;
            }

            if (axisData.MotionType == MotionTypeEnum.Jog)
            {
                double vel = 0;
                if (axisData.MotionAxis == MotionAxis.X || axisData.MotionAxis == MotionAxis.Y)
                    vel = Vel01;
                else if (axisData.MotionAxis == MotionAxis.Z || axisData.MotionAxis == MotionAxis.R)
                    vel = Vel23;
                if (axisData.MotionForward == MotionForward.Positive)
                    _easyMotionService.JogPositive(axis, vel);
                else if (axisData.MotionForward == MotionForward.Negative)
                    _easyMotionService.JogNegative(axis, vel);
            }
            else if (axisData.MotionType == MotionTypeEnum.Step)
            {
                double step = 0;
                if (axisData.MotionAxis == MotionAxis.X || axisData.MotionAxis == MotionAxis.Y)
                    step = Step01;
                else if (axisData.MotionAxis == MotionAxis.Z || axisData.MotionAxis == MotionAxis.R)
                    step = Step23;
                if (axisData.MotionForward == MotionForward.Positive)
                    _easyMotionService.MoveRelative(axis, step);
                else if (axisData.MotionForward == MotionForward.Negative)
                    _easyMotionService.MoveRelative(axis, -step);
            }
        }

        private void OnAxisStatesUpdated(IReadOnlyList<EasyMotion.Models.EasyAxisState> states)
        {
            if (states == null) return;

            Application.Current?.Dispatcher.Invoke(() =>
            {
                foreach (var state in states)
                {
                    if (state.AxisNo == Axis.ACSC_AXIS_0)
                    {
                        AxisPos0 = state.FeedbackPosition.ToString("F4");
                        UpdateAxisEnabled(0, state.IsEnabled);
                    }
                    else if (state.AxisNo == Axis.ACSC_AXIS_1)
                    {
                        AxisPos1 = state.FeedbackPosition.ToString("F4");
                        UpdateAxisEnabled(1, state.IsEnabled);
                    }
                    else if (state.AxisNo == Axis.ACSC_AXIS_2)
                    {
                        AxisPos2 = state.FeedbackPosition.ToString("F4");
                        UpdateAxisEnabled(2, state.IsEnabled);
                    }
                    else if (state.AxisNo == Axis.ACSC_AXIS_3)
                    {
                        AxisPos3 = state.FeedbackPosition.ToString("F4");
                        UpdateAxisEnabled(3, state.IsEnabled);
                    }
                }
            });
        }

        private void UpdateAxisEnabled(int axisNo, bool enabled)
        {
            var item = AxisData.FirstOrDefault(a => a.AxisNo == axisNo);
            if (item != null)
                item.IsEnabled = enabled;
        }

        private void OnConnectionStateChanged(bool connected)
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                OnPropertyChanged(nameof(IsConnected));
                OnPropertyChanged(nameof(ConnectContent));
            });
        }

        private void OnErrorOccurred(string message)
        {
            _Messenger?.Send(message);
        }

        private void OnBufferStatesUpdated(IReadOnlyDictionary<int, ProgramStates> states)
        {
            if (states == null) return;

            Application.Current?.Dispatcher.Invoke(() =>
            {
                foreach (var axis in AxisData)
                {
                    UpdateBufferRunningState(axis, axis.Index, states);
                }
            });
        }

        private void UpdateBufferRunningState(
            AxisSettingItemViewModel axis,
            int bufferIndex,
            IReadOnlyDictionary<int, ProgramStates> states)
        {
            if (!states.TryGetValue(bufferIndex, out var state))
                return;

            bool isRunning =
                (((int)state & (int)ProgramStates.ACSC_PST_RUN) != 0) ||
                (((int)state & (int)ProgramStates.ACSC_PST_SUSPEND) != 0);
            axis.IsProgramBufferRunning = isRunning;
        }

        #endregion

        #region Fields

        private readonly IMessenger _Messenger;
        private readonly IEasyMotionService _easyMotionService;
        private ObservableCollection<AxisSettingItemViewModel> _AxisData = new ObservableCollection<AxisSettingItemViewModel>();

        private int _OptionPageIndex = 0;
        private string _IP = "10.0.0.100";
        private int _Port = 701;

        private ObservableCollection<AxisData> _MotionAxisDatas = new ObservableCollection<AxisData>();

        private int _Panel0 = 0;
        private int _Panel1 = 1;
        private int _Panel2 = 2;
        private int _Panel3 = 3;

        private double _CurrVel = 10.0;
        private double _Step01 = 10.0;
        private double _Step23 = 10.0;
        private double _Vel01 = 10.0;
        private double _Vel23 = 10.0;

        private string _AxisPos0 = "0.0000";
        private string _AxisPos1 = "0.0000";
        private string _AxisPos2 = "0.0000";
        private string _AxisPos3 = "0.0000";

        private double _RelatePos1_0 = 0;
        private double _RelatePos1_1 = 0;
        private double _RelatePos1_2 = 0;
        private double _RelatePos1_3 = 0;

        private double _RelatePos2_0 = 0;
        private double _RelatePos2_1 = 0;
        private double _RelatePos2_2 = 0;
        private double _RelatePos2_3 = 0;

        private double _AbsPos1_0 = 0;
        private double _AbsPos1_1 = 0;
        private double _AbsPos1_2 = 0;
        private double _AbsPos1_3 = 0;

        private double _AbsPos2_0 = 0;
        private double _AbsPos2_1 = 0;
        private double _AbsPos2_2 = 0;
        private double _AbsPos2_3 = 0;

        private string _SettingNote = string.Empty;

        #endregion

        #region Properties

        public string SettingNote { get => _SettingNote; set => SetProperty(ref _SettingNote, value); }

        public double CurrVel { get => _CurrVel; set => SetProperty(ref _CurrVel, value); }

        public double Step01 { get => _Step01; set => SetProperty(ref _Step01, value); }
        public double Step23 { get => _Step23; set => SetProperty(ref _Step23, value); }
        public double Vel01 { get => _Vel01; set => SetProperty(ref _Vel01, value); }
        public double Vel23 { get => _Vel23; set => SetProperty(ref _Vel23, value); }

        public double RelatePos1_0 { get => _RelatePos1_0; set => SetProperty(ref _RelatePos1_0, value); }
        public double RelatePos1_1 { get => _RelatePos1_1; set => SetProperty(ref _RelatePos1_1, value); }
        public double RelatePos1_2 { get => _RelatePos1_2; set => SetProperty(ref _RelatePos1_2, value); }
        public double RelatePos1_3 { get => _RelatePos1_3; set => SetProperty(ref _RelatePos1_3, value); }

        public double RelatePos2_0 { get => _RelatePos2_0; set => SetProperty(ref _RelatePos2_0, value); }
        public double RelatePos2_1 { get => _RelatePos2_1; set => SetProperty(ref _RelatePos2_1, value); }
        public double RelatePos2_2 { get => _RelatePos2_2; set => SetProperty(ref _RelatePos2_2, value); }
        public double RelatePos2_3 { get => _RelatePos2_3; set => SetProperty(ref _RelatePos2_3, value); }

        public double AbsPos1_0 { get => _AbsPos1_0; set => SetProperty(ref _AbsPos1_0, value); }
        public double AbsPos1_1 { get => _AbsPos1_1; set => SetProperty(ref _AbsPos1_1, value); }
        public double AbsPos1_2 { get => _AbsPos1_2; set => SetProperty(ref _AbsPos1_2, value); }
        public double AbsPos1_3 { get => _AbsPos1_3; set => SetProperty(ref _AbsPos1_3, value); }

        public double AbsPos2_0 { get => _AbsPos2_0; set => SetProperty(ref _AbsPos2_0, value); }
        public double AbsPos2_1 { get => _AbsPos2_1; set => SetProperty(ref _AbsPos2_1, value); }
        public double AbsPos2_2 { get => _AbsPos2_2; set => SetProperty(ref _AbsPos2_2, value); }
        public double AbsPos2_3 { get => _AbsPos2_3; set => SetProperty(ref _AbsPos2_3, value); }

        public string AxisName0 => "X";
        public string AxisName1 => "Y";
        public string AxisName2 => "Z";
        public string AxisName3 => "R";

        public string AxisPos0 { get => _AxisPos0; set => SetProperty(ref _AxisPos0, value); }
        public string AxisPos1 { get => _AxisPos1; set => SetProperty(ref _AxisPos1, value); }
        public string AxisPos2 { get => _AxisPos2; set => SetProperty(ref _AxisPos2, value); }
        public string AxisPos3 { get => _AxisPos3; set => SetProperty(ref _AxisPos3, value); }

        public int Panel0
        {
            get => _Panel0;
            set => SetProperty(ref _Panel0, value);
        }
        public int Panel1
        {
            get => _Panel1;
            set => SetProperty(ref _Panel1, value);
        }
        public int Panel2
        {
            get => _Panel2;
            set => SetProperty(ref _Panel2, value);
        }
        public int Panel3
        {
            get => _Panel3;
            set => SetProperty(ref _Panel3, value);
        }

        public ObservableCollection<AxisData> MotionAxisDatas
        {
            get => _MotionAxisDatas;
            set => SetProperty(ref _MotionAxisDatas, value);
        }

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

        public bool IsConnected => _easyMotionService != null && _easyMotionService.IsConnected;

        public string ConnectContent => IsConnected ? "Disconnect" : "Connect";

        #endregion

        #region Commands

        public RelayCommand<string> ChangePageCommand { get; private set; }
        public RelayCommand ExitCommand { get; private set; }
        public RelayCommand<string> GoCommand { get; private set; }
        public RelayCommand StopCommand { get; private set; }
        public RelayCommand ConnectCommand { get; private set; }
        public RelayCommand HomeAllCommand { get; private set; }

        #endregion

        #region Helpers

        private Axis MapMotionAxis(MotionAxis motionAxis)
        {
            switch (motionAxis)
            {
                case MotionAxis.X: return Axis.ACSC_AXIS_0;
                case MotionAxis.Y: return Axis.ACSC_AXIS_1;
                case MotionAxis.Z: return Axis.ACSC_AXIS_2;
                case MotionAxis.R: return Axis.ACSC_AXIS_3;
                default: return Axis.ACSC_NONE;
            }
        }

        private Axis GetAxisByNo(int axisNo)
        {
            switch (axisNo)
            {
                case 0: return Axis.ACSC_AXIS_0;
                case 1: return Axis.ACSC_AXIS_1;
                case 2: return Axis.ACSC_AXIS_2;
                case 3: return Axis.ACSC_AXIS_3;
                case 4: return Axis.ACSC_AXIS_4;
                case 5: return Axis.ACSC_AXIS_5;
                case 6: return Axis.ACSC_AXIS_6;
                case 7: return Axis.ACSC_AXIS_7;
                case 8: return Axis.ACSC_AXIS_8;
                case 9: return Axis.ACSC_AXIS_9;
                default: return Axis.ACSC_NONE;
            }
        }

        private Axis GetAxisByPanelIndex(int index)
        {
            switch (index)
            {
                case 0: return Axis.ACSC_AXIS_0; // X
                case 1: return Axis.ACSC_AXIS_1; // Y
                case 2: return Axis.ACSC_AXIS_2; // Z
                case 3: return Axis.ACSC_AXIS_3; // R
                default: return Axis.ACSC_NONE;
            }
        }

        #endregion
    }
}
