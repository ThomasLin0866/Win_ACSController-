using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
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
                    }
                }
                else
                {
                    _monitorTimer.Stop();
                }
            };
            Initialize();
            if (IsConnected)
            {
                _monitorTimer.Start();
                foreach (var axis in AxisDatas)
                {
                    AcsControllerService.EnableAxis(axis.AxisNo);
                }
            }
            else
            {
                _monitorTimer.Stop();
            }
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
                    foreach (var axis in AxisDatas)
                    {
                        AcsControllerService.EnableAxis(axis.AxisNo);
                    }
                }
                else
                {
                    _monitorTimer.Stop();
                }
            };
            Initialize();
            if(IsSimulator)
                AcsControllerService.OpenSimulatorConnection();
            else
                AcsControllerService.OpenTcpIpConnection(IPAddress, Port);
        }

        private DispatcherTimer _monitorTimer;
        private async void MonitorTimer_Tick(object sender, EventArgs e)
        {
            if (!IsConnected) return;

            try
            {
                var posX = await Task.Run(() => AcsControllerService.GetAxisFeedbackPosition(AxisX));
                var posY = await Task.Run(() => AcsControllerService.GetAxisFeedbackPosition(AxisY));
                var posZ = await Task.Run(() => AcsControllerService.GetAxisFeedbackPosition(AxisZ));

                StagePosX = Math.Round(posX, 3);
                StagePosY = Math.Round(posY, 3);
                StagePosZ = Math.Round(posZ, 3);

                //OnPropertyChanged(nameof(StagePosX));
                //OnPropertyChanged(nameof(StagePosY));
                //OnPropertyChanged(nameof(StagePosZ));

                //StagePosX = _AcsControllerService.GetAxisFeedbackPosition(AxisX);
                //StagePosY = _AcsControllerService.GetAxisFeedbackPosition(AxisY);
                //StagePosY = _AcsControllerService.GetAxisReferencePosition(AxisY);
                //StagePosZ = _AcsControllerService.GetAxisFeedbackPosition(AxisZ);


                //m_lfRPos = _ACS.GetRPosition((Axis)iAxisNo);

                // Feedback position (Encoder value)
                // ACSPL+ Variable : FPO (real)
                //m_lfFPos = _ACS.GetFPosition((Axis)iAxisNo);
                //if (MotionSingleTextIsExpanded)
                //{
                //    ProgramBuffer currentBuffer = (ProgramBuffer)SelectedBufferNumber;
                //    // 獲取程式狀態
                //    m_nProgramState = _acsControllerService.GetBufferProgramState(currentBuffer);
                //    IsProgramRunning = (m_nProgramState & ProgramStates.ACSC_PST_RUN) != 0;
                //    ProgramStatusText = IsProgramRunning ? "Running" : "Stop";
                //}
            }
            catch (Exception ex)
            {
                _Messenger?.Send($"MonitorTimer_Tick 錯誤: {ex.Message}");
            }
        }

        public void Initialize()
        {
            CIniFile MotionStatusFile = new CIniFile($"{AppDomain.CurrentDomain.BaseDirectory}Files\\MotionData.ini");
            var AxisXNo = (Axis)Enum.Parse(typeof(Axis), MotionStatusFile.GetKeyValue("AxisDataX", "No", "-1"));
            var AxisYNo = (Axis)Enum.Parse(typeof(Axis), MotionStatusFile.GetKeyValue("AxisDataY", "No", "-1"));
            var AxisZNo = (Axis)Enum.Parse(typeof(Axis), MotionStatusFile.GetKeyValue("AxisDataZ", "No", "-1"));

            AxisDatas = new ObservableCollection<AxisData>();
            if (Axis.ACSC_NONE != AxisXNo)
            {
                AxisDatas.Add(new AxisData()
                {
                    AxisNo = (Axis)Enum.Parse(typeof(Axis), MotionStatusFile.GetKeyValue("AxisDataX", "No", "-1")),
                    Velocity = double.Parse(MotionStatusFile.GetKeyValue("AxisDataX", "Velocity", "1")),
                    Acceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataX", "Acceleration", "1")),
                    Deceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataX", "Deceleration", "1")),
                    Kill_Deceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataX", "Kill_Deceleration", "1000")),
                    Jerk = double.Parse(MotionStatusFile.GetKeyValue("AxisDataX", "Jerk", "1")),
                    MotionAxis = MotionAxis.X,
                    MotionForward = MotionForward.Halt,
                    Step_Distance = double.Parse(MotionStatusFile.GetKeyValue("AxisDataX", "Step_Distance", "1")),
                });
            }
            if (Axis.ACSC_NONE != AxisYNo)
            {
                AxisDatas.Add(new AxisData()
                {
                    AxisNo = (Axis)Enum.Parse(typeof(Axis), MotionStatusFile.GetKeyValue("AxisDataY", "No", "-1")),
                    Velocity = double.Parse(MotionStatusFile.GetKeyValue("AxisDataY", "Velocity", "1")),
                    Acceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataY", "Acceleration", "1")),
                    Deceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataY", "Deceleration", "1")),
                    Kill_Deceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataY", "Kill_Deceleration", "1000")),
                    Jerk = double.Parse(MotionStatusFile.GetKeyValue("AxisDataY", "Jerk", "1")),
                    MotionAxis = MotionAxis.Y,
                    MotionForward = MotionForward.Halt
                });
            }
            if (Axis.ACSC_NONE != AxisZNo)
            {
                AxisDatas.Add(new AxisData()
                {
                    AxisNo = (Axis)Enum.Parse(typeof(Axis), MotionStatusFile.GetKeyValue("AxisDataZ", "No", "-1")),
                    Velocity = double.Parse(MotionStatusFile.GetKeyValue("AxisDataZ", "Velocity", "1")),
                    Acceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataZ", "Acceleration", "1")),
                    Deceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataZ", "Deceleration", "1")),
                    Kill_Deceleration = double.Parse(MotionStatusFile.GetKeyValue("AxisDataZ", "Kill_Deceleration", "1000")),
                    Jerk = double.Parse(MotionStatusFile.GetKeyValue("AxisDataZ", "Jerk", "1")),
                    MotionAxis = MotionAxis.Z,
                    MotionForward = MotionForward.Halt
                });
            }

            IsSimulator = int.Parse(MotionStatusFile.GetKeyValue("STAGECONTROL", "Simulator", "0")) > 0;
            IPAddress = MotionStatusFile.GetKeyValue("STAGECONTROL", "IPAddress", "10.0.0.100");
            Port = int.Parse(MotionStatusFile.GetKeyValue("STAGECONTROL", "Port", "701"));

            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
        }

        public void Connect()
        {
            AcsControllerService.OpenTcpIpConnection(IPAddress, Port);
            if (IsConnected)
            {
                foreach (var axis in AxisDatas)
                {
                    AcsControllerService.SetAxisVelocity(axis.AxisNo, axis.Velocity, true);
                    AcsControllerService.SetAxisAcceleration(axis.AxisNo, axis.Acceleration, true);
                    AcsControllerService.SetAxisDeceleration(axis.AxisNo, axis.Deceleration, true);
                    AcsControllerService.SetAxisKillDeceleration(axis.AxisNo, axis.Kill_Deceleration, true);
                    AcsControllerService.SetAxisJerk(axis.AxisNo, axis.Jerk, true);
                }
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

        private int _AxisCount => _AxisDatas.Count;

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
                        if (axisData.MotionForward == MotionForward.Positive)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsRt_Step = true;
                                AcsControllerService.MoveToPoint(CurAxisData.AxisNo, CurAxisData.Step_Distance, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsRt_Jog = true;
                                AcsControllerService.JogAxis(CurAxisData.AxisNo, CurAxisData.Velocity, true);
                            }
                        }
                        else if (axisData.MotionForward == MotionForward.Negative)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsLt_Step = true;
                                AcsControllerService.MoveToPoint(CurAxisData.AxisNo, -CurAxisData.Step_Distance, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsLt_Jog = true;
                                AcsControllerService.JogAxis(CurAxisData.AxisNo, -CurAxisData.Velocity, true);
                            }
                        }
                        else if (axisData.MotionForward == MotionForward.Halt)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsRt_Step = IsLt_Step = false;
                                AcsControllerService.HaltAxis(CurAxisData.AxisNo);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsRt_Jog = IsLt_Jog = false;
                                AcsControllerService.HaltAxis(CurAxisData.AxisNo);
                            }
                        }
                        break;
                    }
                case MotionAxis.Y:
                    {
                        CurAxisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisY);
                        if (axisData.MotionForward == MotionForward.Positive)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsFar_Step = true;
                                AcsControllerService.MoveToPoint(CurAxisData.AxisNo, CurAxisData.Step_Distance, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsFar_Jog = true;
                                AcsControllerService.JogAxis(CurAxisData.AxisNo, CurAxisData.Velocity, true);
                            }
                        }
                        else if (axisData.MotionForward == MotionForward.Negative)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsNear_Step = true;
                                AcsControllerService.MoveToPoint(CurAxisData.AxisNo, -CurAxisData.Step_Distance, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsNear_Jog = true;
                                AcsControllerService.JogAxis(CurAxisData.AxisNo, -CurAxisData.Velocity, true);
                            }
                        }
                        else if (axisData.MotionForward == MotionForward.Halt)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsFar_Step = IsNear_Step = false;
                                AcsControllerService.HaltAxis(CurAxisData.AxisNo);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsFar_Jog = IsNear_Jog = false;
                                AcsControllerService.HaltAxis(CurAxisData.AxisNo);
                            }
                        }
                        break;
                    }
                case MotionAxis.Z:
                    {
                        CurAxisData = AxisDatas.FirstOrDefault(a => a.AxisNo == AxisZ);
                        if (axisData.MotionForward == MotionForward.Positive)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsUp_Step = true;
                                AcsControllerService.MoveToPoint(CurAxisData.AxisNo, CurAxisData.Step_Distance, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsUp_Jog = true;
                                AcsControllerService.JogAxis(CurAxisData.AxisNo, CurAxisData.Velocity, true);
                            }
                        }
                        else if (axisData.MotionForward == MotionForward.Negative)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsDn_Step = true;
                                AcsControllerService.MoveToPoint(CurAxisData.AxisNo, -CurAxisData.Step_Distance, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsDn_Jog = true;
                                AcsControllerService.JogAxis(CurAxisData.AxisNo, -CurAxisData.Velocity, true);
                            }
                        }
                        else if (axisData.MotionForward == MotionForward.Halt)
                        {
                            if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                IsUp_Step = IsDn_Step = false;
                                AcsControllerService.HaltAxis(CurAxisData.AxisNo);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                IsUp_Jog = IsDn_Jog = false;
                                AcsControllerService.HaltAxis(CurAxisData.AxisNo);
                            }
                        }
                        break;
                    }
            }
        }

        private void HandleMotionTaskCommandMessage(object recipient, MotionTaskCommandMessage message)
        {
            string axis = message.Parameters.ContainsKey("Axis") ? message.Parameters["Axis"] : "";
            Axis ptrAxis = Axis.ACSC_NONE;
            switch (axis)
            {
                case "X": case "AxisX":
                    ptrAxis = AxisX;
                    break;
                case "Y": case "AxisY":
                    ptrAxis = AxisY;
                    break;
                case "Z": case "AxisZ":
                    ptrAxis = AxisZ;
                    break;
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
                        AcsControllerService.JogAxis(ptrAxis, - axisData.Velocity, true);
                    }
                    break;
                case MotionTaskCommand.Relative_Move:
                    axisData = AxisDatas.FirstOrDefault(a => a.AxisNo == ptrAxis);
                    var direct = message.Parameters.ContainsKey("Direction") ? message.Parameters["Direction"] : "Positive";
                    if (motionForward == MotionForward.Positive)
                    {
                        AcsControllerService.MoveToPoint(ptrAxis, axisData.Step_Distance, true);
                    }
                    else if (motionForward == MotionForward.Negative)
                    {
                        AcsControllerService.MoveToPoint(ptrAxis, - axisData.Step_Distance, true);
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
                            AcsControllerService.MoveToPoint(ptrAxis, axisData.Step_Distance, true);
                        }
                        else if (motionForward == MotionForward.Negative)
                        {
                            AcsControllerService.MoveToPoint(ptrAxis, -axisData.Step_Distance, true);
                        }
                        break;
                    }
            }
        }

        private double _StagePosX = 0.0;
        private double _StagePosY = 0.0;
        private double _StagePosZ = 0.0;
        public double StagePosX
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                if (null != axis)
                    return Math.Round(AcsControllerService.GetAxisFeedbackPosition(axis.AxisNo), 3);
                else
                    return 0.0;
            }
            set
            {
                _StagePosX = value;
                OnPropertyChanged(nameof(StagePosX));
                //var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                //if (null != axis)
                //    AcsControllerService.MoveToPoint(axis.AxisNo, value, false);
            }
        }

        public double StagePosY
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                if (null != axis)
                    return Math.Round(AcsControllerService.GetAxisFeedbackPosition(axis.AxisNo), 3);
                else
                    return 0.0;
            }
            set
            {
                _StagePosY = value;
                OnPropertyChanged(nameof(StagePosY));
                //var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                //if (null != axis)
                //    AcsControllerService.MoveToPoint(axis.AxisNo, value, false);
            }
        }

        public double StagePosZ
        {
            get
            {
                var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Z);
                if (null != axis)
                    return Math.Round(AcsControllerService.GetAxisFeedbackPosition(axis.AxisNo), 3);
                else
                    return 0.0;
            }
            set
            {
                _StagePosZ = value;
                OnPropertyChanged(nameof(StagePosZ));
                //var axis = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Z);
                //if (null != axis)
                //    AcsControllerService.MoveToPoint(axis.AxisNo, value, false);
            }
        }
    }
}
