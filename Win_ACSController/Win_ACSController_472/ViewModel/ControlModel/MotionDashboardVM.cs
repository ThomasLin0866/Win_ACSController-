using System;
using System.Collections.ObjectModel;
using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel.ControlModel
{
    public class MotionDashboardVM : NotifyObjectBase, IRecipient<AxisData>
    {
        public override string ModelName { get; set; } = "MotionDashboardVM";
        private readonly IMessenger _Messenger;

        public MotionDashboardVM(IMessenger messenger, ObservableCollection<AxisData> axisDatas)
        {
            if (null == messenger)
                _Messenger = WeakReferenceMessenger.Default;
            else
                _Messenger = messenger;
            _Messenger.Register<AxisData>(this);
            _Messenger.Register<MotionTaskCommandMessage>(this, HandleMotionTaskCommandMessage);
            AxisDatas = axisDatas;
        }

        public MotionDashboardVM(IMessenger messenger)
        {
            if (null == messenger)
                _Messenger = WeakReferenceMessenger.Default;
            else
                _Messenger = messenger;
            _Messenger.Register<AxisData>(this);
            _Messenger.Register<MotionTaskCommandMessage>(this, HandleMotionTaskCommandMessage);
            AxisDatas = new ObservableCollection<AxisData>();
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.X, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Y, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Z, MotionForward = MotionForward.Halt });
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

        private int _AxisCount => _AxisDatas.Count;

        private bool[] _isPressed = new bool[8];
        public bool IsZUpPress { get => _isPressed[0]; set { _isPressed[0] = value; OnPropertyChanged(nameof(IsZUpPress)); } }
        public bool IsZDnPress { get => _isPressed[1]; set { _isPressed[1] = value; OnPropertyChanged(nameof(IsZDnPress)); } }
        public bool IsRPosPress { get => _isPressed[2]; set { _isPressed[2] = value; OnPropertyChanged(nameof(IsRPosPress)); } }
        public bool IsRNegPress { get => _isPressed[3]; set { _isPressed[3] = value; OnPropertyChanged(nameof(IsRNegPress)); } }
        public bool IsUpPress { get => _isPressed[4]; set { _isPressed[4] = value; OnPropertyChanged(nameof(IsUpPress)); } }
        public bool IsDnPress { get => _isPressed[5]; set { _isPressed[5] = value; OnPropertyChanged(nameof(IsDnPress)); } }
        public bool IsLtPress { get => _isPressed[6]; set { _isPressed[6] = value; OnPropertyChanged(nameof(IsLtPress)); } }
        public bool IsRtPress { get => _isPressed[7]; set { _isPressed[7] = value; OnPropertyChanged(nameof(IsRtPress)); } }

        public void Receive(AxisData axisData)
        {
            switch (axisData.MotionAxis)
            {
                case MotionAxis.X:
                    {
                        if (axisData.MotionForward == MotionForward.Positive)
                            IsRtPress = true;
                        else if (axisData.MotionForward == MotionForward.Negative)
                            IsLtPress = true;
                        else if (axisData.MotionForward == MotionForward.Halt)
                        {
                            IsRtPress = IsLtPress = false;
                        }
                        break;
                    }
                case MotionAxis.Y:
                    {
                        if (axisData.MotionForward == MotionForward.Positive)
                            IsUpPress = true;
                        else if (axisData.MotionForward == MotionForward.Negative)
                            IsDnPress = true;
                        else if (axisData.MotionForward == MotionForward.Halt)
                        {
                            IsUpPress = IsDnPress = false;
                        }
                        break;
                    }
                case MotionAxis.Z:
                    {
                        if (axisData.MotionForward == MotionForward.Positive)
                            IsZUpPress = true;
                        else if (axisData.MotionForward == MotionForward.Negative)
                            IsZDnPress = true;
                        else if (axisData.MotionForward == MotionForward.Halt)
                        {
                            IsZUpPress = IsZDnPress = false;
                        }
                        break;
                    }
                case MotionAxis.R:
                    {
                        if (axisData.MotionForward == MotionForward.Positive)
                            IsRPosPress = true;
                        else if (axisData.MotionForward == MotionForward.Negative)
                            IsRNegPress = true;
                        else if (axisData.MotionForward == MotionForward.Halt)
                        {
                            IsRPosPress = IsRNegPress = false;
                        }
                        break;
                    }
            }
        }

        private void HandleMotionTaskCommandMessage(object recipient, MotionTaskCommandMessage message)
        {
            var axis = message.Parameters.ContainsKey("Axis") ? (Axis)Enum.Parse(typeof(Axis), message.Parameters["Axis"]) : Axis.ACSC_NONE;
            if (Axis.ACSC_NONE == axis) return;
            int ptrAxis = -1;
            for (int i = 0; i < _AxisCount; i++)
            {
                if (axis == AxisDatas[i].AxisNo)
                {
                    ptrAxis = i;
                }
            }
            if (ptrAxis < 0) return;
            switch (message.Instruction)
            {
                case MotionTaskCommand.Halt:
                    AxisDatas[ptrAxis].MotionForward = MotionForward.Halt;
                    break;
                case MotionTaskCommand.Forward_Positive:
                    AxisDatas[ptrAxis].MotionForward = MotionForward.Positive;
                    break;
                case MotionTaskCommand.Forward_Negative:
                    AxisDatas[ptrAxis].MotionForward = MotionForward.Negative;
                    break;
            }
        }
    }
}
