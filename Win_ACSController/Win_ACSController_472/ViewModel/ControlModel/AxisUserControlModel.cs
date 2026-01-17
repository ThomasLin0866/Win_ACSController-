using System;
using System.Windows.Threading;
using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel.ControlModel
{
    public class AxisUserControlModel : NotifyObjectBase, IRecipient<AxisEventData>
    {
        public override string ModelName { get; set; } = "AxisControlViewModel";
        public AxisUserControlModel(IMessenger messenger, AcsControllerService acsControllerService, AxisData axisData)
        {
            if (null == messenger)
                _Messenger = WeakReferenceMessenger.Default;
            else
                _Messenger = messenger;
            this._AcsControllerService = acsControllerService;
            this.AxisData = axisData;

            _Messenger.Register<AxisEventData>(this);

            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(6) // 與 Form1.cs 的 tmrMonitor.Interval 一致
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
        }

        private void MonitorTimer_Tick(object sender, EventArgs e)
        {
            if (!IsConnected) return;

            try
            {
                var allStatus = _AcsControllerService.GetCombinedStatus(AxisData.AxisNo);
                if (null == allStatus) return;
                AxisData.MotorStates = allStatus.MotorStates;
                AxisData.IsMoving = allStatus.IsMoving;
                AxisData.IsInPosition = allStatus.IsInPosition;
                AxisData.IsAccelerating = allStatus.IsAccelerating;
                AxisData.IsEnable = allStatus.IsEnable;

                AxisData.ReferencePosition = Math.Round(allStatus.ReferencePosition, 4);
                AxisData.FeedbackPosition = Math.Round(allStatus.FeedbackPosition, 4);
                AxisData.ActualVelocity = Math.Round(allStatus.ActualVelocity, 4);
                AxisData.PositionError = Math.Round(allStatus.PositionError, 4);
                AxisData.AxisFaultStatus = allStatus.AxisFaultStatus;

                if (!IsWriteMode)
                {
                    AxisData.Velocity = Math.Round(_AcsControllerService.GetAxisVelocity(AxisData.AxisNo), 4);
                    AxisData.Acceleration = Math.Round(_AcsControllerService.GetAxisAcceleration(AxisData.AxisNo), 4);
                    AxisData.Deceleration = Math.Round(_AcsControllerService.GetAxisDeceleration(AxisData.AxisNo), 4);
                    AxisData.Kill_Deceleration = Math.Round(_AcsControllerService.GetAxisKillDeceleration(AxisData.AxisNo), 4);
                    AxisData.Jerk = Math.Round(_AcsControllerService.GetAxisJerk(AxisData.AxisNo), 4);
                    OnPropertyChanged(nameof(AxisData));
                }
            }
            catch (Exception ex)
            {
                // 應該記錄錯誤，而不是每次都彈出 MessageBox
                _Messenger?.Send($"MonitorTimer_Tick 錯誤: {ex.Message}");
                // 可以考慮在這裡停止 Timer 或嘗試重新連接
                // _monitorTimer.Stop();
                // IsConnected = false; // 觸發狀態更新
            }
        }

        private AcsControllerService _AcsControllerService;
        private AxisData _AxisData;
        private readonly IMessenger _Messenger;
        private DispatcherTimer _monitorTimer;
        private MotorStates m_nMotorState { get; set; }
        private object m_objReadVar = null;

        public Axis AxisTitle { get => AxisData.AxisNo; }

        private bool _IsConnected = false;
        public bool IsConnected { get => _IsConnected; set { _IsConnected = value; OnPropertyChanged(nameof(IsConnected)); } }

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
            if (eventData._Axis != AxisData.AxisNo) return;
            string msg = eventData._msg;

            switch (msg)
            {
                case "Connect":
                    {
                        IsConnected = true;
                        _monitorTimer.Start();
                        break;
                    }
                case "Disconnect":
                    {
                        IsConnected = false;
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
    }
}
