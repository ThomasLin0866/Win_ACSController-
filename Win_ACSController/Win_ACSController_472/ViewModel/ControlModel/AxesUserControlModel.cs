using System;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Messaging;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel.ControlModel
{
    public class AxesUserControlModel : NotifyObjectBase, IRecipient<AxisEventData>
    {
        public override string ModelName { get; set; } = "AxesUserControlModel";
        public AxesUserControlModel(IMessenger messenger, IAcsControllerService acsControllerService, AxisData[] axisData)
        {
            this._messenger = messenger;
            this._AcsControllerService = acsControllerService;
            this._AxisDatas = axisData;
            AxesCount = axisData.Length;
            IsWriteable = false;

            _messenger.Register<AxisEventData>(this);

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
                for (int i = 0; i < AxesCount; i++)
                {
                    var tmpAxis = _AxisDatas[i];
                    var allStatus = _AcsControllerService.GetAxisStatus(tmpAxis.AxisNo);
                    if (null == allStatus) return;
                    tmpAxis.MotorStates = allStatus.MotorStates;
                    tmpAxis.IsMoving = _AcsControllerService.IsMoving(tmpAxis.AxisNo);
                    tmpAxis.IsInPosition = _AcsControllerService.IsInPosition(tmpAxis.AxisNo);
                    tmpAxis.IsAccelerating = _AcsControllerService.IsAccelerating(tmpAxis.AxisNo);
                    tmpAxis.IsEnable = _AcsControllerService.IsEnabled(tmpAxis.AxisNo);

                    tmpAxis.ReferencePosition = Math.Round(_AcsControllerService.ReferencePosition(tmpAxis.AxisNo), 4);
                    tmpAxis.FeedbackPosition = Math.Round(_AcsControllerService.FeedbackPosition(tmpAxis.AxisNo), 4);
                    tmpAxis.ActualVelocity = Math.Round(_AcsControllerService.ActualVelocity(tmpAxis.AxisNo), 4);
                    tmpAxis.PositionError = Math.Round(_AcsControllerService.PositionError(tmpAxis.AxisNo), 4);
                    tmpAxis.FaultStatus = _AcsControllerService.FaultStatus(tmpAxis.AxisNo);

                    if (!tmpAxis.IsWriteable)
                    {
                        tmpAxis.Velocity = Math.Round(_AcsControllerService.ActualVelocity(tmpAxis.AxisNo), 4);
                        tmpAxis.Acceleration = Math.Round(_AcsControllerService.Acceleration(tmpAxis.AxisNo), 4);
                        tmpAxis.Deceleration = Math.Round(_AcsControllerService.Deceleration(tmpAxis.AxisNo), 4);
                        tmpAxis.Kill_Deceleration = Math.Round(_AcsControllerService.KillDeceleration(tmpAxis.AxisNo), 4);
                        tmpAxis.Jerk = Math.Round(_AcsControllerService.Jerk(tmpAxis.AxisNo), 4);
                        if (i == 0)
                        {
                            OnPropertyChanged(nameof(AxisDataX));
                        }
                        else if (i == 1)
                        {
                            OnPropertyChanged(nameof(AxisDataY0));
                        }
                        else if (i == 2)
                        {
                            OnPropertyChanged(nameof(AxisDataY1));
                        }
                        else if (i == 4)
                        {
                            OnPropertyChanged(nameof(AxisDataR));
                        }
                        else if (i == 5)
                        {
                            OnPropertyChanged(nameof(AxisDataZ));
                        }
                    }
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

        #region Fields

        private readonly IAcsControllerService _AcsControllerService;
        private AxisData[] _AxisDatas;
        private readonly IMessenger _messenger;
        private DispatcherTimer _monitorTimer;
        private bool _IsConnected = false;
        private int _AxesCount = 0;
        private int _ShowMode = 0;
        private bool _IsWriteable = false;

        #endregion;


        #region Properties

        public bool IsConnected { get => _IsConnected; set { _IsConnected = value; OnPropertyChanged(nameof(IsConnected)); } }
        public bool IsWriteable { get => _IsWriteable; set { _IsWriteable = value; OnPropertyChanged(nameof(IsWriteable)); OnPropertyChanged(nameof(ButtonFlipContent)); } }
        public int AxesCount { get => _AxesCount; set { _AxesCount = value; OnPropertyChanged(nameof(AxesCount)); } }
        public int ShowMode { get => _ShowMode; set { _ShowMode = value; OnPropertyChanged(nameof(ShowMode)); } }
        public string ButtonFlipContent { get => IsWriteable ? "ChangeToRead" : "ChangeToWrite"; }

        public AxisData AxisDataX { get => _AxisDatas[0]; set { _AxisDatas[0] = value; OnPropertyChanged(nameof(AxisDataX)); } }
        public AxisData AxisDataY0 { get => _AxisDatas[1]; set { _AxisDatas[1] = value; OnPropertyChanged(nameof(AxisDataY0)); } }
        public AxisData AxisDataY1 { get => _AxisDatas[2]; set { _AxisDatas[2] = value; OnPropertyChanged(nameof(AxisDataY1)); } }
        public AxisData AxisDataZ { get => _AxisDatas[3]; set { _AxisDatas[3] = value; OnPropertyChanged(nameof(AxisDataZ)); } }
        public AxisData AxisDataR { get => _AxisDatas[4]; set { _AxisDatas[4] = value; OnPropertyChanged(nameof(AxisDataR)); } }

        #endregion

        #region Relay Command

        private RelayCommand _ChangeWriteModeCommand;
        public RelayCommand ChangeWriteModeCommand
        {
            get
            {
                return _ChangeWriteModeCommand ?? (_ChangeWriteModeCommand = new RelayCommand(o =>
                {
                    IsWriteable = !IsWriteable;
                }, o => true));
            }
        }

        private RelayCommand _WriteModeCommand;
        public RelayCommand WriteModeCommand
        {
            get
            {
                return _WriteModeCommand ?? (_WriteModeCommand = new RelayCommand(o =>
                {
                    if (IsWriteable)
                    {
                        if (IsWriteable)
                        {
                            for (int i = 0; i < AxesCount; i++)
                            {
                                var tmpAxis = _AxisDatas[i];
                                _AcsControllerService.SetAxisVelocity(tmpAxis.AxisNo, tmpAxis.Velocity, true);
                                _AcsControllerService.SetAxisAcceleration(tmpAxis.AxisNo, tmpAxis.Acceleration, true);
                                _AcsControllerService.SetAxisDeceleration(tmpAxis.AxisNo, tmpAxis.Deceleration, true);
                                _AcsControllerService.SetAxisKillDeceleration(tmpAxis.AxisNo, tmpAxis.Kill_Deceleration, true);
                                _AcsControllerService.SetAxisJerk(tmpAxis.AxisNo, tmpAxis.Jerk, true);
                            }
                        }
                    }
                }, o => true));
            }
        }

        #endregion

        public void Receive(AxisEventData eventData)
        {
            //if (eventData._Axis != AxisData.AxisNo) return;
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
    }
}
