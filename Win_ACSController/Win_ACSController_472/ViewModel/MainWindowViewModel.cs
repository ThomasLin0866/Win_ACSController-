using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
using Win_ACSController_472.View;
using Win_ACSController_472.View.UserControls;
using Win_ACSController_472.ViewModel.ControlModel;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.Model.Config;
using Win_SuperBBase_DLL.ViewModel;

/*職責： 作為主視窗的 ViewModel，協調各個子 ViewModel (如果有的話) 和服務。
內容：
注入 IAcsControllerService 和 IMessenger。
屬性：IsConnected (布林), SelectedAxisNumber (int), SelectedBufferNumber (int), IpAddress (string), PortNumber (string), IsTcpSelected (布林), IsSimulatorSelected (布林)。
命令：OpenConnectionCommand, CloseConnectionCommand, SendTerminalCommand。
集合：AvailableAxes (用於軸選擇 ComboBox), AvailableBuffers (用於緩衝區選擇 ComboBox)。
集合：TerminalLog (ObservableCollection<TerminalLogEntry> 或 ObservableCollection<string>)。
子 ViewModel 實例 (見下文)。
在建構函式中進行初始化，並訂閱來自 IAcsControllerService 的事件或 Messenger 訊息。
處理應用程式關閉時的資源釋放 (CloseConnectionCommand 或 IDisposable)。
*/

namespace Win_ACSController_472.ViewModel
{
    public class MainWindowViewModel : NotifyObjectBase, IRecipient<string>, IRecipient<AxisData>, IRecipient<AxisEventData>
    {
        public override string ModelName { get; set; } = "MainWindowViewModel";
        private AxisUserControlModel[] _AxisUserControlModels = new AxisUserControlModel[6];
        public AxisUserControlModel AxisXControlViewModel { get => _AxisUserControlModels[0]; set { _AxisUserControlModels[0] = value; OnPropertyChanged(nameof(AxisXControlViewModel)); } }
        public AxisUserControlModel AxisYControlViewModel { get => _AxisUserControlModels[1]; set { _AxisUserControlModels[1] = value; OnPropertyChanged(nameof(AxisYControlViewModel)); } }
        public AxisUserControlModel AxisZControlViewModel { get => _AxisUserControlModels[2]; set { _AxisUserControlModels[2] = value; OnPropertyChanged(nameof(AxisZControlViewModel)); } }
        public AxisUserControlModel AxisRControlViewModel { get => _AxisUserControlModels[3]; set { _AxisUserControlModels[3] = value; OnPropertyChanged(nameof(AxisRControlViewModel)); } }
        public AxisUserControlModel AxisT1ControlViewModel { get => _AxisUserControlModels[4]; set { _AxisUserControlModels[4] = value; OnPropertyChanged(nameof(AxisT1ControlViewModel)); } }
        public AxisUserControlModel AxisT2ControlViewModel { get => _AxisUserControlModels[5]; set { _AxisUserControlModels[5] = value; OnPropertyChanged(nameof(AxisT2ControlViewModel)); } }

        public MainWindowViewModel(IMessenger messenger)
        {
            _messenger = messenger;
            _messenger.Register<string>(this);
            _messenger.Register<AxisData>(this);
            _messenger.Register<AxisEventData>(this);
            _messenger.Send($"========== Win_ACSController MainWindowViewModel ==========");

            _acsControllerService = new AcsControllerService(_messenger);
            _acsControllerService.ConnectionStatusChanged += OnConnectionStatusChanged;

            Initialize();

            // 初始化監控計時器
            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50) // 與 Form1.cs 的 tmrMonitor.Interval 一致
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
            ACSConnectCommand.Execute(null);
            IsConnected = _acsControllerService.IsConnected;
            if (IsConnected)
            {
                CanConnect = false;
                CanDisconnect = true;
                InitializePostConnection();
            }

            _MotionDashboardVM = new MotionDashboardVM(_messenger, _acsControllerService);
        }

        private MotionDashboardVM _MotionDashboardVM;
        public MotionDashboardVM MotionDashboardVM { get => _MotionDashboardVM; set { _MotionDashboardVM = value; OnPropertyChanged(nameof(MotionDashboardVM)); } }

        public void Initialize()
        {
            CIniFile MotionStatusFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "MotionData.ini"));
            if (!File.Exists(MotionStatusFile.FilePath)) return;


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
            _MinAxisNo = AxisDatas.Min(a => (int)a.AxisNo);
            _MaxAxisNo = AxisDatas.Max(a => (int)a.AxisNo);

            AxisXControlViewModel = new AxisUserControlModel(_messenger, _acsControllerService, AxisDatas.FirstOrDefault(a => a.AxisNo == AxisX));
            AxisYControlViewModel = new AxisUserControlModel(_messenger, _acsControllerService, AxisDatas.FirstOrDefault(a => a.AxisNo == AxisY));
            AxisZControlViewModel = new AxisUserControlModel(_messenger, _acsControllerService, AxisDatas.FirstOrDefault(a => a.AxisNo == AxisZ));
            AxisRControlViewModel = new AxisUserControlModel(_messenger, _acsControllerService, AxisDatas.FirstOrDefault(a => a.AxisNo == AxisR));
            AxisT1ControlViewModel = new AxisUserControlModel(_messenger, _acsControllerService, AxisDatas.FirstOrDefault(a => a.AxisNo == AxisT1));
            AxisT2ControlViewModel = new AxisUserControlModel(_messenger, _acsControllerService, AxisDatas.FirstOrDefault(a => a.AxisNo == AxisT2));
        }

        #region Fields

        private const int MAX_UI_LIMIT_CNT = 8;
        private const int MAX_UI_IO_CNT = 8;

        private int m_nTotalAxis = 0;
        private int m_nTotalBuffer = 0;
        private Axis[] m_arrAxisList = null;

        private DispatcherTimer _monitorTimer;

        private readonly IMessenger _messenger;

        private bool _IsTCP = false;

        public AcsControllerService _acsControllerService;

        private double[] _positionXYVE = new double[4];
        private double[] _profileMotion = new double[5];

        private bool _IsConnected;

        private int _SelectedBufferNumber = 0;

        private bool _IsMST_Moving;
        private bool _IsMST_InPosition;
        private bool _IsMST_Accelerating;
        private bool _IsMST_Enable;

        private bool _UseVelocity = false;
        private double _JogVel = 0;
        private int _AxisNo = 0;
        private string _IP = "196.168.56.1";

        private int _MinAxisNo = 0;
        private int _MaxAxisNo = 64;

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

        private int _Port = 701;

        private bool _CanConnect = true;
        private bool _CanDisconnect = false;


        private string _BufferContent = "";
        private string _ProgramStatusText = "Stop";
        private bool _IsProgramRunning;
        private double _PTP_Pos = 0.0;
        private string _TerminalCmd = "";

        private int _DiPort0Value = 0;
        private int _DoPort0Value = 0;

        public MotorStates m_nMotorState { get; set; }
        private ProgramStates m_nProgramState { get; set; }
        private object m_objReadVar = null;
        private Array m_arrReadVector = null;

        private bool _MotionSingleTextIsExpanded = false;

        #endregion


        #region Properties

        public double Vel { get => _profileMotion[0]; set { _profileMotion[0] = value; OnPropertyChanged(nameof(Vel)); } }
        public double Acc { get => _profileMotion[1]; set { _profileMotion[1] = value; OnPropertyChanged(nameof(Acc)); } }
        public double Dec { get => _profileMotion[2]; set { _profileMotion[2] = value; OnPropertyChanged(nameof(Dec)); } }
        public double Kdec { get => _profileMotion[3]; set { _profileMotion[3] = value; OnPropertyChanged(nameof(Kdec)); } }
        public double Jerk { get => _profileMotion[4]; set { _profileMotion[4] = value; OnPropertyChanged(nameof(Jerk)); } }

        public int DiPort0Value { get => _DiPort0Value; set { _DiPort0Value = value; OnPropertyChanged(nameof(DiPort0Value)); } }

        public int DoPort0Value { get => _DoPort0Value; set { _DoPort0Value = value; OnPropertyChanged(nameof(DoPort0Value)); } }

        public string BufferContent { get => _BufferContent; set { _BufferContent = value; OnPropertyChanged(nameof(BufferContent)); } }
        public string TerminalCmd { get => _TerminalCmd; set { _TerminalCmd = value; OnPropertyChanged(nameof(TerminalCmd)); } }

        public string ProgramStatusText { get => _ProgramStatusText; set { _ProgramStatusText = value; OnPropertyChanged(nameof(ProgramStatusText)); } }

        public bool IsProgramRunning { get => _IsProgramRunning; set { _IsProgramRunning = value; OnPropertyChanged(nameof(IsProgramRunning)); } }
        public double PTP_Pos { get => _PTP_Pos; set { _PTP_Pos = value; OnPropertyChanged(nameof(PTP_Pos)); } }
        
        public bool MotionSingleTextIsExpanded { get => _MotionSingleTextIsExpanded; set { _MotionSingleTextIsExpanded = value; OnPropertyChanged(nameof(MotionSingleTextIsExpanded)); } }

        public ObservableCollection<int> AvailableAxes { get; } = new ObservableCollection<int>();

        public bool IsConnected { get => _IsConnected; set { _IsConnected = value; OnPropertyChanged(nameof(IsConnected)); } }

        public ObservableCollection<int> AvailableBuffers { get; } = new ObservableCollection<int>();

        private ObservableCollection<string> _rtxtTerminal = new ObservableCollection<string>();
        public ObservableCollection<string> rtxtTerminal { get => _rtxtTerminal; set { _rtxtTerminal = value; OnPropertyChanged(nameof(rtxtTerminal)); } }

        public int SelectedBufferNumber { get => _SelectedBufferNumber; set { _SelectedBufferNumber = value; OnPropertyChanged(nameof(SelectedBufferNumber)); } }

        public bool IsMST_Moving { get => _IsMST_Moving; set { _IsMST_Moving = value; OnPropertyChanged(nameof(IsMST_Moving)); } }
        public bool IsMST_InPosition { get => _IsMST_InPosition; set { _IsMST_InPosition = value; OnPropertyChanged(nameof(IsMST_InPosition)); } }
        public bool IsMST_Accelerating { get => _IsMST_Accelerating; set { _IsMST_Accelerating = value; OnPropertyChanged(nameof(IsMST_Accelerating)); } }
        public bool IsMST_Enable { get => _IsMST_Enable; set { _IsMST_Enable = value; OnPropertyChanged(nameof(IsMST_Enable)); } }

        public bool IsTCP
        {
            get { return _IsTCP; }
            set
            {
                if (_IsTCP == value) return;
                _IsTCP = value;
                OnPropertyChanged(nameof(IsTCP));
            }
        }

        private bool _IsEMG = false;
        public bool IsEMG { get => _IsEMG; set { _IsEMG = value; OnPropertyChanged(nameof(IsEMG)); } }

        private bool[] _LL = new bool[8];
        public bool LL0 { get => _LL[0]; set { _LL[0] = value; _messenger?.Send($"Left Limit 0:{value}"); OnPropertyChanged(nameof(LL0)); } }
        public bool LL1 { get => _LL[1]; set { _LL[1] = value; _messenger?.Send($"Left Limit 1:{value}"); OnPropertyChanged(nameof(LL1)); } }
        public bool LL2 { get => _LL[2]; set { _LL[2] = value; _messenger?.Send($"Left Limit 2:{value}"); OnPropertyChanged(nameof(LL2)); } }
        public bool LL3 { get => _LL[3]; set { _LL[3] = value; _messenger?.Send($"Left Limit 3:{value}"); OnPropertyChanged(nameof(LL3)); } }
        public bool LL4 { get => _LL[4]; set { _LL[4] = value; _messenger?.Send($"Left Limit 4:{value}"); OnPropertyChanged(nameof(LL4)); } }
        public bool LL5 { get => _LL[5]; set { _LL[5] = value; _messenger?.Send($"Left Limit 5:{value}"); OnPropertyChanged(nameof(LL5)); } }
        public bool LL6 { get => _LL[6]; set { _LL[6] = value; _messenger?.Send($"Left Limit 6:{value}"); OnPropertyChanged(nameof(LL6)); } }
        public bool LL7 { get => _LL[7]; set { _LL[7] = value; _messenger?.Send($"Left Limit 7:{value}"); OnPropertyChanged(nameof(LL7)); } }

        private bool[] _RL = new bool[8];
        public bool RL0 { get => _RL[0]; set { _RL[0] = value; _messenger?.Send($"Right Limit 0:{value}"); OnPropertyChanged(nameof(RL0)); } }
        public bool RL1 { get => _RL[1]; set { _RL[1] = value; _messenger?.Send($"Right Limit 1:{value}"); OnPropertyChanged(nameof(RL1)); } }
        public bool RL2 { get => _RL[2]; set { _RL[2] = value; _messenger?.Send($"Right Limit 2:{value}"); OnPropertyChanged(nameof(RL2)); } }
        public bool RL3 { get => _RL[3]; set { _RL[3] = value; _messenger?.Send($"Right Limit 3:{value}"); OnPropertyChanged(nameof(RL3)); } }
        public bool RL4 { get => _RL[4]; set { _RL[4] = value; _messenger?.Send($"Right Limit 4:{value}"); OnPropertyChanged(nameof(RL4)); } }
        public bool RL5 { get => _RL[5]; set { _RL[5] = value; _messenger?.Send($"Right Limit 5:{value}"); OnPropertyChanged(nameof(RL5)); } }
        public bool RL6 { get => _RL[6]; set { _RL[6] = value; _messenger?.Send($"Right Limit 6:{value}"); OnPropertyChanged(nameof(RL6)); } }
        public bool RL7 { get => _RL[7]; set { _RL[7] = value; _messenger?.Send($"Right Limit 7:{value}"); OnPropertyChanged(nameof(RL7)); } }

        private bool[] _IN = new bool[8];
        public bool IN0 { get => _IN[0]; set { _IN[0] = value; OnPropertyChanged(nameof(IN0)); } }
        public bool IN1 { get => _IN[1]; set { _IN[1] = value; OnPropertyChanged(nameof(IN1)); } }
        public bool IN2 { get => _IN[2]; set { _IN[2] = value; OnPropertyChanged(nameof(IN2)); } }
        public bool IN3 { get => _IN[3]; set { _IN[3] = value; OnPropertyChanged(nameof(IN3)); } }
        public bool IN4 { get => _IN[4]; set { _IN[4] = value; OnPropertyChanged(nameof(IN4)); } }
        public bool IN5 { get => _IN[5]; set { _IN[5] = value; OnPropertyChanged(nameof(IN5)); } }
        public bool IN6 { get => _IN[6]; set { _IN[6] = value; OnPropertyChanged(nameof(IN6)); } }
        public bool IN7 { get => _IN[7]; set { _IN[7] = value; OnPropertyChanged(nameof(IN7)); } }

        private bool[] _OUT = new bool[8];
        public bool OUT0 { get => _OUT[0]; set { _OUT[0] = value; OnPropertyChanged(nameof(OUT0)); } }
        public bool OUT1 { get => _OUT[1]; set { _OUT[1] = value; OnPropertyChanged(nameof(OUT1)); } }
        public bool OUT2 { get => _OUT[2]; set { _OUT[2] = value; OnPropertyChanged(nameof(OUT2)); } }
        public bool OUT3 { get => _OUT[3]; set { _OUT[3] = value; OnPropertyChanged(nameof(OUT3)); } }
        public bool OUT4 { get => _OUT[4]; set { _OUT[4] = value; OnPropertyChanged(nameof(OUT4)); } }
        public bool OUT5 { get => _OUT[5]; set { _OUT[5] = value; OnPropertyChanged(nameof(OUT5)); } }
        public bool OUT6 { get => _OUT[6]; set { _OUT[6] = value; OnPropertyChanged(nameof(OUT6)); } }
        public bool OUT7 { get => _OUT[7]; set { _OUT[7] = value; OnPropertyChanged(nameof(OUT7)); } }


        public bool UseVelocity { get => _UseVelocity; set { _UseVelocity = value;OnPropertyChanged(nameof(UseVelocity)); } }

        public double JogVel 
        { 
            get => _JogVel; 
            set 
            { 
                if (_JogVel != value)
                {
                    _JogVel = value;
                    OnPropertyChanged(nameof(JogVel));
                }
            } 
        }

        public int AxisNo { get => _AxisNo; set { _AxisNo = value; UpdateProfile(); OnPropertyChanged(nameof(AxisNo)); } }

        public double Rpos { get => _positionXYVE[0]; set { _positionXYVE[0] = Math.Round(value, 4); OnPropertyChanged(nameof(Rpos)); } }
        public double Fpos { get => _positionXYVE[1]; set { _positionXYVE[1] = Math.Round(value, 4); OnPropertyChanged(nameof(Fpos)); } }
        public double Fvel { get => _positionXYVE[2]; set { _positionXYVE[2] = Math.Round(value, 4); OnPropertyChanged(nameof(Fvel)); } }
        public double Pe { get => _positionXYVE[3]; set { _positionXYVE[3] = Math.Round(value, 4); OnPropertyChanged(nameof(Pe)); } }

        public string IP { get => _IP; set { _IP = value; OnPropertyChanged(nameof(IP)); } }
        public int Port { get => _Port; set { _Port = value; OnPropertyChanged(nameof(Port)); } }

        public bool CanConnect { get => _CanConnect; set { _CanConnect = value; OnPropertyChanged(nameof(CanConnect)); } }

        public bool CanDisconnect { get => _CanDisconnect; set { _CanDisconnect = value; OnPropertyChanged(nameof(CanDisconnect)); } }

        #endregion

        #region Command

        private RelayCommand _JogMoveCommand;
        public RelayCommand JogMoveCommand
        {
            get
            {
                return _JogMoveCommand ?? (_JogMoveCommand = new RelayCommand(o =>
                {
                    if (!(o is string)) return;
                    double lfVelocity = JogVel;
                    string[] sp = ((string)o).Split('_');
                    switch (sp[1])
                    {
                        case "Dn":
                            {
                                switch (sp[0])
                                {
                                    case "Neg":
                                        {
                                            try
                                            {
                                                if (UseVelocity)
                                                {
                                                    // Negative direction : Using - (minus) velocity
                                                    if (lfVelocity > 0) lfVelocity = lfVelocity * (-1);
                                                    _acsControllerService?.JogAxis((Axis)AxisNo, lfVelocity, UseVelocity);
                                                }
                                                else
                                                {
                                                    _acsControllerService?.JogAxis((Axis)AxisNo, (double)GlobalDirection.ACSC_NEGATIVE_DIRECTION, UseVelocity);
                                                }
                                            }
                                            catch (Exception ex)
                                            {
                                                System.Diagnostics.Debug.WriteLine(ex.Message);
                                            }
                                            break;
                                        }
                                    case "Pos":
                                        {
                                            try
                                            {
                                                if (UseVelocity)
                                                {
                                                    if (lfVelocity < 0) lfVelocity = lfVelocity * (-1);
                                                    _acsControllerService?.JogAxis((Axis)AxisNo, lfVelocity, UseVelocity);
                                                }
                                                else
                                                {
                                                    _acsControllerService?.JogAxis((Axis)AxisNo, (double)GlobalDirection.ACSC_POSITIVE_DIRECTION, UseVelocity);
                                                }
                                            }
                                            catch (Exception ex)
                                            {
                                                System.Diagnostics.Debug.WriteLine(ex.Message);
                                            }
                                            break;
                                        }
                                }
                                break;
                            }
                        case "Up":
                            {
                                _acsControllerService.HaltAxis((Axis)AxisNo);
                                break;
                            }
                    }
                    _messenger?.Send((string)o);
                }, o => true));
            }
        }

        private RelayCommand _AxisEnableCommand;
        public RelayCommand AxisEnableCommand
        {
            get
            {
                return _AxisEnableCommand ?? (_AxisEnableCommand = new RelayCommand(o =>
                {
                    if (!(o is string)) return;
                    string act = (string)o;
                    switch (act)
                    {
                        case "Enable":
                            {
                                _acsControllerService?.EnableAxis((Axis)AxisNo);
                                break;
                            }
                        case "Disable":
                            {
                                _acsControllerService?.DisableAxis((Axis)AxisNo);
                                break;
                            }
                        case "DisableAll":
                            {
                                _acsControllerService?.DisableAllAxes();
                                break;
                            }
                    }
                }, o => true));
            }
        }

        private RelayCommand _SetZeroCommand;
        public RelayCommand SetZeroCommand
        {
            get
            {
                return _SetZeroCommand ?? (_SetZeroCommand = new RelayCommand(o =>
                {
                    _acsControllerService?.SetAxisFeedbackPosition((Axis)AxisNo, 0);
                }, o => true));
            }
        }

        private RelayCommand _SWTriggerCommand;
        public RelayCommand SWTriggerCommand
        {
            get
            {
                return _SWTriggerCommand ?? (_SWTriggerCommand = new RelayCommand(o =>
                {
                    if (!(o is string)) return;
                    int.TryParse(o as string, out int swtriggerBit);
                    int nBitNo = 0x01;
                    try
                    {
                        nBitNo = swtriggerBit;
                        nBitNo = (0x01) << nBitNo;

                        if ((DoPort0Value & swtriggerBit) != 0)
                        {
                            // Set only 1 bit
                            _acsControllerService?.WriteDigitalOutputBit(
                                0,              // Port number
                                swtriggerBit,   // Bit number
                                false           // 0 = OFF, 1 = ON
                                );

                            // If your I/O device is EtherCAT type, you cannot use this function
                            // You can use WriteVariable function and Command function   
                            // 
                            // Ex) If EtherCAT mapped variable is 'EC_DOUT'
                            //     Want to ON bit '3'
                            //     _ACS.Command("EC_DOUT.3=1");
                        }
                        else
                        {
                            _acsControllerService?.WriteDigitalOutputBit(0, swtriggerBit, true);
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("btnSW_Click() Error\n" + ex.ToString());
                    }
                }, o => true));
            }
        }

        private RelayCommand _ACSConnectCommand;
        public RelayCommand ACSConnectCommand
        {
            get
            {
                return _ACSConnectCommand ?? (_ACSConnectCommand = new RelayCommand(o =>
                {
                    string ip = IP;
                    int port = Port;
                    bool success = true;

                    if (IsTCP)
                    {
                        success = _acsControllerService.OpenTcpIpConnection(ip, port);
                    }
                    else
                    {
                        success = _acsControllerService.OpenSimulatorConnection();
                    }
                    m_nTotalAxis = _acsControllerService.GetTotalAxes();

                    if (!success)
                    {
                        CanDisconnect = false;
                        CanConnect = true;
                        MessageBox.Show("連線失敗！"); // 更好的做法是透過 Messenger 或狀態屬性通知 UI
                    }
                    else
                    {
                        CanDisconnect = true;
                        CanConnect = false;
                        if (Axis.ACSC_NONE != AxisX)
                            _acsControllerService?.EnableAxis(AxisX);
                        if (Axis.ACSC_NONE != AxisY)
                            _acsControllerService?.EnableAxis(AxisY);
                        if (Axis.ACSC_NONE != AxisZ)
                            _acsControllerService?.EnableAxis(AxisZ);
                        if (Axis.ACSC_NONE != AxisR)
                            _acsControllerService?.EnableAxis(AxisR);
                        if (Axis.ACSC_NONE != AxisT1)
                            _acsControllerService?.EnableAxis(AxisT1);
                        if (Axis.ACSC_NONE != AxisT2)
                            _acsControllerService?.EnableAxis(AxisT2);
                    }
                }, o => true));
            }
        }

        private RelayCommand _ACSDisconnectCommand;
        public RelayCommand ACSDisconnectCommand
        {
            get
            {
                return _ACSDisconnectCommand ?? (_ACSDisconnectCommand = new RelayCommand(o =>
                {
                    _acsControllerService?.CloseConnection();
                    CanDisconnect = false;
                    CanConnect = true;
                }, o => true));
            }
        }

        private RelayCommand _RunProgramCommand;
        public RelayCommand RunProgramCommand
        {
            get
            {
                return _RunProgramCommand ?? (_RunProgramCommand = new RelayCommand(o =>
                {
                    string temp;
                    switch ((string)o)
                    {
                        case "Stop":
                            {
                                _acsControllerService.StopBufferProgram((ProgramBuffer)SelectedBufferNumber);
                                break;
                            }
                        case "Run":
                            {
                                try
                                {
                                    if (BufferContent.Length > 0)
                                    {
                                        temp = BufferContent.ToUpper();
                                        // Allow _ (Under bar) or A ~ Z characters
                                        if (temp[0] != 0x5F && (temp[0] < 0x41 || temp[0] > 0x5A))
                                        {
                                            _messenger?.Send("Wrong 'Label' name inputed.");
                                            return;
                                        }

                                        // Run buffer program from label position
                                        _acsControllerService.RunBufferProgram((ProgramBuffer)SelectedBufferNumber, temp.Trim());
                                    }
                                    else
                                    {
                                        // Run buffer program from first line
                                        _acsControllerService.RunBufferProgram((ProgramBuffer)SelectedBufferNumber, null);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _messenger?.Send(ex.Message);
                                    System.Diagnostics.Debug.WriteLine(ex.Message);
                                }
                                break;
                            }
                    }
                }, o => true));
            }
        }

        private RelayCommand _CallbackCommand;
        public RelayCommand CallbackCommand
        {
            get
            {
                return _CallbackCommand ?? (_CallbackCommand = new RelayCommand(o =>
                {
                    string temp;
                    switch ((string)o)
                    {
                        case "Motion":
                            {
                                _acsControllerService.EnableControllerEvent(Interrupts.ACSC_INTR_PHYSICAL_MOTION_END);
                                break;
                            }
                        case "Program":
                            {
                                _acsControllerService.EnableControllerEvent(Interrupts.ACSC_INTR_PROGRAM_END);
                                break;
                            }
                    }
                }, o => true));
            }
        }

        private RelayCommand _PTPCommand;
        public RelayCommand PTPCommand
        {
            get
            {
                return _PTPCommand ?? (_PTPCommand = new RelayCommand(o =>
                {
                    double lfTargetPos = 0.0f;
                    switch ((string)o)
                    {
                        case "Abs":
                            {
                                lfTargetPos = PTP_Pos;
                                _acsControllerService.MoveToPoint((Axis)AxisNo, lfTargetPos, false);
                                break;
                            }
                        case "Neg":
                            {
                                if (PTP_Pos > 0) PTP_Pos = PTP_Pos * (-1);
                                lfTargetPos = PTP_Pos;
                                _acsControllerService.MoveToPoint((Axis)AxisNo, lfTargetPos, true);
                                break;
                            }
                        case "Pos":
                            {
                                if (PTP_Pos < 0) PTP_Pos = PTP_Pos * (-1);
                                lfTargetPos = PTP_Pos;
                                _acsControllerService.MoveToPoint((Axis)AxisNo, lfTargetPos, true);
                                break;
                            }
                    }
                }, o => true));
            }
        }

        private RelayCommand _TerminalSendCommand;
        public RelayCommand TerminalSendCommand
        {
            get
            {
                return _TerminalSendCommand ?? (_TerminalSendCommand = new RelayCommand(o =>
                {
                    if (IsConnected)
                    {
                        string temp = string.Empty;
                        try
                        {
                            rtxtTerminal.Add($"> {TerminalCmd}\n");
                            temp = _acsControllerService.ExecuteTransaction(TerminalCmd);
                        }
                        catch (ACS.SPiiPlusNET.ACSException ex)
                        {
                            temp = String.Format("?{0}", ex.ErrorCode);
                        }
                        finally
                        {
                            if (temp == null)
                            {
                                rtxtTerminal.Add($":\n");
                            }
                            else if (temp.Length > 0)
                            {
                                rtxtTerminal.Add($"{temp}\n");
                                rtxtTerminal.Add($":\n");
                            }
                        }
                    }
                }, o => true));
            }
        }

        //MotionDashboard
        
        private MotionShortcut _MotionShortcutInstance;
        private RelayCommand _RaiseMotionShortCutCommand;
        public RelayCommand RaiseMotionShortCutCommand
        {
            get
            {
                return _RaiseMotionShortCutCommand ?? (_RaiseMotionShortCutCommand = new RelayCommand(o =>
                {
                    if (_MotionShortcutInstance == null || !_MotionShortcutInstance.IsLoaded)
                    {
                        // 情況一：視窗從未建立，或者已建立但已關閉 (IsLoaded 會變為 false)
                        _MotionShortcutInstance = new MotionShortcut(_messenger);

                        // (可選) 為新視窗設定 DataContext (如果它需要 ViewModel)
                        // _motionShortCutWindowInstance.DataContext = new MotionShortCutViewModel(...);

                        // (重要) 訂閱 Closing 或 Closed 事件，以便在視窗關閉時重設 _motionShortCutWindowInstance
                        _MotionShortcutInstance.Closed += MotionShortCutWindow_Closed;
                        // 或者，如果您希望在關閉時可以取消 (例如提示儲存)，則使用 Closing 事件
                        // _motionShortCutWindowInstance.Closing += MotionShortCutWindow_Closing;

                        //_MotionShortcutInstance.Owner = System.Windows.Application.Current?.MainWindow; // 設定擁有者視窗 (可選，但良好實踐)
                        _MotionShortcutInstance.WindowStartupLocation = WindowStartupLocation.CenterOwner; // 例如，在擁有者中心啟動

                        _MotionShortcutInstance.Show();
                    }
                    else
                    {
                        // 情況二：視窗已存在且已載入 (可能被最小化或在其他視窗後面)
                        if (_MotionShortcutInstance.WindowState == WindowState.Minimized)
                        {
                            _MotionShortcutInstance.WindowState = WindowState.Normal; // 還原視窗
                        }
                        _MotionShortcutInstance.Activate(); // 將視窗帶到前景並給予焦點
                                                                  // 如果您希望每次點擊都重新顯示，即使它已經可見且未最小化，Activate() 就足夠了。
                                                                  // 如果您只想在它不可見時才 Show()，則需要更複雜的判斷。
                    }
                }, o => true));
            }
        }

        private void MotionShortCutWindow_Closed(object sender, EventArgs e)
        {
            // 當 MotionShortCutWindow 關閉時，解除事件訂閱並將引用設為 null
            if (sender is MotionShortcut closedWindow)
            {
                closedWindow.Closed -= MotionShortCutWindow_Closed;
                // closedWindow.Closing -= MotionShortCutWindow_Closing; // 如果也訂閱了 Closing
            }
            _MotionShortcutInstance = null; // 允許下次重新建立
            Console.WriteLine("MotionShortCutWindow closed and instance reset.");
        }

        private RelayCommand _TestCommand;
        public RelayCommand TestCommand
        {
            get
            {
                return _TestCommand ?? (_TestCommand = new RelayCommand(o =>
                {
                    int dIdx = (int)_acsControllerService.GetDBufferIndex();
                    List<double> _Delta_X_Array = new List<double>();
                    _Delta_X_Array.Add(0.01);
                    _Delta_X_Array.Add(0.02);
                    _Delta_X_Array.Add(0.03);
                    _acsControllerService.WriteVariable("MapZone0_CorrectionTable_", _Delta_X_Array.ToArray(), dIdx);
                }, o => true));
            }
        }

        #endregion

        private void OnConnectionStatusChanged(object sender, bool newIsConnectedStatus)
        {
            IsConnected = newIsConnectedStatus;
            if (IsConnected)
            {
                InitializePostConnection();
                _monitorTimer.Start();
            }
            else
            {
                _monitorTimer.Stop();
                // 清理或重設 ViewModel 中的狀態
                AvailableAxes.Clear();
                AvailableBuffers.Clear();
                Rpos = Fpos = Fvel = Pe = 0;
                IsMST_Moving = IsMST_InPosition = IsMST_Accelerating = IsMST_Enable = false;
                _LL = new bool[] { false, false, false, false, false, false, false, false };
                _RL = new bool[] { false, false, false, false, false, false, false, false };
                DiPort0Value = DoPort0Value = 0;
                IsProgramRunning = false;
                ProgramStatusText = "Stop";
            }
        }

        private void InitializePostConnection()
        {
            m_nTotalAxis = _acsControllerService.GetTotalAxes();
            AvailableAxes.Clear();
            for (int i = 0; i < m_nTotalAxis; i++)
            {
                AvailableAxes.Add(i);
            }
            if (AvailableAxes.Any()) AxisNo = AvailableAxes.First();

            m_nTotalBuffer = _acsControllerService.GetTotalBuffers();
            AvailableBuffers.Clear();
            for (int i = 0; i < m_nTotalBuffer; i++)
            {
                AvailableBuffers.Add(i);
            }
            if (AvailableBuffers.Any()) SelectedBufferNumber = AvailableBuffers.First();

            UpdateAxisParametersFromController(); // 載入一次選定軸的參數
        }

        private void MonitorTimer_Tick(object sender, EventArgs e)
        {
            if (!IsConnected) return;

            try
            {
                if (MotionSingleTextIsExpanded)
                {
                    ProgramBuffer currentBuffer = (ProgramBuffer)SelectedBufferNumber;
                    // 獲取程式狀態
                    m_nProgramState = _acsControllerService.GetBufferProgramState(currentBuffer);
                    IsProgramRunning = (m_nProgramState & ProgramStates.ACSC_PST_RUN) != 0;
                    ProgramStatusText = IsProgramRunning ? "Running" : "Stop";


                    // 獲取 DI/DO 狀態 (簡化為 Port 0)
                    if (_acsControllerService.ReadDigitalInputPort(0, out byte diVal))
                    {
                        DiPort0Value = diVal;
                    }
                    UpdateIOState(DiPort0Value, true);

                    if (_acsControllerService.ReadDigitalOutputPort(0, out byte doVal)) // 使用 ReadDigitalOutputPort
                    {
                        DoPort0Value = doVal;
                    }
                    UpdateIOState(DoPort0Value, false);
                }
            }
            catch (Exception ex)
            {
                // 應該記錄錯誤，而不是每次都彈出 MessageBox
                _messenger?.Send($"MonitorTimer_Tick 錯誤: {ex.Message}");
                // 可以考慮在這裡停止 Timer 或嘗試重新連接
                // _monitorTimer.Stop();
                // IsConnected = false; // 觸發狀態更新
            }
        }

        private void UpdateLimitState(int axisNo, int fault)
        {
            if (axisNo < MAX_UI_LIMIT_CNT)
            {
                if ((fault & (int)SafetyControlMasks.ACSC_SAFETY_LL) != 0)
                {
                    _LL[axisNo] = true;
                }
                else
                {
                    _LL[axisNo] = false;
                }
                OnPropertyChanged($"LL{axisNo}");
                if ((fault & (int)SafetyControlMasks.ACSC_SAFETY_RL) != 0)
                {
                    _RL[axisNo] = true;
                }
                else
                {
                    _RL[axisNo] = false;
                }
                OnPropertyChanged($"RL{axisNo}");
            }
        }

        private void UpdateIOState(int value, bool isInput)
        {
            int bitUpCnt = 0x01;

            for (int i = 0; i < MAX_UI_IO_CNT; i++)
            {
                if (isInput)
                {
                    // Input state
                    if ((value & bitUpCnt) != 0) _IN[i] = true;
                    else _IN[i] = false;
                    OnPropertyChanged($"IN{i}");
                }
                else
                {
                    // Output state
                    if ((value & bitUpCnt) != 0) _OUT[i] = true;
                    else _OUT[i] = false;
                    OnPropertyChanged($"OUT{i}");
                }

                // 0x01 => 0x02 => 0x04 => 0x08 ... increase bit number
                bitUpCnt = (0x01) << (i + 1);
            }
        }

        private void UpdateAxisParametersFromController()
        {
            if (!IsConnected || AxisNo < 0) return;
            Axis currentAxis = (Axis)AxisNo;
        }

        /// <summary>
		/// Update Motion Profile from Controller
		/// </summary>
		private void UpdateProfile()
        {
            if (IsConnected)
            {
                Vel = Math.Round(_acsControllerService.ActualVelocity((Axis)AxisNo),4);
                Acc = Math.Round(_acsControllerService.Acceleration((Axis)AxisNo), 4);
                Dec = Math.Round(_acsControllerService.Deceleration((Axis)AxisNo), 4);
                Kdec = Math.Round(_acsControllerService.KillDeceleration((Axis)AxisNo), 4);
                Jerk = Math.Round(_acsControllerService.Jerk((Axis)AxisNo), 4);
            }
        }

        public void Receive(string message)
        {
            Console.WriteLine($"[{DateTime.Now:yyyy/MM/dd HH:mm:ss.f}]{message}");
        }

        public void Receive(AxisData axisData)
        {
            _messenger?.Send($"{axisData.MotionAxis},{axisData.MotionForward}");
            if (Axis.ACSC_NONE == axisData.AxisNo)
                return;
            double lfVelocity = JogVel;
            if (axisData.MotionForward == MotionForward.Positive)
            {
                if (lfVelocity < 0) lfVelocity = lfVelocity * (-1);
            }
            else if (axisData.MotionForward == MotionForward.Negative)
            {
                if (lfVelocity > 0) lfVelocity = lfVelocity * (-1);
            }
            else
            {

            }
            switch (axisData.MotionAxis)
            {
                case MotionAxis.X:
                    {
                        if(((MotorStates)_acsControllerService.MotorStatus(AxisX) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisX);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisX, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisX, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.Y:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisY) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisY);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisY, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisY, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.Z:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisZ) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisZ);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisZ, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisZ, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.R:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisR) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisR);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisR, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisR, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.T1:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisT1) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisT1);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisT1, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisT1, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.T2:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisT2) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisT2);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisT2, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisT2, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
            }
        }

        public void Receive(AxisEventData axisEventData)
        {
            var axisData = axisEventData._AxisData;
            _messenger?.Send($"{axisEventData._msg}");
            if (null == axisData) return;
            _messenger?.Send($"{axisData.MotionAxis},{axisData.MotionForward}");

            double lfVelocity = JogVel;
            if (axisData.MotionForward == MotionForward.Positive)
            {
                if (lfVelocity < 0) lfVelocity = lfVelocity * (-1);
            }
            else if (axisData.MotionForward == MotionForward.Negative)
            {
                if (lfVelocity > 0) lfVelocity = lfVelocity * (-1);
            }
            else
            {

            }
            switch (axisData.MotionAxis)
            {
                case MotionAxis.X:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisX) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisX);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisX, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisX, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.Y:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisY) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisY);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisY, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisY, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.Z:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisZ) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisZ);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisZ, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisZ, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.R:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisR) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisR);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisR, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisR, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.T1:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisT1) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisT1);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisT1, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisT1, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
                case MotionAxis.T2:
                    {
                        if (((MotorStates)_acsControllerService.MotorStatus(AxisT2) & MotorStates.ACSC_MST_ENABLE) != 0)
                        {
                            if (axisData.MotionForward == MotionForward.Halt)
                            {
                                _acsControllerService?.HaltAxis(AxisT2);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Jog)
                            {
                                _acsControllerService?.JogAxis(AxisT2, axisData.Velocity, true);
                            }
                            else if (axisData.MotionType == MotionTypeEnum.Step)
                            {
                                _acsControllerService?.MoveToPoint(AxisT2, axisData.Position_Distance, true);
                            }
                        }
                        break;
                    }
            }
        }
    }
}
