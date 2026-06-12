using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Threading;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace EasyMotion.ViewModels
{
    public class EasyMotionDashboardControlModel : NotifyObjectBase, IRecipient<AxisData>
    {
        public EasyMotionDashboardControlModel(IMessenger messenger, IAcsControllerService acsControllerService, string ip, int port)
        {
            _Messenger = messenger;
            _Messenger.Register<AxisData>(this);
            _Messenger.Register<MotionTaskCommandMessage>(this, HandleMotionTaskCommandMessage);
            _Messenger.Register<AxisEventData>(this, HandleAxisEventData);

            Initialize();

            _AcsControllerService = acsControllerService;
            _AcsControllerService.InitializeAcsController(_MinAxisNo, _MaxAxisNo);
            _AcsControllerService.ConnectionStatusChanged += (s, e) =>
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

            _AcsControllerService.AcsErrorMessageChanged += errorMsg =>
            {
                _Messenger?.Send($"AcsControllerService 錯誤: {errorMsg}");
            };

            if (IsConnected)
            {
                _monitorTimer.Start();
                SetAxisDataAsDefault();
            }
            else
            {
                _monitorTimer.Stop();
            }
        }
        private void MonitorTimer_Tick(object sender, EventArgs e)
        {
            if (_isPolling || !IsConnected || null == _AcsControllerService) return;

            _isPolling = true;
            try
            {
                foreach (var axis in AxisDatas)
                {
                    // 讀取字典快取只需 0.001ms
                    var data = _AcsControllerService.GetCachedAxisStatus(axis.AxisNo);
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

        public void SetAxisDataAsDefault()
        {
            foreach (var axis in AxisDatas)
            {
                if (Axis.ACSC_NONE != axis.AxisNo)
                {
                    _AcsControllerService.SetAxisVelocity(axis.AxisNo, axis.Velocity, true);
                    _AcsControllerService.SetAxisAcceleration(axis.AxisNo, axis.Acceleration, true);
                    _AcsControllerService.SetAxisDeceleration(axis.AxisNo, axis.Deceleration, true);
                    _AcsControllerService.SetAxisKillDeceleration(axis.AxisNo, axis.Kill_Deceleration, true);
                    _AcsControllerService.SetAxisJerk(axis.AxisNo, axis.Jerk, true);
                    _AcsControllerService.EnableAxis(axis.AxisNo);
                }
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
        }

        private bool IsFocused(Axis axis)
        {
            if (axis == AxisX) return IsFocused_X;
            else if (axis == AxisY) return IsFocused_Y;
            else if (axis == AxisZ) return IsFocused_Z;
            else if (axis == AxisR) return IsFocused_R;
            return false;
        }

        public void Initialize()
        {
            AxisDatas = new ObservableCollection<AxisData>();
            for (int i = 0; i < 10; i++)
            {
                string sectionName = string.Empty;
                MotionAxis motionAxis = MotionAxis.None;
                switch (i)
                {
                    case 0: sectionName = "AxisDataX"; motionAxis = MotionAxis.X; break;
                    case 1: sectionName = "AxisDataY"; motionAxis = MotionAxis.Y; break;
                    case 2: sectionName = "AxisDataZ"; motionAxis = MotionAxis.Z; break;
                    case 3: sectionName = "AxisDataR"; motionAxis = MotionAxis.R; break;
                    case 4: sectionName = "AxisData4"; motionAxis = MotionAxis.None; break;
                    case 5: sectionName = "AxisData5"; motionAxis = MotionAxis.None; break;
                    case 6: sectionName = "AxisData6"; motionAxis = MotionAxis.None; break;
                    case 7: sectionName = "AxisData7"; motionAxis = MotionAxis.None; break;
                    case 8: sectionName = "AxisData8"; motionAxis = MotionAxis.None; break;
                    case 9: sectionName = "AxisData9"; motionAxis = MotionAxis.None; break;
                }
                if (string.IsNullOrEmpty(sectionName)) continue;
                AxisDatas.Add(new AxisData()
                {
                    AxisNo = Axis.ACSC_NONE,
                    Velocity = 100,
                    Acceleration = 100,
                    Deceleration = 100,
                    Kill_Deceleration = 1000,
                    Jerk = 1,
                    MotionAxis = motionAxis,
                    MotionForward = MotionForward.Halt,
                    IsInverse = false
                });
            }
            _MinAxisNo = AxisDatas.Min(a => (int)a.AxisNo);
            _MaxAxisNo = AxisDatas.Max(a => (int)a.AxisNo);

            MotorHomeAxisXBuffer = ProgramBuffer.ACSC_BUFFER_0;
            MotorHomeAxisYBuffer = ProgramBuffer.ACSC_BUFFER_1;
            MotorHomeAxisZBuffer = ProgramBuffer.ACSC_BUFFER_2;
            MotorHomeAxisRBuffer = ProgramBuffer.ACSC_BUFFER_3;

            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
        }

        public double StagePos(string axis)
        {
            switch (axis)
            {
                case "X": return StagePosXValue;
                case "Y": return StagePosYValue;
                case "Z": return StagePosZValue;
                case "R": return StagePosRValue;
                default: return 0.0;
            }
        }

        #region Fields

        private readonly IMessenger _Messenger;
        private readonly IAcsControllerService _AcsControllerService;

        private DispatcherTimer _monitorTimer;
        private bool _isPolling = false;

        private int _MinAxisNo = 0;
        private int _MaxAxisNo = 64;

        private ObservableCollection<AxisData> _AxisDatas = new ObservableCollection<AxisData>();

        private bool _IsFocused_X = false;
        private bool _IsFocused_Y = false;
        private bool _IsFocused_Z = false;
        private bool _IsFocused_R = false;

        private bool _IsMotorEnabledAxisX = false;
        private bool _IsMotorEnabledAxisY = false;
        private bool _IsMotorEnabledAxisZ = false;
        private bool _IsMotorEnabledAxisR = false;

        private double _StagePosXValue = 0.0000;
        private double _StagePosYValue = 0.0000;
        private double _StagePosZValue = 0.0000;
        private double _StagePosRValue = 0.00;

        private string _StagePosX = "0.0000";
        private string _StagePosY = "0.0000";
        private string _StagePosZ = "0.0000";
        private string _StagePosR = "0.00";

        private double _StageSpeed = 10.0;
        private double _StageStep = 1.0;

        private ProgramBuffer _MotorHomeAxisXBuffer = ProgramBuffer.ACSC_NONE;
        private ProgramBuffer _MotorHomeAxisYBuffer = ProgramBuffer.ACSC_NONE;
        private ProgramBuffer _MotorHomeAxisZBuffer = ProgramBuffer.ACSC_NONE;
        private ProgramBuffer _MotorHomeAxisRBuffer = ProgramBuffer.ACSC_NONE;

        private bool[] _isPressed = new bool[16];
        public bool IsFar_Jog { get => _isPressed[0]; set { SetProperty(ref _isPressed[0], value); } }
        public bool IsFar_Step { get => _isPressed[1]; set { SetProperty(ref _isPressed[1], value); } }
        public bool IsNear_Jog { get => _isPressed[2]; set { SetProperty(ref _isPressed[2], value); } }
        public bool IsNear_Step { get => _isPressed[3]; set { SetProperty(ref _isPressed[3], value); } }
        public bool IsUp_Jog { get => _isPressed[4]; set { SetProperty(ref _isPressed[4], value); } }
        public bool IsUp_Step { get => _isPressed[5]; set { SetProperty(ref _isPressed[5], value); } }
        public bool IsDn_Jog { get => _isPressed[6]; set { SetProperty(ref _isPressed[6], value); } }
        public bool IsDn_Step { get => _isPressed[7]; set { SetProperty(ref _isPressed[7], value); } }
        public bool IsRt_Jog { get => _isPressed[8]; set { SetProperty(ref _isPressed[8], value); } }
        public bool IsRt_Step { get => _isPressed[9]; set { SetProperty(ref _isPressed[9], value); } }
        public bool IsLt_Jog { get => _isPressed[10]; set { SetProperty(ref _isPressed[10], value); } }
        public bool IsLt_Step { get => _isPressed[11]; set { SetProperty(ref _isPressed[11], value); } }

        #endregion

        #region Properties

        public ProgramBuffer MotorHomeAxisXBuffer
        {
            get => _MotorHomeAxisXBuffer;
            set { SetProperty(ref _MotorHomeAxisXBuffer, value); }
        }
        public ProgramBuffer MotorHomeAxisYBuffer
        {
            get => _MotorHomeAxisYBuffer;
            set { SetProperty(ref _MotorHomeAxisYBuffer, value); }
        }
        public ProgramBuffer MotorHomeAxisZBuffer
        {
            get => _MotorHomeAxisZBuffer;
            set { SetProperty(ref _MotorHomeAxisZBuffer, value); }
        }
        public ProgramBuffer MotorHomeAxisRBuffer
        {
            get => _MotorHomeAxisRBuffer;
            set { SetProperty(ref _MotorHomeAxisRBuffer, value); }
        }

        public double StageSpeed
        {
            get => _StageSpeed;
            set { SetProperty(ref _StageSpeed, value); }
        }
        public double StageStep
        {
            get => _StageStep;
            set { SetProperty(ref _StageStep, value); }
        }

        public string StagePosX
        {
            get => _StagePosX;
            set
            {
                if (SetProperty(ref _StagePosX, value))
                {
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosXValue = v;
                    }
                }
            }
        }
        public string StagePosY
        {
            get => _StagePosY;
            set
            {
                if (SetProperty(ref _StagePosY, value))
                {
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosYValue = v;
                    }
                }
            }
        }
        public string StagePosZ
        {
            get => _StagePosZ;
            set
            {
                if (SetProperty(ref _StagePosZ, value))
                {
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosZValue = v;
                    }
                }
            }
        }
        public string StagePosR
        {
            get => _StagePosR;
            set
            {
                if (SetProperty(ref _StagePosR, value))
                {
                    if (double.TryParse(value, out var v))
                    {
                        _StagePosRValue = v;
                    }
                }
            }
        }

        public double StagePosXValue => _StagePosXValue;
        public double StagePosYValue => _StagePosYValue;
        public double StagePosZValue => _StagePosZValue;
        public double StagePosRValue => _StagePosRValue;

        public bool IsFocused_X
        {
            get => _IsFocused_X;
            set { SetProperty(ref _IsFocused_X, value); }
        }
        public bool IsFocused_Y
        {
            get => _IsFocused_Y;
            set { SetProperty(ref _IsFocused_Y, value); }
        }
        public bool IsFocused_Z
        {
            get => _IsFocused_Z;
            set { SetProperty(ref _IsFocused_Z, value); }
        }
        public bool IsFocused_R
        {
            get => _IsFocused_R;
            set { SetProperty(ref _IsFocused_R, value); }
        }
        public bool IsMotorEnabledAxisX
        {
            get => _IsMotorEnabledAxisX;
            set { SetProperty(ref _IsMotorEnabledAxisX, value); }
        }
        public bool IsMotorEnabledAxisY
        {
            get => _IsMotorEnabledAxisY;
            set { SetProperty(ref _IsMotorEnabledAxisY, value); }
        }
        public bool IsMotorEnabledAxisZ
        {
            get => _IsMotorEnabledAxisZ;
            set { SetProperty(ref _IsMotorEnabledAxisZ, value); }
        }
        public bool IsMotorEnabledAxisR
        {
            get => _IsMotorEnabledAxisR;
            set { SetProperty(ref _IsMotorEnabledAxisR, value); }
        }

        public bool IsConnected => _AcsControllerService?.IsConnected ?? false;

        public ObservableCollection<AxisData> AxisDatas
        {
            get => _AxisDatas;
            set
            {
                SetProperty(ref _AxisDatas, value);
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

        #endregion

        #region Handles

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
            }
            if (null != CurAxisData)
            {
                if (axisData.MotionForward == MotionForward.Positive)
                {
                    if (axisData.MotionType == MotionTypeEnum.Step)
                    {
                        IsUp_Step = true;
                        if (!CurAxisData.IsEnable) _AcsControllerService.EnableAxis(CurAxisData.AxisNo);
                        _AcsControllerService.MoveToPoint(CurAxisData.AxisNo, StageStep, true);
                    }
                    else if (axisData.MotionType == MotionTypeEnum.Jog)
                    {
                        IsUp_Jog = true;
                        if (!CurAxisData.IsEnable) _AcsControllerService.EnableAxis(CurAxisData.AxisNo);
                        _AcsControllerService.JogAxis(CurAxisData.AxisNo, StageSpeed, true);
                    }
                }
                else if (axisData.MotionForward == MotionForward.Negative)
                {
                    if (axisData.MotionType == MotionTypeEnum.Step)
                    {
                        IsDn_Step = true;
                        if (!CurAxisData.IsEnable) _AcsControllerService.EnableAxis(CurAxisData.AxisNo);
                        _AcsControllerService.MoveToPoint(CurAxisData.AxisNo, -StageStep, true);
                    }
                    else if (axisData.MotionType == MotionTypeEnum.Jog)
                    {
                        IsDn_Jog = true;
                        if (!CurAxisData.IsEnable) _AcsControllerService.EnableAxis(CurAxisData.AxisNo);
                        _AcsControllerService.JogAxis(CurAxisData.AxisNo, -StageSpeed, true);
                    }
                }
                else if (axisData.MotionForward == MotionForward.Halt)
                {
                    if (axisData.MotionType == MotionTypeEnum.Step)
                    {
                    }
                    else if (axisData.MotionType == MotionTypeEnum.Jog)
                    {
                        IsUp_Jog = IsDn_Jog = false;
                        _AcsControllerService.HaltAxis(CurAxisData.AxisNo);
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

            #endregion

            switch (message.Instruction)
            {
                case MotionTaskCommand.Halt:
                    AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis).MotionForward = MotionForward.Halt;
                    _AcsControllerService.HaltAxis(ptrAxis);
                    break;
                case MotionTaskCommand.Jog:
                    axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis);
                    if (motionForward == MotionForward.Positive)
                    {
                        _AcsControllerService.JogAxis(ptrAxis, axisData.Velocity, true);
                    }
                    else if (motionForward == MotionForward.Negative)
                    {
                        _AcsControllerService.JogAxis(ptrAxis, -axisData.Velocity, true);
                    }
                    break;
                case MotionTaskCommand.Relative_Move:
                    axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis);
                    var direct = message.Parameters.ContainsKey("Direction") ? message.Parameters["Direction"] : "Positive";
                    if (motionForward == MotionForward.Positive)
                    {
                        _AcsControllerService.MoveToPoint(ptrAxis, StageStep, true);
                    }
                    else if (motionForward == MotionForward.Negative)
                    {
                        _AcsControllerService.MoveToPoint(ptrAxis, -StageStep, true);
                    }
                    break;
                case MotionTaskCommand.MoveTo_Position:
                    _AcsControllerService.MoveToPoint(ptrAxis, targetPosition, isRelative);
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
                    _AcsControllerService.MoveAxesToPoint(targetAxes.ToArray(), targetPositions.ToArray(), isRelative);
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
                            if (!axisData.IsEnable) _AcsControllerService.EnableAxis(ptrAxis);
                            _AcsControllerService.JogAxis(ptrAxis, axisData.Velocity, true);
                        }
                        else if (motionForward == MotionForward.Negative)
                        {
                            _AcsControllerService.JogAxis(ptrAxis, -axisData.Velocity, true);
                        }
                        break;
                    }
                case MotionTypeEnum.Step:
                    {
                        axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis);
                        if (motionForward == MotionForward.Positive)
                        {
                            if (!axisData.IsEnable) _AcsControllerService.EnableAxis(ptrAxis);
                            _AcsControllerService.MoveToPoint(ptrAxis, StageStep, true);
                        }
                        else if (motionForward == MotionForward.Negative)
                        {
                            if (!axisData.IsEnable) _AcsControllerService.EnableAxis(ptrAxis);
                            _AcsControllerService.MoveToPoint(ptrAxis, -StageStep, true);
                        }
                        break;
                    }
            }
        }

        #endregion
    }
}
