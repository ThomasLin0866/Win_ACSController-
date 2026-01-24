using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection.Emit;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel.ControlModel
{
    public class MotionDashboardVM : NotifyObjectBase, IRecipient<AxisData>
    {
        public override string ModelName { get; set; } = "MotionDashboardVM";
        private readonly IMessenger _Messenger;

        public MotionDashboardVM(IMessenger messenger, AcsControllerService acsControllerService)
        {
            if (null == messenger)
                _Messenger = WeakReferenceMessenger.Default;
            else
                _Messenger = messenger;
            _Messenger.Register<AxisData>(this);
            _Messenger.Register<MotionTaskCommandMessage>(this, HandleMotionTaskCommandMessage);
            _Messenger.Register<AxisEventData>(this, HandleAxisEventData);
            AcsControllerService = acsControllerService;
            AcsControllerService.ConnectionStatusChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(IsConnected));
                if (IsConnected)
                {
                    _monitorTimer.Start();
                    foreach (var axis in AxisDatas)
                    {
                        AcsControllerService.EnableAxis(axis.AxisNo);
                        AcsControllerService.GetCombinedStatus(axis.AxisNo);
                    }
                }
                else
                {
                    _monitorTimer.Stop();
                }
            };

            AcsControllerService.AcsErrorMessageChanged += errorMsg =>
            {
                _Messenger?.Send($"AcsControllerService 錯誤: {errorMsg}");
            };

            Initialize();
            if (IsConnected)
            {
                _monitorTimer.Start();
                SetAxisDataAsDefault();
            }
            else
            {
                _monitorTimer.Stop();
            }

            InitialCommands();
        }

        public MotionDashboardVM(IMessenger messenger)
        {
            if (null == messenger)
                _Messenger = WeakReferenceMessenger.Default;
            else
                _Messenger = messenger;
            _Messenger.Register<AxisData>(this);
            _Messenger.Register<MotionTaskCommandMessage>(this, HandleMotionTaskCommandMessage);
            _Messenger.Register<AxisEventData>(this, HandleAxisEventData);

            AcsControllerService = new AcsControllerService(_Messenger);
            AcsControllerService.ConnectionStatusChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(IsConnected));
                if (IsConnected)
                {
                    _monitorTimer.Start();
                    SetAxisDataAsDefault();
                }
                else
                {
                    _Messenger?.Send($"AcsControllerService 未連線");
                    _monitorTimer.Stop();
                }
            };

            AcsControllerService.AcsErrorMessageChanged += errorMsg =>
            {
                _Messenger?.Send($"AcsControllerService 錯誤: {errorMsg}");
            };

            Initialize();

            if (IsSimulator)
            {
                //AcsControllerService.OpenSimulatorConnection();
                Task.Run(async () =>
                {
                    bool connected = await AcsControllerService.TryReconnectSimulatorAsync(999, 2000);
                    if (!connected)
                    {
                        _Messenger?.Send("ACS 連線失敗，請檢查網路或控制器狀態。");
                    }
                });
            }
            else
            {
                //AcsControllerService.OpenTcpIpConnection(IPAddress, Port);
                Task.Run(async () =>
                {
                    bool connected = await AcsControllerService.TryReconnectTcpIpAsync(IPAddress, Port, 999, 2000);
                    if (!connected)
                    {
                        // 可用 Messenger 通知 UI 連線失敗
                        _Messenger?.Send("ACS 連線失敗，請檢查網路或控制器狀態。");
                    }
                });
            }

            InitialCommands();
        }

        public void SetAxisDataAsDefault()
        {
            foreach (var axis in AxisDatas)
            {
                if (Axis.ACSC_NONE != axis.AxisNo)
                {
                    AcsControllerService.SetAxisVelocity(axis.AxisNo, axis.Velocity, true);
                    AcsControllerService.SetAxisAcceleration(axis.AxisNo, axis.Acceleration, true);
                    AcsControllerService.SetAxisDeceleration(axis.AxisNo, axis.Deceleration, true);
                    AcsControllerService.SetAxisKillDeceleration(axis.AxisNo, axis.Kill_Deceleration, true);
                    AcsControllerService.SetAxisJerk(axis.AxisNo, axis.Jerk, true);
                    AcsControllerService.EnableAxis(axis.AxisNo);
                    AcsControllerService.GetCombinedStatus(axis.AxisNo);
                }
            }
        }

        private DispatcherTimer _monitorTimer;
        private bool _isPolling = false;
        private void MonitorTimer_Tick(object sender, EventArgs e)
        {
            if (_isPolling || !IsConnected || null == AcsControllerService) return;

            _isPolling = true;
            try
            {
                foreach (var axis in AxisDatas)
                {
                    // 讀取字典快取只需 0.001ms
                    var data = AcsControllerService.GetCachedAxisStatus(axis.AxisNo);
                    if (data != null) UpdateAxisInfo(axis, data);
                }
            }
            catch (Exception ex)
            {
                _Messenger?.Send($"ACS MonitorTimer_Tick 錯誤: {ex.Message}");
            }
            finally
            {
                _isPolling = false;
            }
        }

        private async void MonitorTimer_Tick_(object sender, EventArgs e)
        {
            if (!IsConnected || null == AcsControllerService) return;

            try
            {
                foreach (var axis in AxisDatas)
                {
                    if (Axis.ACSC_NONE != axis.AxisNo)
                    {
                        var fPos = await Task.Run(() => AcsControllerService.GetAxisFeedbackPosition(axis.AxisNo));
                        var tmpAxis = await Task.Run(() => AcsControllerService.GetCombinedStatus(axis.AxisNo));
                        if (null == tmpAxis)
                        {
                            return;
                        }
                        axis.SoftwareRightLimit = tmpAxis.SoftwareRightLimit;
                        axis.SoftwareLeftLimit = tmpAxis.SoftwareLeftLimit;
                        axis.RightLimit = tmpAxis.RightLimit;
                        axis.LeftLimit = tmpAxis.LeftLimit;
                        axis.IsMoving = tmpAxis.IsMoving;
                        axis.IsInPosition = tmpAxis.IsInPosition;
                        axis.IsAccelerating = tmpAxis.IsAccelerating;
                        var isEnabled = axis.IsEnable = tmpAxis.IsEnable;
                        if (axis.AxisNo == AxisX && !IsFocused_X)
                        {
                            IsMotorEnabledAxisX = isEnabled;
                            StagePosX = fPos.ToString("F4");
                        }
                        else if (axis.AxisNo == AxisY && !IsFocused_Y)
                        {
                            IsMotorEnabledAxisY = isEnabled;
                            StagePosY = fPos.ToString("F4");
                        }
                        else if (axis.AxisNo == AxisZ && !IsFocused_Z)
                        {
                            IsMotorEnabledAxisZ = isEnabled;
                            StagePosZ = fPos.ToString("F4");
                        }
                        else if (axis.AxisNo == AxisR && !IsFocused_R)
                        {
                            IsMotorEnabledAxisR = isEnabled;
                            StagePosR = fPos.ToString("F2");
                        }
                        else if (axis.AxisNo == AxisT1 && !IsFocused_T1)
                        {
                            IsMotorEnabledAxisT1 = isEnabled;
                            StagePosT1 = fPos.ToString("F3");
                            AxisFunT1Position_P0 = Math.Abs(StagePosT1Value - axis.TargetPosition_0) <= 1;
                            AxisFunT1Position_P1 = Math.Abs(StagePosT1Value - axis.TargetPosition_1) <= 1;
                        }
                        else if (axis.AxisNo == AxisT2 && !IsFocused_T2)
                        {
                            StagePosT2 = fPos.ToString("F3");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _Messenger?.Send($"MonitorTimer_Tick 錯誤: {ex.Message}");
            }
        }

        private void UpdateAxisInfo(AxisData axis, AxisData tmpAxis)
        {
            // 同步屬性
            axis.SoftwareRightLimit = tmpAxis.SoftwareRightLimit;
            axis.SoftwareLeftLimit = tmpAxis.SoftwareLeftLimit;
            axis.RightLimit = tmpAxis.RightLimit;
            axis.LeftLimit = tmpAxis.LeftLimit;
            axis.IsMoving = tmpAxis.IsMoving;
            axis.IsInPosition = tmpAxis.IsInPosition;
            axis.IsAccelerating = tmpAxis.IsAccelerating;
            axis.IsEnable = tmpAxis.IsEnable;

            // 根據不同軸號處理特殊 UI 更新
            // 檢查是否正在輸入 (Focused)，避免 UI 抖動
            if (IsFocused(axis.AxisNo)) return;

            string format = GetFormatForAxis(axis.AxisNo);
            string posString = tmpAxis.FeedbackPosition.ToString(format);

            // 統一更新對應的 ViewModel 屬性 (這裡建議用字典或陣列管理 StagePos 屬性)
            UpdateViewModelPosition(axis.AxisNo, posString, tmpAxis.IsEnable);
        }

        private string GetFormatForAxis(Axis axisNo)
        {
            if (axisNo == AxisX || axisNo == AxisY || axisNo == AxisZ)
            {
                return "F4";
            }
            else if (axisNo == AxisR)
            {
                return "F2";
            }
            else if (axisNo == AxisT1 || axisNo == AxisT2)
            {
                return "F3";
            }
            return "F4"; // 預設格式
        }

        private void UpdateViewModelPosition(Axis axisNo, string posString, bool isEnabled)
        {
            if (axisNo == AxisX)
            {
                IsMotorEnabledAxisX = isEnabled;
                StagePosX = posString;
            }
            else if (axisNo == AxisY)
            {
                IsMotorEnabledAxisY = isEnabled;
                StagePosY = posString;
            }
            else if (axisNo == AxisZ)
            {
                IsMotorEnabledAxisZ = isEnabled;
                StagePosZ = posString;
            }
            else if (axisNo == AxisR)
            {
                IsMotorEnabledAxisR = isEnabled;
                StagePosR = posString;
            }
            else if (axisNo == AxisT1)
            {
                IsMotorEnabledAxisT1 = isEnabled;
                StagePosT1 = posString;
            }
            else if (axisNo == AxisT2)
            {
                IsMotorEnabledAxisT2 = isEnabled;
                StagePosT2 = posString;
            }
        }

        private bool IsFocused(Axis axis)
        {
            if (axis == AxisX) return IsFocused_X;
            else if (axis == AxisY) return IsFocused_Y;
            else if (axis == AxisZ) return IsFocused_Z;
            else if (axis == AxisR) return IsFocused_R;
            else if (axis == AxisT1) return IsFocused_T1;
            else if (axis == AxisT2) return IsFocused_T2;
            return false;
        }

        public void Initialize()
        {
            CIniFile MotionStatusFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files","MotionData.ini"));

            AxisDatas = new ObservableCollection<AxisData>();
            for (int i = 0; i < 6; i++)
            {
                string sectionName = string.Empty;
                MotionAxis motionAxis = MotionAxis.None;
                switch (i)
                {
                    case 0: sectionName = "AxisDataX"; motionAxis = MotionAxis.X; break;
                    case 1: sectionName = "AxisDataY"; motionAxis = MotionAxis.Y; break;
                    case 2: sectionName = "AxisDataZ"; motionAxis = MotionAxis.Z; break;
                    case 3: sectionName = "AxisDataR"; motionAxis = MotionAxis.R; break;
                    case 4: sectionName = "AxisDataT1"; motionAxis = MotionAxis.T1; break;
                    case 5: sectionName = "AxisDataT2"; motionAxis = MotionAxis.T2; break;
                }
                if (string.IsNullOrEmpty(sectionName)) continue;
                if (MotionStatusFile.GetKeyValue(sectionName, "No", "-1") == "-1") continue;
                AxisDatas.Add(new AxisData()
                {
                    AxisNo = (Axis)Enum.Parse(typeof(Axis), MotionStatusFile.GetKeyValue(sectionName, "No", "-1")),
                    Velocity = double.Parse(MotionStatusFile.GetKeyValue(sectionName, "Velocity", "1")),
                    Acceleration = double.Parse(MotionStatusFile.GetKeyValue(sectionName, "Acceleration", "1")),
                    Deceleration = double.Parse(MotionStatusFile.GetKeyValue(sectionName, "Deceleration", "1")),
                    Kill_Deceleration = double.Parse(MotionStatusFile.GetKeyValue(sectionName, "Kill_Deceleration", "1000")),
                    Jerk = double.Parse(MotionStatusFile.GetKeyValue(sectionName, "Jerk", "1")),
                    MotionAxis = motionAxis,
                    MotionForward = MotionForward.Halt,
                    TargetPosition_0 = double.Parse(MotionStatusFile.GetKeyValue(sectionName, "P0", "0.0")),
                    TargetPosition_1 = double.Parse(MotionStatusFile.GetKeyValue(sectionName, "P1", "0.0")),
                    IsInverse = int.Parse(MotionStatusFile.GetKeyValue(sectionName, "IsInverse", "0")) > 0
                });
            }
            IsUseAxisR = AxisR != Axis.ACSC_NONE;
            IsUseAxisT1 = AxisT1 != Axis.ACSC_NONE;
            IsUseAxisT2 = AxisT2 != Axis.ACSC_NONE;

            MotorHomeAxisXBuffer = (ProgramBuffer)Enum.Parse(typeof(ProgramBuffer), MotionStatusFile.GetKeyValue("AxisDataX", "Home_BufferIndex", "-1"));
            MotorHomeAxisYBuffer = (ProgramBuffer)Enum.Parse(typeof(ProgramBuffer), MotionStatusFile.GetKeyValue("AxisDataY", "Home_BufferIndex", "-1"));

            IsSimulator = int.Parse(MotionStatusFile.GetKeyValue("STAGECONTROL", "Simulator", "0")) > 0;
            IPAddress = MotionStatusFile.GetKeyValue("STAGECONTROL", "IPAddress", "10.0.0.100");
            Port = int.Parse(MotionStatusFile.GetKeyValue("STAGECONTROL", "Port", "701"));

            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
        }

        public void InitialCommands()
        {
            AxisEnabledCommand = new RelayCommand(_ =>
            {
                if (_ is string axis)
                {
                    Axis ptrAxis = Axis.ACSC_NONE;
                    switch (axis)
                    {
                        case "X": case "AxisX": ptrAxis = AxisX; break;
                        case "Y": case "AxisY": ptrAxis = AxisY; break;
                        case "Z": case "AxisZ": ptrAxis = AxisZ; break;
                        case "R": case "AxisR": ptrAxis = AxisR; break;
                        case "T1": case "AxisT1": ptrAxis = AxisT1; break;
                        case "T2": case "AxisT2": ptrAxis = AxisT2; break;
                    }
                    if (ptrAxis != Axis.ACSC_NONE)
                    {
                        if (AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis).IsEnable)
                        {
                            AcsControllerService.DisableAxis(ptrAxis);
                        }
                        else
                        {
                            AcsControllerService.EnableAxis(ptrAxis);
                        }
                    }
                }
            });

            AxesEnabledCommand = new RelayCommand(_ =>
            {
                foreach (var axis in AxisDatas)
                {
                    AcsControllerService.EnableAxis(axis.AxisNo);
                }
            });

            AxisHomeCommand = new RelayCommand(_ =>
            {
                if (_ is string axis)
                {
                    AxisData _axis;
                    switch (axis)
                    {
                        case "X": case "AxisX":
                            _axis = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisX);
                            if (_axis.IsBrushlessCommutation)
                            {
                                if (!_axis.IsHoming)
                                {
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "Motion", $"Home", $"{axis} 執行Home動作 - Buffer : {MotorHomeAxisXBuffer}"));
                                    AcsControllerService.RunBufferProgram(MotorHomeAxisXBuffer);
                                }
                                else
                                {
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "Motion", $"Home", $"{axis} 已完成Home動作，不須再次執行"));
                                    return;
                                }
                            }
                            else
                            {
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "Motion", $"Home", $"{axis} BrushlessCommutation 未啟用"));
                            }
                            break;
                        case "Y": case "AxisY":
                            _axis = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisY);
                            if (_axis.IsBrushlessCommutation)
                            {
                                if (!_axis.IsHoming)
                                {
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "Motion", $"Home", $"{axis} 執行Home動作 - Buffer : {MotorHomeAxisYBuffer}"));
                                    AcsControllerService.RunBufferProgram(MotorHomeAxisYBuffer);
                                }
                                else
                                {
                                    _Messenger?.Send(new LogMessage(LogSource.SYS, "Motion", $"Home", $"{axis} 已完成Home動作，不須再次執行"));
                                    return;
                                }
                            }
                            else
                            {
                                _Messenger?.Send(new LogMessage(LogSource.SYS, "Motion", $"Home", $"{axis} BrushlessCommutation 未啟用"));
                            }
                            break;
                    }
                }
            });

            AxisFunMove = new RelayCommand(_ =>
            {
                if (_ is string commParas)
                {
                    string[] paras = commParas.Split(',');
                    if (paras.Length == 2)
                    {
                        AxisData axisData = null;
                        switch (paras[0])
                        {
                            case "X": case "AxisX": axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisX); break;
                            case "Y": case "AxisY": axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisY); break;
                            case "Z": case "AxisZ": axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisZ); break;
                            case "R": case "AxisR": axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisR); break;
                            case "T1": case "AxisT1": axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisT1); break;
                        }
                        if (null != axisData && axisData.AxisNo != Axis.ACSC_NONE)
                        {
                            if (paras[1] == "P0")
                                AxisFunction_MoveToPosition(paras[0], axisData.TargetPosition_0);
                            else if (paras[1] == "P1")
                                AxisFunction_MoveToPosition(paras[0], axisData.TargetPosition_1);
                        }
                    }
                }
            });

            StepChangedCommand = new RelayCommand(_ =>
            {
                if (_ is string commandParameter)
                {
                    string[] sp = commandParameter.Split(',');
                    double stepValue = 1;
                    if (sp.Length == 2)
                    {
                        if (sp[1] == "+") stepValue = 10;
                        else if (sp[1] == "-") stepValue = 0.1;
                        switch (sp[0])
                        {
                            case "Vel":
                                {
                                    StageSpeed = Math.Round(StageSpeed * stepValue, 4);
                                    break;
                                }
                            case "Dist":
                                {
                                    StageStep = Math.Round(StageStep * stepValue, 4);
                                    break;
                                }
                        }
                    }
                }
            });

            AxisHaltCommand = new RelayCommand(_ =>
            {
                AcsControllerService.HaltAllSystemAxes();
            });
        }

        public void AxisFunction_MoveToPosition(string axis, double position)
        {
            Axis ptrAxis = Axis.ACSC_NONE;
            switch (axis)
            {
                case "X": case "AxisX": ptrAxis = AxisX; break;
                case "Y": case "AxisY": ptrAxis = AxisY; break;
                case "Z": case "AxisZ": ptrAxis = AxisZ; break;
                case "R": case "AxisR": ptrAxis = AxisR; break;
                case "T1": case "AxisT1": ptrAxis = AxisT1; break;
                case "T2": case "AxisT2": ptrAxis = AxisT2; break;
            }
            if (ptrAxis != Axis.ACSC_NONE)
            {
                AcsControllerService.HaltAxis(ptrAxis);
                AcsControllerService.MoveToPoint(ptrAxis, position, false);
            }
        }

        public void Connect()
        {
            AcsControllerService.OpenTcpIpConnection(IPAddress, Port);
            if (IsConnected)
            {
                SetAxisDataAsDefault();
            }
        }

        protected new void Dispose(bool disposing)
        {
            if (disposing)
            {
                _Messenger.UnregisterAll(this);
            }
            base.Dispose(disposing);
        }

        private ObservableCollection<AxisData> _AxisDatas = new ObservableCollection<AxisData>();
        public ObservableCollection<AxisData> AxisDatas
        {
            get => _AxisDatas;
            set
            {
                if (_AxisDatas != value)
                {
                    _AxisDatas = value;
                    OnPropertyChanged(nameof(AxisDatas));
                }
            }
        }

        private AcsControllerService _AcsControllerService = null;
        public AcsControllerService AcsControllerService
        {
            get => _AcsControllerService;
            set
            {
                if (_AcsControllerService != value)
                {
                    _AcsControllerService = value;
                    OnPropertyChanged(nameof(AcsControllerService));
                }
            }
        }

        public int AxisCount { get => _AxisDatas.Count; }

        private bool _IsUseAxisR = false;
        public bool IsUseAxisR
        {
            get { return _IsUseAxisR; }
            set { if (_IsUseAxisR != value) { _IsUseAxisR = value; OnPropertyChanged(nameof(IsUseAxisR)); } }
        }

        private bool _IsUseAxisT1 = false;
        private bool _IsUseAxisT2 = false;
        public bool IsUseAxisT1
        {
            get { return _IsUseAxisT1; }
            set { if (_IsUseAxisT1 != value) { _IsUseAxisT1 = value; OnPropertyChanged(nameof(IsUseAxisT1)); } }
        }
        public bool IsUseAxisT2
        {
            get { return _IsUseAxisT2; }
            set { if (_IsUseAxisT2 != value) { _IsUseAxisT2 = value; OnPropertyChanged(nameof(IsUseAxisT2)); } }
        }

        public bool IsConnected
        {
            get => _AcsControllerService.IsConnected;
        }

        private int _Port = 701;
        public int Port
        {
            get => _Port;
            set
            {
                if (_Port != value)
                {
                    _Port = value;
                    OnPropertyChanged(nameof(Port));
                }
            }
        }

        private string _IPAddress = "10.0.0.100";
        public string IPAddress
        {
            get => _IPAddress;
            set
            {
                if (_IPAddress != value)
                {
                    _IPAddress = value;
                    OnPropertyChanged(nameof(IPAddress));
                }
            }
        }

        private bool _IsSimulator = false;
        public bool IsSimulator
        {
            get => _IsSimulator;
            set
            {
                if (_IsSimulator != value)
                {
                    _IsSimulator = value;
                    OnPropertyChanged(nameof(IsSimulator));
                }
            }
        }

        public Axis AxisX
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                if (null != axis)
                    return axis.AxisNo;
                else
                    return Axis.ACSC_NONE;
            }
        }

        public Axis AxisY
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                if (null != axis)
                    return axis.AxisNo;
                else
                    return Axis.ACSC_NONE;
            }
        }

        public Axis AxisZ
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Z);
                if (null != axis)
                    return axis.AxisNo;
                else
                    return Axis.ACSC_NONE;
            }
        }

        public Axis AxisR
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.R);
                if (null != axis)
                    return axis.AxisNo;
                else
                    return Axis.ACSC_NONE;
            }
        }

        public Axis AxisT1
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.T1);
                if (null != axis)
                    return axis.AxisNo;
                else
                    return Axis.ACSC_NONE;
            }
        }

        public Axis AxisT2
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.T2);
                if (null != axis)
                    return axis.AxisNo;
                else
                    return Axis.ACSC_NONE;
            }
        }

        private bool[] _isPressed = new bool[16];
        public bool IsFar_Jog { get => _isPressed[0]; set { _isPressed[0] = value; OnPropertyChanged(nameof(IsFar_Jog)); } }
        public bool IsFar_Step { get => _isPressed[1]; set { _isPressed[1] = value; OnPropertyChanged(nameof(IsFar_Step)); } }
        public bool IsNear_Jog { get => _isPressed[2]; set { _isPressed[2] = value; OnPropertyChanged(nameof(IsNear_Jog)); } }
        public bool IsNear_Step { get => _isPressed[3]; set { _isPressed[3] = value; OnPropertyChanged(nameof(IsNear_Step)); } }
        public bool IsRt_Jog { get => _isPressed[4]; set { _isPressed[4] = value; OnPropertyChanged(nameof(IsRt_Jog)); } }
        public bool IsRt_Step { get => _isPressed[5]; set { _isPressed[5] = value; OnPropertyChanged(nameof(IsRt_Step)); } }
        public bool IsLt_Jog { get => _isPressed[6]; set { _isPressed[6] = value; OnPropertyChanged(nameof(IsLt_Jog)); } }
        public bool IsLt_Step { get => _isPressed[7]; set { _isPressed[7] = value; OnPropertyChanged(nameof(IsLt_Step)); } }
        public bool IsUp_Jog { get => _isPressed[6]; set { _isPressed[6] = value; OnPropertyChanged(nameof(IsUp_Jog)); } }
        public bool IsUp_Step { get => _isPressed[7]; set { _isPressed[7] = value; OnPropertyChanged(nameof(IsUp_Step)); } }
        public bool IsDn_Jog { get => _isPressed[6]; set { _isPressed[6] = value; OnPropertyChanged(nameof(IsDn_Jog)); } }
        public bool IsDn_Step { get => _isPressed[7]; set { _isPressed[7] = value; OnPropertyChanged(nameof(IsDn_Step)); } }

        public void Receive(AxisData axisData)
        {
            AxisData CurAxisData = null;
            switch (axisData.MotionAxis)
            {
                case MotionAxis.X:
                    {
                        CurAxisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisX);
                        break;
                    }
                case MotionAxis.Y:
                    {
                        CurAxisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisY);
                        break;
                    }
                case MotionAxis.Z:
                    {
                        CurAxisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisZ);
                        break;
                    }
                case MotionAxis.R:
                    {
                        CurAxisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisR);
                        break;
                    }
                case MotionAxis.T1:
                    {
                        CurAxisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisT1);
                        break;
                    }
                case MotionAxis.T2:
                    {
                        CurAxisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisT2);
                        break;
                    }
            }
            if (null != CurAxisData)
            {
                if (axisData.MotionForward == MotionForward.Positive)
                {
                    if (axisData.MotionType == MotionTypeEnum.Step)
                    {
                        IsUp_Step = true;
                        //AcsControllerService.MoveToPoint(CurAxisData.AxisNo, CurAxisData.Step_Distance, true);
                        if (!CurAxisData.IsEnable) AcsControllerService.EnableAxis(CurAxisData.AxisNo);
                        AcsControllerService.MoveToPoint(CurAxisData.AxisNo, StageStep, true);
                    }
                    else if (axisData.MotionType == MotionTypeEnum.Jog)
                    {
                        IsUp_Jog = true;
                        //AcsControllerService.JogAxis(CurAxisData.AxisNo, CurAxisData.Velocity, true);
                        if (!CurAxisData.IsEnable) AcsControllerService.EnableAxis(CurAxisData.AxisNo);
                        AcsControllerService.JogAxis(CurAxisData.AxisNo, StageSpeed, true);
                    }
                }
                else if (axisData.MotionForward == MotionForward.Negative)
                {
                    if (axisData.MotionType == MotionTypeEnum.Step)
                    {
                        IsDn_Step = true;
                        //AcsControllerService.MoveToPoint(CurAxisData.AxisNo, -CurAxisData.Step_Distance, true);
                        if (!CurAxisData.IsEnable) AcsControllerService.EnableAxis(CurAxisData.AxisNo);
                        AcsControllerService.MoveToPoint(CurAxisData.AxisNo, -StageStep, true);
                    }
                    else if (axisData.MotionType == MotionTypeEnum.Jog)
                    {
                        IsDn_Jog = true;
                        //AcsControllerService.JogAxis(CurAxisData.AxisNo, -CurAxisData.Velocity, true);
                        if (!CurAxisData.IsEnable) AcsControllerService.EnableAxis(CurAxisData.AxisNo);
                        AcsControllerService.JogAxis(CurAxisData.AxisNo, -StageSpeed, true);
                    }
                }
                else if (axisData.MotionForward == MotionForward.Halt)
                {
                    if (axisData.MotionType == MotionTypeEnum.Step)
                    {
                        //IsUp_Step = IsDn_Step = false;
                        //AcsControllerService.HaltAxis(CurAxisData.AxisNo);
                    }
                    else if (axisData.MotionType == MotionTypeEnum.Jog)
                    {
                        IsUp_Jog = IsDn_Jog = false;
                        AcsControllerService.HaltAxis(CurAxisData.AxisNo);
                    }
                }
            }
        }

        private void HandleMotionTaskCommandMessage(object recipient, MotionTaskCommandMessage message)
        {
            string axis = message.Parameters.ContainsKey("Axis") ? message.Parameters["Axis"] : "";
            Axis ptrAxis = Axis.ACSC_NONE;
            switch (axis)
            {
                case "X": case "AxisX": ptrAxis = AxisX; break;
                case "Y": case "AxisY": ptrAxis = AxisY; break;
                case "Z": case "AxisZ": ptrAxis = AxisZ; break;
                case "R": case "AxisR": ptrAxis = AxisR; break;
                case "T1": case "AxisT1": ptrAxis = AxisT1; break;
                case "T2": case "AxisT2": ptrAxis = AxisT2; break;
            }
            AxisData axisData = null;
            double targetPosition = message.Parameters.ContainsKey("Position") ? double.Parse(message.Parameters["Position"]) : 0.0;
            MotionForward motionForward = message.Parameters.ContainsKey("MotionForward") ? (MotionForward)Enum.Parse(typeof(MotionForward), message.Parameters["MotionForward"]) : MotionForward.None;
            bool isRelative = message.Parameters.ContainsKey("IsRelative") ? bool.Parse(message.Parameters["IsRelative"]) : false;

            #region Axes Data

            ObservableCollection<Axis> targetAxes = new ObservableCollection<Axis>();
            ObservableCollection<double> targetPositions = new ObservableCollection<double>();
            if (message.Parameters.ContainsKey("PositionX"))
            {
                targetAxes.Add(AxisX);
                targetPositions.Add(double.Parse(message.Parameters["PositionX"]));
            }
            if (message.Parameters.ContainsKey("PositionY"))
            {
                targetAxes.Add(AxisY);
                targetPositions.Add(double.Parse(message.Parameters["PositionY"]));
            }
            if (message.Parameters.ContainsKey("PositionZ"))
            {
                targetAxes.Add(AxisZ);
                targetPositions.Add(double.Parse(message.Parameters["PositionZ"]));
            }
            if (message.Parameters.ContainsKey("PositionR"))
            {
                targetAxes.Add(AxisR);
                targetPositions.Add(double.Parse(message.Parameters["PositionR"]));
            }
            if (message.Parameters.ContainsKey("PositionT1"))
            {
                targetAxes.Add(AxisT1);
                targetPositions.Add(double.Parse(message.Parameters["PositionT1"]));
            }
            if (message.Parameters.ContainsKey("PositionT2"))
            {
                targetAxes.Add(AxisT2);
                targetPositions.Add(double.Parse(message.Parameters["PositionT2"]));
            }
            #endregion

            switch (message.Instruction)
            {
                case MotionTaskCommand.Halt:
                    AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis).MotionForward = MotionForward.Halt;
                    AcsControllerService.HaltAxis(ptrAxis);
                    break;
                case MotionTaskCommand.Jog:
                    axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis);
                    if (motionForward == MotionForward.Positive)
                    {
                        AcsControllerService.JogAxis(ptrAxis, axisData.Velocity, true);
                    }
                    else if (motionForward == MotionForward.Negative)
                    {
                        AcsControllerService.JogAxis(ptrAxis, -axisData.Velocity, true);
                    }
                    break;
                case MotionTaskCommand.Relative_Move:
                    axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis);
                    var direct = message.Parameters.ContainsKey("Direction") ? message.Parameters["Direction"] : "Positive";
                    if (motionForward == MotionForward.Positive)
                    {
                        //AcsControllerService.MoveToPoint(ptrAxis, axisData.Step_Distance, true);
                        AcsControllerService.MoveToPoint(ptrAxis, StageStep, true);
                    }
                    else if (motionForward == MotionForward.Negative)
                    {
                        //AcsControllerService.MoveToPoint(ptrAxis, -axisData.Step_Distance, true);
                        AcsControllerService.MoveToPoint(ptrAxis, -StageStep, true);
                    }
                    break;
                case MotionTaskCommand.MoveTo_Position:
                    AcsControllerService.MoveToPoint(ptrAxis, targetPosition, isRelative);
                    break;
                case MotionTaskCommand.MoveTo_Position_Axes:
                    targetAxes = new ObservableCollection<Axis>();
                    targetPositions = new ObservableCollection<double>();
                    if (message.Parameters.ContainsKey("PositionX"))
                    {
                        targetAxes.Add(AxisX);
                        targetPositions.Add(double.Parse(message.Parameters["PositionX"]));
                    }
                    if (message.Parameters.ContainsKey("PositionY"))
                    {
                        targetAxes.Add(AxisY);
                        targetPositions.Add(double.Parse(message.Parameters["PositionY"]));
                    }
                    if (message.Parameters.ContainsKey("PositionZ"))
                    {
                        targetAxes.Add(AxisZ);
                        targetPositions.Add(double.Parse(message.Parameters["PositionZ"]));
                    }
                    if (message.Parameters.ContainsKey("PositionR"))
                    {
                        targetAxes.Add(AxisR);
                        targetPositions.Add(double.Parse(message.Parameters["PositionR"]));
                    }
                    if (message.Parameters.ContainsKey("PositionT1"))
                    {
                        targetAxes.Add(AxisT1);
                        targetPositions.Add(double.Parse(message.Parameters["PositionT1"]));
                    }
                    if (message.Parameters.ContainsKey("PositionT2"))
                    {
                        targetAxes.Add(AxisT2);
                        targetPositions.Add(double.Parse(message.Parameters["PositionT2"]));
                    }
                    AcsControllerService.MoveAxesToPoint(targetAxes.ToArray(), targetPositions.ToArray(), isRelative);
                    break;
            }
        }

        private void HandleAxisEventData(object recipient, AxisEventData axisEventData)
        {
            AxisData axisData = axisEventData._AxisData;
            if (null == axisData) return;
            Axis ptrAxis = Axis.ACSC_NONE;
            switch (axisData.MotionAxis)
            {
                case MotionAxis.X:
                    ptrAxis = AxisX;
                    break;
                case MotionAxis.Y:
                    ptrAxis = AxisY;
                    break;
                case MotionAxis.Z:
                    ptrAxis = AxisZ;
                    break;
                case MotionAxis.R:
                    ptrAxis = AxisR;
                    break;
                case MotionAxis.T1:
                    ptrAxis = AxisT1;
                    break;
                case MotionAxis.T2:
                    ptrAxis = AxisT2;
                    break;
            }
            var motionType = axisData.MotionType;
            MotionForward motionForward = axisData.MotionForward;
            bool isRelative = motionType == MotionTypeEnum.Step;
            switch (motionType)
            {
                case MotionTypeEnum.Jog:
                    {
                        axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis);
                        if (motionForward == MotionForward.Positive)
                        {
                            if(!axisData.IsEnable) AcsControllerService.EnableAxis(ptrAxis);
                            AcsControllerService.JogAxis(ptrAxis, axisData.Velocity, true);
                        }
                        else if (motionForward == MotionForward.Negative)
                        {
                            AcsControllerService.JogAxis(ptrAxis, -axisData.Velocity, true);
                        }
                        break;
                    }
                case MotionTypeEnum.Step:
                    {
                        axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis);
                        if (motionForward == MotionForward.Positive)
                        {
                            if (!axisData.IsEnable) AcsControllerService.EnableAxis(ptrAxis);
                            //AcsControllerService.MoveToPoint(ptrAxis, axisData.Step_Distance, true);
                            AcsControllerService.MoveToPoint(ptrAxis, StageStep, true);
                        }
                        else if (motionForward == MotionForward.Negative)
                        {
                            if (!axisData.IsEnable) AcsControllerService.EnableAxis(ptrAxis);
                            //AcsControllerService.MoveToPoint(ptrAxis, -axisData.Step_Distance, true);
                            AcsControllerService.MoveToPoint(ptrAxis, -StageStep, true);
                        }
                        break;
                    }
            }
        }

        private double _StageSpeed = 10.0;
        public double StageSpeed
        {
            get { return _StageSpeed; }
            set
            {
                if (_StageSpeed != value)
                {
                    _StageSpeed = value;
                    OnPropertyChanged(nameof(StageSpeed));
                }
            }
        }

        private double _StageStep = 1.0;
        public double StageStep
        {
            get { return _StageStep; }
            set
            {
                if (_StageStep != value)
                {
                    _StageStep = value;
                    OnPropertyChanged(nameof(StageStep));
                }
            }
        }

        private bool _FocusOnVelocity = true;
        public bool FocusOnVelocity
        {
            get { return _FocusOnVelocity; }
            set
            {
                if (_FocusOnVelocity != value)
                {
                    _FocusOnVelocity = value;
                    OnPropertyChanged(nameof(FocusOnVelocity));
                }
            }
        }

        private bool _IsFocused_X = false;
        private bool _IsFocused_Y = false;
        private bool _IsFocused_Z = false;
        private bool _IsFocused_R = false;
        private bool _IsFocused_T1 = false;
        private bool _IsFocused_T2 = false;
        public void DisableFocus()
        {
            IsFocused_X = false;
            IsFocused_Y = false;
            IsFocused_Z = false;
            IsFocused_R = false;
            IsFocused_T1 = false;
            IsFocused_T2 = false;
        }
        public void DisableFocus(string axis)
        {
            switch (axis)
            {
                case "X": IsFocused_X = false; break;
                case "Y": IsFocused_Y = false; break;
                case "Z": IsFocused_Z = false; break;
                case "R": IsFocused_R = false; break;
                case "T1": IsFocused_T1 = false; break;
                case "T2": IsFocused_T2 = false; break;
            }
        }
        public void EnableFocus(string axis)
        {
            DisableFocus();
            switch (axis)
            {
                case "X": IsFocused_X = true; break;
                case "Y": IsFocused_Y = true; break;
                case "Z": IsFocused_Z = true; break;
                case "R": IsFocused_R = true; break;
                case "T1": IsFocused_T1 = true; break;
                case "T2": IsFocused_T2 = true; break;
            }
        }

        public bool IsFocused_X
        {
            get => _IsFocused_X;
            set
            {
                if (_IsFocused_X != value)
                {
                    _IsFocused_X = value;
                    OnPropertyChanged(nameof(IsFocused_X));
                }
            }
        }
        public bool IsFocused_Y
        {
            get => _IsFocused_Y;
            set
            {
                if (_IsFocused_Y != value)
                {
                    _IsFocused_Y = value;
                    OnPropertyChanged(nameof(IsFocused_Y));
                }
            }
        }
        public bool IsFocused_Z
        {
            get => _IsFocused_Z;
            set
            {
                if (_IsFocused_Z != value)
                {
                    _IsFocused_Z = value;
                    OnPropertyChanged(nameof(IsFocused_Z));
                }
            }
        }
        public bool IsFocused_R
        {
            get => _IsFocused_R;
            set
            {
                if (_IsFocused_R != value)
                {
                    _IsFocused_R = value;
                    OnPropertyChanged(nameof(IsFocused_R));
                }
            }
        }
        public bool IsFocused_T1
        {
            get => _IsFocused_T1;
            set
            {
                if (_IsFocused_T1 != value)
                {
                    _IsFocused_T1 = value;
                    OnPropertyChanged(nameof(IsFocused_T1));
                }
            }
        }
        public bool IsFocused_T2
        {
            get => _IsFocused_T2;
            set
            {
                if (_IsFocused_T2 != value)
                {
                    _IsFocused_T2 = value;
                    OnPropertyChanged(nameof(IsFocused_T2));
                }
            }
        }

        private string _StagePosX = "0.0000";
        private string _StagePosY = "0.0000";
        private string _StagePosZ = "0.0000";
        private string _StagePosR = "0.00";
        private string _StagePosT1 = "0.000";
        private string _StagePosT2 = "0.000";
        public string StagePosX
        {
            get
            {
                return _StagePosX;
            }
            set
            {
                if (_StagePosX != value)
                {
                    _StagePosX = value;
                    OnPropertyChanged(nameof(StagePosX));
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosXValue = v;
                    }
                }
            }
        }

        public string StagePosY
        {
            get
            {
                return _StagePosY;
            }
            set
            {
                if (_StagePosY != value)
                {
                    _StagePosY = value;
                    OnPropertyChanged(nameof(StagePosY));
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosYValue = v;
                    }
                }
            }
        }

        public string StagePosZ
        {
            get
            {
                return _StagePosZ;
            }
            set
            {
                if (_StagePosZ != value)
                {
                    _StagePosZ = value;
                    OnPropertyChanged(nameof(StagePosZ));
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosZValue = v;
                    }
                }
            }
        }

        public string StagePosR
        {
            get
            {
                return _StagePosR;
            }
            set
            {
                if (_StagePosR != value)
                {
                    _StagePosR = value;
                    OnPropertyChanged(nameof(StagePosR));
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosRValue = v;
                    }
                }
            }
        }

        public string StagePosT1
        {
            get
            {
                return _StagePosT1;
            }
            set
            {
                if (_StagePosT1 != value)
                {
                    _StagePosT1 = value;
                    OnPropertyChanged(nameof(StagePosT1));
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosT1Value = v;
                    }
                }
            }
        }

        public string StagePosT2
        {
            get
            {
                return _StagePosT2;
            }
            set
            {
                if (_StagePosT2 != value)
                {
                    _StagePosT2 = value;
                    OnPropertyChanged(nameof(StagePosT2)); 
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosT2Value = v;
                    }
                }
            }
        }

        private double _StagePosXValue = 0.0000;
        private double _StagePosYValue = 0.0000;
        private double _StagePosZValue = 0.0000;
        private double _StagePosRValue = 0.00;
        private double _StagePosT1Value = 0.000;
        private double _StagePosT2Value = 0.000;
        public double StagePosXValue => _StagePosXValue;
        public double StagePosYValue => _StagePosYValue;
        public double StagePosZValue => _StagePosZValue;
        public double StagePosRValue => _StagePosRValue;
        public double StagePosT1Value => _StagePosT1Value;
        public double StagePosT2Value => _StagePosT2Value;

        public double StagePos(string axis)
        {
            switch (axis)
            {
                case "X": return StagePosXValue;
                case "Y": return StagePosYValue;
                case "Z": return StagePosZValue;
                case "R": return StagePosRValue;
                case "T1": return StagePosT1Value;
                case "T2": return StagePosT2Value;
                default: return 0.0;
            }
        }

        private bool _IsMotorEnabledAxisX = false;
        private bool _IsMotorEnabledAxisY = false;
        private bool _IsMotorEnabledAxisZ = false;
        private bool _IsMotorEnabledAxisR = false;
        private bool _IsMotorEnabledAxisT1 = false;
        private bool _IsMotorEnabledAxisT2 = false;
        public bool IsMotorEnabledAxisX
        {
            get => _IsMotorEnabledAxisX;
            //{
            //    var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
            //    if (null != axis)
            //        return axis.IsEnable;
            //    else
            //        return false;
            //}
            set
            {
                if (_IsMotorEnabledAxisX != value)
                {
                    _IsMotorEnabledAxisX = value;
                    OnPropertyChanged(nameof(IsMotorEnabledAxisX));
                }
            }
        }
        public bool IsMotorEnabledAxisY
        {
            get => _IsMotorEnabledAxisY;
            set
            {
                if (_IsMotorEnabledAxisY != value)
                {
                    _IsMotorEnabledAxisY = value;
                    OnPropertyChanged(nameof(IsMotorEnabledAxisY));
                }
            }
        }
        public bool IsMotorEnabledAxisZ
        {
            get => _IsMotorEnabledAxisZ;
            set
            {
                if (_IsMotorEnabledAxisZ != value)
                {
                    _IsMotorEnabledAxisZ = value;
                    OnPropertyChanged(nameof(IsMotorEnabledAxisZ));
                }
            }
        }
        public bool IsMotorEnabledAxisR
        {
            get => _IsMotorEnabledAxisR;
            set
            {
                if (_IsMotorEnabledAxisR != value)
                {
                    _IsMotorEnabledAxisR = value;
                    OnPropertyChanged(nameof(IsMotorEnabledAxisR));
                }
            }
        }
        public bool IsMotorEnabledAxisT1
        {
            get => _IsMotorEnabledAxisT1;
            set
            {
                if (_IsMotorEnabledAxisT1 != value)
                {
                    _IsMotorEnabledAxisT1 = value;
                    OnPropertyChanged(nameof(IsMotorEnabledAxisT1));
                }
            }
        }
        public bool IsMotorEnabledAxisT2
        {
            get => _IsMotorEnabledAxisT2;
            set
            {
                if (_IsMotorEnabledAxisT2 != value)
                {
                    _IsMotorEnabledAxisT2 = value;
                    OnPropertyChanged(nameof(IsMotorEnabledAxisT2));
                }
            }
        }

        private ProgramBuffer _MotorHomeAxisXBuffer = ProgramBuffer.ACSC_NONE;
        private ProgramBuffer _MotorHomeAxisYBuffer = ProgramBuffer.ACSC_NONE;
        public ProgramBuffer MotorHomeAxisXBuffer
        {
            get => _MotorHomeAxisXBuffer;
            set
            {
                if (_MotorHomeAxisXBuffer != value)
                {
                    _MotorHomeAxisXBuffer = value;
                    OnPropertyChanged(nameof(MotorHomeAxisXBuffer));
                    OnPropertyChanged(nameof(IsMotorHomingAxisX));
                }
            }
        }
        public ProgramBuffer MotorHomeAxisYBuffer
        {
            get => _MotorHomeAxisYBuffer;
            set
            {
                if (_MotorHomeAxisYBuffer != value)
                {
                    _MotorHomeAxisYBuffer = value;
                    OnPropertyChanged(nameof(MotorHomeAxisYBuffer));
                    OnPropertyChanged(nameof(IsMotorHomingAxisY));
                }
            }
        }

        public bool IsMotorHomingAxisX
        {
            get
            {
                if (AxisX != Axis.ACSC_NONE && _MotorHomeAxisXBuffer != ProgramBuffer.ACSC_NONE)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }
        public bool IsMotorHomingAxisY
        {
            get
            {
                if (AxisY != Axis.ACSC_NONE && _MotorHomeAxisYBuffer != ProgramBuffer.ACSC_NONE)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }

        private bool _AxisFunT1Position_P0 = false;
        public bool AxisFunT1Position_P0
        {
            get => _AxisFunT1Position_P0;
            set
            {
                if (value != _AxisFunT1Position_P0) 
                {
                    _AxisFunT1Position_P0 = value;
                    OnPropertyChanged(nameof(AxisFunT1Position_P0));
                }
            }
        }

        private bool _AxisFunT1Position_P1 = false;
        public bool AxisFunT1Position_P1
        {
            get => _AxisFunT1Position_P1;
            set
            {
                if (value != _AxisFunT1Position_P1)
                {
                    _AxisFunT1Position_P1 = value;
                    OnPropertyChanged(nameof(AxisFunT1Position_P1));
                }
            }
        }

        public RelayCommand AxisEnabledCommand { get; private set; }
        public RelayCommand AxesEnabledCommand { get; private set; }

        public RelayCommand AxisHomeCommand { get; private set; }

        public RelayCommand AxisFunMove { get; private set; }

        public RelayCommand AxisHaltCommand { get; private set; }

        public RelayCommand StepChangedCommand { get; private set; }

        }
}
