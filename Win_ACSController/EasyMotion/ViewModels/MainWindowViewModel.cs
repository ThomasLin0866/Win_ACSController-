using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EasyMotion.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Windows;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace EasyMotion.ViewModels
{
    public class MainWindowViewModel : NotifyObjectBase, IRecipient<AxisData>
    {
        public MainWindowViewModel(
            IMessenger messenger,
            IEasyMotionService easyMotionService,
            EasyMotionSettingsService settingsService)
        {
            _Messenger = messenger;
            _easyMotionService = easyMotionService ?? throw new ArgumentNullException(nameof(easyMotionService));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            
            _Messenger.Register<AxisData>(this);

            _easyMotionService.AxisStatesUpdated += OnAxisStatesUpdated;
            _easyMotionService.ConnectionStateChanged += OnConnectionStateChanged;
            _easyMotionService.ErrorOccurred += OnErrorOccurred;
            _easyMotionService.BufferStatesUpdated += OnBufferStatesUpdated;
            _easyMotionService.ProgramErrorUpdated += OnProgramErrorUpdated;

            _settingsService = new EasyMotionSettingsService();

            InitializeMotionControls();
            InitializeProgramBuffers();
            LoadSettings();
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
                        NormalizeAxisNames();
                        if (!ValidateAxisMapping())
                        {
                            _Messenger?.Send("Axis mapping 重複，X/Y/Z/R 不可重複指定。");
                            return;
                        }
                        SyncMotionAxisInverseSettings();
                        SaveSettings();
                        OptionPageIndex = 0;
                        break;
                }
            });

            GoCommand = new RelayCommand<string>(flag =>
            {
                if (string.IsNullOrWhiteSpace(flag) || !_easyMotionService.IsConnected)
                    return;

                var axisX = GetMappedAxisByName("X");
                var axisY = GetMappedAxisByName("Y");
                var axisZ = GetMappedAxisByName("Z");
                var axisR = GetMappedAxisByName("R");

                switch (flag)
                {
                    case "RelatePos1":
                        if (axisX != Axis.ACSC_NONE) _easyMotionService.MoveRelative(axisX, RelatePos1_0);
                        if (axisY != Axis.ACSC_NONE) _easyMotionService.MoveRelative(axisY, RelatePos1_1);
                        if (axisZ != Axis.ACSC_NONE) _easyMotionService.MoveRelative(axisZ, RelatePos1_2);
                        if (axisR != Axis.ACSC_NONE) _easyMotionService.MoveRelative(axisR, RelatePos1_3);
                        break;

                    case "RelatePos2":
                        if (axisX != Axis.ACSC_NONE) _easyMotionService.MoveRelative(axisX, RelatePos2_0);
                        if (axisY != Axis.ACSC_NONE) _easyMotionService.MoveRelative(axisY, RelatePos2_1);
                        if (axisZ != Axis.ACSC_NONE) _easyMotionService.MoveRelative(axisZ, RelatePos2_2);
                        if (axisR != Axis.ACSC_NONE) _easyMotionService.MoveRelative(axisR, RelatePos2_3);
                        break;

                    case "AbsPos1":
                        if (axisX != Axis.ACSC_NONE) _easyMotionService.MoveAbsolute(axisX, AbsPos1_0);
                        if (axisY != Axis.ACSC_NONE) _easyMotionService.MoveAbsolute(axisY, AbsPos1_1);
                        if (axisZ != Axis.ACSC_NONE) _easyMotionService.MoveAbsolute(axisZ, AbsPos1_2);
                        if (axisR != Axis.ACSC_NONE) _easyMotionService.MoveAbsolute(axisR, AbsPos1_3);
                        break;

                    case "AbsPos2":
                        if (axisX != Axis.ACSC_NONE) _easyMotionService.MoveAbsolute(axisX, AbsPos2_0);
                        if (axisY != Axis.ACSC_NONE) _easyMotionService.MoveAbsolute(axisY, AbsPos2_1);
                        if (axisZ != Axis.ACSC_NONE) _easyMotionService.MoveAbsolute(axisZ, AbsPos2_2);
                        if (axisR != Axis.ACSC_NONE) _easyMotionService.MoveAbsolute(axisR, AbsPos2_3);
                        break;
                }
            });

            ExitCommand = new RelayCommand(() =>
            {
                SaveSettings();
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

            SetCommand = new RelayCommand<string>(flag =>
            {
                if (string.IsNullOrWhiteSpace(flag) || !_easyMotionService.IsConnected)
                    return;
                if (flag == "AbsPos1")
                {
                    AbsPos1_0 = double.Parse(AxisPos0);
                    AbsPos1_1 = double.Parse(AxisPos1);
                    AbsPos1_2 = double.Parse(AxisPos2);
                    AbsPos1_3 = double.Parse(AxisPos3);
                }
                else if (flag == "AbsPos2")
                {
                    AbsPos2_0 = double.Parse(AxisPos0);
                    AbsPos2_1 = double.Parse(AxisPos1);
                    AbsPos2_2 = double.Parse(AxisPos2);
                    AbsPos2_3 = double.Parse(AxisPos3);
                }
            });
        }

        private void InitializeMotionControls()
        {
            AxisSettings.Clear();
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
                AxisSettings.Add(new AxisSettingItemViewModel
                {
                    Index = index,
                    AxisNo = index,
                    Name = axisName,
                    IsEnabled = false,
                    IsReverse = false,
                    EnabledAxisCommand = new RelayCommand(() =>
                    {
                        var item = AxisSettings[index];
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
                    ReverseAxisCommand = new RelayCommand(() =>
                    {
                        var item = AxisSettings[index];
                        if (item == null || !IsConnected)
                            return;

                        // TODO: 後續接入 axis reverse 邏輯
                        SyncMotionAxisInverseSettings();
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

            SyncMotionAxisInverseSettings();
        }

        private void InitializeProgramBuffers()
        {
            ProgramBuffers.Clear();

            for (int i = 0; i <= 9; i++)
            {
                int bufferIndex = i;

                ProgramBuffers.Add(new ProgramBufferItemViewModel
                {
                    BufferIndex = bufferIndex,
                    DisplayName = $"Buffer{bufferIndex}",
                    IsRunning = false,
                    ErrorMessage = string.Empty,
                    RunStopCommand = new RelayCommand(() =>
                    {
                        if (!IsConnected)
                            return;

                        try
                        {
                            var buffer = (ProgramBuffer)bufferIndex;
                            var state = _easyMotionService.GetProgramState(buffer);

                            bool isRunning =
                                (((int)state & (int)ProgramStates.ACSC_PST_RUN) != 0) ||
                                (((int)state & (int)ProgramStates.ACSC_PST_SUSPEND) != 0);

                            if (isRunning)
                                _easyMotionService.StopBufferProgram(buffer);
                            else
                                _easyMotionService.RunBufferProgram(buffer);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send($"ProgramBuffer{bufferIndex} Run/Stop failed: {ex.Message}");
                        }
                    }),
                    CompileCommand = new RelayCommand(() =>
                    {
                        if (!IsConnected)
                            return;
                        try
                        {
                            var buffer = (ProgramBuffer)bufferIndex;
                            _easyMotionService.CompileBuffer(buffer);
                        }
                        catch (Exception ex)
                        {
                            _Messenger?.Send($"ProgramBuffer{bufferIndex} Compile failed: {ex.Message}");
                        }
                    })
                });
            }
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
                if (axisData.MotionType == MotionTypeEnum.Jog)
                {
                    _easyMotionService.HaltAxis(axis);
                }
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

        private void OnAxisStatesUpdated(IReadOnlyList<Models.EasyAxisState> states)
        {
            if (states == null)
                return;

            Application.Current?.Dispatcher.Invoke(() =>
            {
                foreach (var state in states)
                {
                    var mapping = AxisSettings.FirstOrDefault(a => a.AxisNo == (int)state.AxisNo);
                    if (mapping == null || string.IsNullOrWhiteSpace(mapping.Name))
                        continue;

                    string axisName = mapping.Name.Trim().ToUpperInvariant();

                    switch (axisName)
                    {
                        case "X":
                            AxisPos0 = state.FeedbackPosition.ToString("F4");
                            break;
                        case "Y":
                            AxisPos1 = state.FeedbackPosition.ToString("F4");
                            break;
                        case "Z":
                            AxisPos2 = state.FeedbackPosition.ToString("F4");
                            break;
                        case "R":
                            AxisPos3 = state.FeedbackPosition.ToString("F4");
                            break;
                    }

                    mapping.IsEnabled = state.IsEnabled;
                }
            });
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
            Application.Current?.Dispatcher.Invoke(() =>
            {
                LastErrorMessage = message ?? string.Empty;
            });
        }

        private void OnBufferStatesUpdated(IReadOnlyDictionary<int, ProgramStates> states)
        {
            if (states == null) return;

            Application.Current?.Dispatcher.Invoke(() =>
            {
                foreach (var item in ProgramBuffers)
                {
                    if (!states.TryGetValue(item.BufferIndex, out var state))
                        continue;

                    item.IsRunning =
                        (((int)state & (int)ProgramStates.ACSC_PST_RUN) != 0) ||
                        (((int)state & (int)ProgramStates.ACSC_PST_SUSPEND) != 0);

                    item.ErrorMessage = _easyMotionService.GetProgramError((ProgramBuffer)item.BufferIndex);
                }
            });
        }

        private void OnProgramErrorUpdated(string message)
        {
            _Messenger?.Send(message);
        }

        #endregion

        #region Fields

        private readonly IMessenger _Messenger;
        private readonly IEasyMotionService _easyMotionService;
        private readonly EasyMotionSettingsService _settingsService;
        private ObservableCollection<AxisSettingItemViewModel> _AxisSettings = new ObservableCollection<AxisSettingItemViewModel>();
        private ObservableCollection<ProgramBufferItemViewModel> _ProgramBuffers = new ObservableCollection<ProgramBufferItemViewModel>();

        private int _OptionPageIndex = 0;
        private string _IP = "10.0.0.100";
        private int _Port = 701;

        private ObservableCollection<AxisData> _MotionAxisDatas = new ObservableCollection<AxisData>();
        private MotionTypeEnum _SelectedMotionType = MotionTypeEnum.Step;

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

        private string _LastErrorMessage = string.Empty;
        private string _Title = $"EasyMotion ver{Assembly.GetExecutingAssembly().GetName().Version}";

        #endregion

        #region Properties

        public MotionTypeEnum SelectedMotionType
        {
            get => _SelectedMotionType;
            set
            {
                if (SetProperty(ref _SelectedMotionType, value))
                {
                    OnPropertyChanged(nameof(IsStepMode));
                    OnPropertyChanged(nameof(IsJogMode));
                }
            }
        }

        public bool IsStepMode
        {
            get => SelectedMotionType == MotionTypeEnum.Step;
            set
            {
                if (value)
                    SelectedMotionType = MotionTypeEnum.Step;
            }
        }

        public bool IsJogMode
        {
            get => SelectedMotionType == MotionTypeEnum.Jog;
            set
            {
                if (value)
                    SelectedMotionType = MotionTypeEnum.Jog;
            }
        }

        public string LastErrorMessage { get => _LastErrorMessage; set => SetProperty(ref _LastErrorMessage, value); }

        public string Title { get => _Title; set => SetProperty(ref _Title, value); }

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

        public ObservableCollection<AxisSettingItemViewModel> AxisSettings
        {
            get => _AxisSettings;
            set => SetProperty(ref _AxisSettings, value);
        }

        public ObservableCollection<ProgramBufferItemViewModel> ProgramBuffers
        {
            get => _ProgramBuffers;
            set => SetProperty(ref _ProgramBuffers, value);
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
        public RelayCommand<string> SetCommand { get; private set; }

        #endregion

        #region Helpers

        private Axis GetMappedAxisByName(string axisName)
        {
            if (string.IsNullOrWhiteSpace(axisName))
                return Axis.ACSC_NONE;

            var item = AxisSettings.FirstOrDefault(a =>
                !string.IsNullOrWhiteSpace(a.Name) &&
                string.Equals(a.Name.Trim(), axisName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (item == null)
                return Axis.ACSC_NONE;

            return GetAxisByNo(item.AxisNo);
        }

        private Axis MapMotionAxis(MotionAxis motionAxis)
        {
            switch (motionAxis)
            {
                case MotionAxis.X:
                    return GetMappedAxisByName("X");
                case MotionAxis.Y:
                    return GetMappedAxisByName("Y");
                case MotionAxis.Z:
                    return GetMappedAxisByName("Z");
                case MotionAxis.R:
                    return GetMappedAxisByName("R");
                default:
                    return Axis.ACSC_NONE;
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

        private void NormalizeAxisNames()
        {
            foreach (var item in AxisSettings)
            {
                if (string.IsNullOrWhiteSpace(item.Name))
                {
                    item.Name = string.Empty;
                    continue;
                }

                string name = item.Name.Trim().ToUpperInvariant();
                if (name == "X" || name == "Y" || name == "Z" || name == "R")
                    item.Name = name;
                else
                    item.Name = string.Empty;
            }
        }

        private bool ValidateAxisMapping()
        {
            var used = AxisSettings
                .Where(a => !string.IsNullOrWhiteSpace(a.Name))
                .Select(a => a.Name.Trim().ToUpperInvariant())
                .ToList();

            return used.Count == used.Distinct().Count();
        }

        private void SyncMotionAxisInverseSettings()
        {
            foreach (var motionAxis in MotionAxisDatas)
            {
                switch (motionAxis.MotionAxis)
                {
                    case MotionAxis.X:
                        motionAxis.IsInverse = AxisSettings.FirstOrDefault(a => string.Equals(a.Name, "X", StringComparison.OrdinalIgnoreCase))?.IsReverse ?? false;
                        break;
                    case MotionAxis.Y:
                        motionAxis.IsInverse = AxisSettings.FirstOrDefault(a => string.Equals(a.Name, "Y", StringComparison.OrdinalIgnoreCase))?.IsReverse ?? false;
                        break;
                    case MotionAxis.Z:
                        motionAxis.IsInverse = AxisSettings.FirstOrDefault(a => string.Equals(a.Name, "Z", StringComparison.OrdinalIgnoreCase))?.IsReverse ?? false;
                        break;
                    case MotionAxis.R:
                        motionAxis.IsInverse = AxisSettings.FirstOrDefault(a => string.Equals(a.Name, "R", StringComparison.OrdinalIgnoreCase))?.IsReverse ?? false;
                        break;
                }
            }
        }

        private void LoadSettings()
        {
            var settings = _settingsService.Load();
            if (settings == null)
                return;

            IP = settings.IP;
            Port = settings.Port;

            SelectedMotionType = settings.SelectedMotionType;
            Step01 = settings.Step01;
            Step23 = settings.Step23;
            Vel01 = settings.Vel01;
            Vel23 = settings.Vel23;

            AbsPos1_0 = settings.AbsPos1_0;
            AbsPos1_1 = settings.AbsPos1_1;
            AbsPos1_2 = settings.AbsPos1_2;
            AbsPos1_3 = settings.AbsPos1_3;
            AbsPos2_0 = settings.AbsPos2_0;
            AbsPos2_1 = settings.AbsPos2_1;
            AbsPos2_2 = settings.AbsPos2_2;
            AbsPos2_3 = settings.AbsPos2_3;
            RelatePos1_0 = settings.RelatePos1_0;
            RelatePos1_1 = settings.RelatePos1_1;
            RelatePos1_2 = settings.RelatePos1_2;
            RelatePos1_3 = settings.RelatePos1_3;
            RelatePos2_0 = settings.RelatePos2_0;
            RelatePos2_1 = settings.RelatePos2_1;
            RelatePos2_2 = settings.RelatePos2_2;
            RelatePos2_3 = settings.RelatePos2_3;

            if (settings.AxisSettings != null && settings.AxisSettings.Count > 0)
            {
                foreach (var cfg in settings.AxisSettings)
                {
                    var item = AxisSettings.FirstOrDefault(a => a.Index == cfg.Index);
                    if (item == null)
                        continue;

                    item.AxisNo = cfg.AxisNo;
                    item.Name = cfg.Name ?? string.Empty;
                    item.IsReverse = cfg.IsReverse;
                }
            }

            NormalizeAxisNames();
            SyncMotionAxisInverseSettings();
        }

        private void SaveSettings()
        {
            var settings = new Models.EasyMotionSettings
            {
                IP = this.IP,
                Port = this.Port,
                SelectedMotionType = this.SelectedMotionType,
                Step01 = this.Step01,
                Step23 = this.Step23,
                Vel01 = this.Vel01,
                Vel23 = this.Vel23,
                AbsPos1_0 = this.AbsPos1_0,
                AbsPos1_1 = this.AbsPos1_1,
                AbsPos1_2 = this.AbsPos1_2,
                AbsPos1_3 = this.AbsPos1_3,
                AbsPos2_0 = this.AbsPos2_0,
                AbsPos2_1 = this.AbsPos2_1,
                AbsPos2_2 = this.AbsPos2_2,
                AbsPos2_3 = this.AbsPos2_3,
                RelatePos1_0 = this.RelatePos1_0,
                RelatePos1_1 = this.RelatePos1_1,
                RelatePos1_2 = this.RelatePos1_2,
                RelatePos1_3 = this.RelatePos1_3,
                RelatePos2_0 = this.RelatePos2_0,
                RelatePos2_1 = this.RelatePos2_1,
                RelatePos2_2 = this.RelatePos2_2,
                RelatePos2_3 = this.RelatePos2_3,
                AxisSettings = AxisSettings.Select(a => new Models.AxisSettingConfig
                {
                    Index = a.Index,
                    AxisNo = a.AxisNo,
                    Name = a.Name,
                    IsReverse = a.IsReverse
                }).ToList()
            };

            _settingsService.Save(settings);
        }

        #endregion
    }
}
