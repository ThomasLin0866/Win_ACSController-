using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Windows.Threading;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel.ControlModel
{
    public class AxisUserControlModel : NotifyObjectBase, IRecipient<AxisEventData>
    {
        public override string ModelName { get; set; } = "AxisControlViewModel";
        public AxisUserControlModel(IMessenger messenger, IAcsControllerService acsControllerService, AxisData axisData)
        {
            if (null == messenger)
                _Messenger = WeakReferenceMessenger.Default;
            else
                _Messenger = messenger;
            this._AcsControllerService = acsControllerService;
            this.AxisData = axisData;

            _AcsControllerService.ConnectionStatusChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(IsConnected));
                if (IsConnected)
                {
                    //_monitorTimer.Start();
                    SetAxisDataAsDefault();
                }
                else
                {
                    _Messenger?.Send($"AcsControllerService 未連線");
                    //_monitorTimer.Stop();
                }
            };

            if (null != _AcsControllerService)
            {
                //IsConnected = _AcsControllerService.IsConnected;
            }
            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(6) // 與 Form1.cs 的 tmrMonitor.Interval 一致
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
            _monitorTimer.Start();
            if (IsConnected)
            {
                SetAxisDataAsDefault();
            }
            else
            {
                _Messenger?.Send($"AcsControllerService 未連線");
            }

            _Messenger.Register<AxisEventData>(this);

        }

        public void SetAxisDataAsDefault()
        {
            if (AxisData != null && Axis.ACSC_NONE != AxisData.AxisNo)
            {
                _AcsControllerService.SetAxisVelocity(AxisData.AxisNo, AxisData.Velocity, true);
                _AcsControllerService.SetAxisAcceleration(AxisData.AxisNo, AxisData.Acceleration, true);
                _AcsControllerService.SetAxisDeceleration(AxisData.AxisNo, AxisData.Deceleration, true);
                _AcsControllerService.SetAxisKillDeceleration(AxisData.AxisNo, AxisData.Kill_Deceleration, true);
                _AcsControllerService.SetAxisJerk(AxisData.AxisNo, AxisData.Jerk, true);
                _AcsControllerService.EnableAxis(AxisData.AxisNo);
            }
        }

        private void MonitorTimer_Tick(object sender, EventArgs e)
        {
            if (_isPolling || !IsConnected || null == _AcsControllerService || AxisData == null || AxisData.AxisNo == Axis.ACSC_NONE) return;

            _isPolling = true;
            try
            {
                var data = _AcsControllerService.GetCachedAxisStatus(AxisData.AxisNo);
                if (data != null) UpdateAxisInfo(data);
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

        private void UpdateAxisInfo(AxisData tmpAxis)
        {
            // 同步屬性
            SoftwareRightLimit = tmpAxis.SoftwareRightLimit;
            SoftwareLeftLimit = tmpAxis.SoftwareLeftLimit;
            RightLimit = tmpAxis.RightLimit;
            LeftLimit = tmpAxis.LeftLimit;
            IsMoving = tmpAxis.IsMoving;
            IsInPosition = tmpAxis.IsInPosition;
            IsAccelerating = tmpAxis.IsAccelerating;
            IsEnable = tmpAxis.IsEnable;
            MotorStatus = tmpAxis.MotorStatus;
            FaultStatus = tmpAxis.FaultStatus;

            string posString = tmpAxis.FeedbackPosition.ToString("F4");
            if (double.TryParse(posString, out var v))
            {
                FeedbackPosition = v;
            }
            posString = tmpAxis.ReferencePosition.ToString("F4");
            if (double.TryParse(posString, out v))
            {
                ReferencePosition = v;
            }
            posString = tmpAxis.ActualVelocity.ToString("F4");
            if (double.TryParse(posString, out v))
            {
                ActualVelocity = v;
            }
            posString = tmpAxis.PositionError.ToString("F4");
            if (double.TryParse(posString, out v))
            {
                PositionError = v;
            }
        }

        private readonly IAcsControllerService _AcsControllerService;
        private AxisData _AxisData;
        private readonly IMessenger _Messenger;
        private DispatcherTimer _monitorTimer;
        private bool _isPolling = false;

        public Axis AxisTitle { get => AxisData.AxisNo; }

        public bool IsConnected { get => _AcsControllerService != null && _AcsControllerService.IsConnected; }

        private bool _IsWriteMode = false;
        public bool IsWriteMode { get => _IsWriteMode; set { _IsWriteMode = value; OnPropertyChanged(nameof(IsWriteMode)); } }

        private string _ButtonFlipContent = "ChangeToWrite";
        public string ButtonFlipContent { get => _ButtonFlipContent; set { _ButtonFlipContent = value; OnPropertyChanged(nameof(ButtonFlipContent)); } }

        public AxisData AxisData
        {
            get => _AxisData;
            set { _AxisData = value; OnPropertyChanged(nameof(AxisData)); }
        }

        public void Receive(AxisEventData eventData)
        {
            if (eventData._Axis == Axis.ACSC_NONE || AxisData == null || eventData._Axis != AxisData.AxisNo) return;
            string msg = eventData._msg;

            switch (msg)
            {
                case "Connect":
                    {
                        //IsConnected = true;
                        _monitorTimer.Start();
                        break;
                    }
                case "Disconnect":
                    {
                        //IsConnected = false;
                        _monitorTimer.Stop();
                        break;
                    }
            }
        }

        protected void Dispose(bool disposing)
        {
            if (disposing)
            {
            }
            base.Dispose(disposing);
        }

        private RelayCommand _WriteModeCommand;
        public RelayCommand WriteModeCommand
        {
            get
            {
                return _WriteModeCommand ?? (_WriteModeCommand = new RelayCommand(o =>
                {
                    if (IsWriteMode)
                    {
                        _AcsControllerService.SetAxisVelocity(AxisData.AxisNo, AxisData.Velocity, true);
                        _AcsControllerService.SetAxisAcceleration(AxisData.AxisNo, AxisData.Acceleration, true);
                        _AcsControllerService.SetAxisDeceleration(AxisData.AxisNo, AxisData.Deceleration, true);
                        _AcsControllerService.SetAxisKillDeceleration(AxisData.AxisNo, AxisData.Kill_Deceleration, true);
                        _AcsControllerService.SetAxisJerk(AxisData.AxisNo, AxisData.Jerk, true);
                    }
                    IsWriteMode = !IsWriteMode;
                }, o => true));
            }
        }

        private bool _IsEnable = false;
        public bool IsEnable { get => _IsEnable; set { _IsEnable = value; OnPropertyChanged(nameof(IsEnable)); } }

        private bool _SoftwareRightLimit = false;
        public bool SoftwareRightLimit { get => _SoftwareRightLimit; set { _SoftwareRightLimit = value; OnPropertyChanged(nameof(SoftwareRightLimit)); } }
        private bool _SoftwareLeftLimit = false;
        public bool SoftwareLeftLimit { get => _SoftwareLeftLimit; set { _SoftwareLeftLimit = value; OnPropertyChanged(nameof(SoftwareLeftLimit)); } }
        private bool _RightLimit = false;
        public bool RightLimit { get => _RightLimit; set { _RightLimit = value; OnPropertyChanged(nameof(RightLimit)); } }
        private bool _LeftLimit = false;
        public bool LeftLimit { get => _LeftLimit; set { _LeftLimit = value; OnPropertyChanged(nameof(LeftLimit)); } }
        private bool _IsMoving = false;
        public bool IsMoving { get => _IsMoving; set { _IsMoving = value; OnPropertyChanged(nameof(IsMoving)); } }
        private bool _IsInPosition = false;
        public bool IsInPosition { get => _IsInPosition; set { _IsInPosition = value; OnPropertyChanged(nameof(IsInPosition)); } }
        private bool _IsAccelerating = false;
        public bool IsAccelerating { get => _IsAccelerating; set { _IsAccelerating = value; OnPropertyChanged(nameof(IsAccelerating)); } }
        private double _ReferencePosition = 0.0;
        public double ReferencePosition { get => _ReferencePosition; set { _ReferencePosition = value; OnPropertyChanged(nameof(ReferencePosition)); } }
        private double _FeedbackPosition = 0.0;
        public double FeedbackPosition { get => _FeedbackPosition; set { _FeedbackPosition = value; OnPropertyChanged(nameof(FeedbackPosition)); } }
        private double _ActualVelocity = 0.0;
        public double ActualVelocity { get => _ActualVelocity; set { _ActualVelocity = value; OnPropertyChanged(nameof(ActualVelocity)); } }
        private double _PositionError = 0.0;
        public double PositionError { get => _PositionError; set { _PositionError = value; OnPropertyChanged(nameof(PositionError)); } }
        private int _FaultStatus = 0;
        public int FaultStatus { get => _FaultStatus; set { _FaultStatus = value; OnPropertyChanged(nameof(FaultStatus)); } }
        private int _MotorStatus = 0;
        public int MotorStatus { get => _MotorStatus; set { _MotorStatus = value; OnPropertyChanged(nameof(MotorStatus)); } }
    }
}
