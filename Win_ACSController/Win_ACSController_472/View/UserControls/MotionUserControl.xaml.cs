using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Messaging;
using Win_ACSController_472.Model;

namespace Win_ACSController_472.View.UserControls
{
    /// <summary>
    /// MotionUserControl.xaml 的互動邏輯
    /// </summary>
    public partial class MotionUserControl : UserControl
    {
        private IMessenger _messenger;
        public MotionUserControl()
        {
            InitializeComponent();
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.X, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Y, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Z, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.R, MotionForward = MotionForward.Halt });
            _activeKeyboardControlledAxis = new AxisData() { MotionAxis = MotionAxis.None, MotionForward = MotionForward.Halt };
        }

        public MotionUserControl(IMessenger messenger)
        {
            InitializeComponent();
            _messenger = messenger;
            _activeKeyboardControlledAxis = new AxisData() { MotionAxis = MotionAxis.None, MotionForward = MotionForward.Halt };
        }

        public void SetMessenger(IMessenger messenger)
        {
            this._messenger = messenger;
        }

        #region DependencyProperty

        public static readonly DependencyProperty MotionTypeProperty =
               DependencyProperty.Register(
                   "MotionType",
                   typeof(MotionTypeEnum),
                   typeof(MotionUserControl),
                   new PropertyMetadata(MotionTypeEnum.None, OnMotionTypePropertyChanged));

        public MotionTypeEnum MotionType
        {
            get { return (MotionTypeEnum)GetValue(MotionTypeProperty); }
            set { SetValue(MotionTypeProperty, value); }
        }

        private static void OnMotionTypePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MotionUserControl control)
            {
                MotionTypeEnum newValue = (MotionTypeEnum)e.NewValue;
            }
        }

        #endregion

        public ObservableCollection<AxisData> AxisDatas { get; } = new ObservableCollection<AxisData>();
        private AxisData _activeKeyboardControlledAxis;

        private void Motion_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            Button radio = sender as Button;
            if (radio == null) return;
            if (_activeKeyboardControlledAxis.MotionAxis != MotionAxis.None) return;
            string toolTipContent = radio.ToolTip as string;

            AxisEventData axisEventData = new AxisEventData() { _msg = "Motion" };
            axisEventData._AxisData = new AxisData() { MotionType = MotionType };
            if (toolTipContent == "ZUp")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Z;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "ZDn")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Z;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "RPos")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.R;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "RNeg")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.R;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Up")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Y;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Dn")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Y;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Rt")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.X;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Lt")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.X;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }

            if (axisEventData._AxisData.MotionAxis != MotionAxis.None && axisEventData._AxisData.MotionForward != MotionForward.Halt)
            {
                var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisEventData._AxisData.MotionAxis && cell.MotionForward == MotionForward.Halt);
                if (null != tmp)
                {
                    tmp.MotionForward = axisEventData._AxisData.MotionForward;
                    _activeKeyboardControlledAxis = axisEventData._AxisData;
                    _messenger?.Send(axisEventData._AxisData);
                }
            }
        }

        private void Motion_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            Button radio = sender as Button;
            if (radio == null) return;

            if (_activeKeyboardControlledAxis.MotionAxis == MotionAxis.None) return;
            string toolTipContent = radio.ToolTip as string;

            AxisEventData axisEventData = new AxisEventData() { _msg = "Motion" };
            axisEventData._AxisData = new AxisData() { MotionType = MotionType };
            if (toolTipContent == "ZUp")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Z;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "ZDn")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Z;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "RPos")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.R;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "RNeg")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.R;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Up")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Y;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Dn")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Y;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Rt")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.X;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Lt")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.X;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }

            if (axisEventData._AxisData.MotionAxis != MotionAxis.None && axisEventData._AxisData.MotionForward != MotionForward.Halt)
            {
                if (_activeKeyboardControlledAxis.MotionAxis == axisEventData._AxisData.MotionAxis && _activeKeyboardControlledAxis.MotionForward == axisEventData._AxisData.MotionForward)
                {
                    var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisEventData._AxisData.MotionAxis && cell.MotionForward != MotionForward.Halt);
                    if (null != tmp)
                    {
                        tmp.MotionForward = axisEventData._AxisData.MotionForward = MotionForward.Halt;
                        _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                        _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                        _messenger?.Send(axisEventData._AxisData);
                    }
                }
            }
        }
    }
}
