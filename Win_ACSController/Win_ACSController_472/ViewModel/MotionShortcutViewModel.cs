using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using Win_ACSController_472.Interface;
using Win_ACSController_472.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel
{
    public class MotionShortcutViewModel : NotifyObjectBase, IRecipient<AxisData>
    { 
        private readonly IMessenger _messenger;
        public MotionShortcutViewModel(IMessenger messenger)
        {
            this._messenger = messenger;
            _messenger.Register<AxisData>(this);
        }

        public override string ModelName { get; set; } = "MotionShortcutViewModel";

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
                            IsRtPress =  IsLtPress = false;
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
    }
}
