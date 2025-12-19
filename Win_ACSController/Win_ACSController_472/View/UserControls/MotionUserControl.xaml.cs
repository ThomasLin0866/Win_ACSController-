using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Win_ACSController_472.Model;
using Win_ACSController_472.ViewModel.ControlModel;

namespace Win_ACSController_472.View.UserControls
{
    public class MotionTypeToPressPropertyConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2 || values[0] == null || values[1] == null || parameter == null)
                return false;

            var motionType = (MotionTypeEnum)values[0];
            var vm = values[1];
            var baseProp = parameter as string; // 例如 "IsFarPress"

            var propName = baseProp + (motionType == MotionTypeEnum.Jog ? "_Jog" : "_Step");
            var prop = vm.GetType().GetProperty(propName);
            return prop?.GetValue(vm);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// MotionUserControl.xaml 的互動邏輯
    /// </summary>
    public partial class MotionUserControl : UserControl
    {
        private IMessenger _Messenger;
        private MotionUserControlModel _ViewModel;

        public MotionUserControl()
        {
            InitializeComponent();
            _Messenger = WeakReferenceMessenger.Default;
            _ViewModel = new MotionUserControlModel(_Messenger);
            this.DataContext = _ViewModel;
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.X, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Y, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Z, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.R, MotionForward = MotionForward.Halt });
            AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.T1, MotionForward = MotionForward.Halt });
            //AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.T2, MotionForward = MotionForward.Halt });
            _activeKeyboardControlledAxis = new AxisData() { MotionAxis = MotionAxis.None, MotionForward = MotionForward.Halt };
        }

        public MotionUserControl(IMessenger messenger)
        {
            InitializeComponent();
            _Messenger = messenger;
            _ViewModel = new MotionUserControlModel(_Messenger);
            this.DataContext = _ViewModel;
            _activeKeyboardControlledAxis = new AxisData() { MotionAxis = MotionAxis.None, MotionForward = MotionForward.Halt };
        }

        public void SetMessenger(IMessenger messenger)
        {
            _Messenger = messenger;
        }

        public void SetAxisDatas(ObservableCollection<AxisData> axisDatas)
        {
            AxisDatas = axisDatas;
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

        //private bool _InverseDirection_X = false;
        //private bool _InverseDirection_Y = false;
        //private bool _InverseDirection_Z = false;
        //private bool _InverseDirection_R = false;

        //public bool InverseDirection_X
        //{
        //    get { return _InverseDirection_X; }
        //    set { _InverseDirection_X = value; }
        //}
        //public bool InverseDirection_Y
        //{
        //    get { return _InverseDirection_Y; }
        //    set { _InverseDirection_Y = value; }
        //}
        //public bool InverseDirection_Z
        //{
        //    get { return _InverseDirection_Z; }
        //    set { _InverseDirection_Z = value; }
        //}
        //public bool InverseDirection_R
        //{
        //    get { return _InverseDirection_R; }
        //    set { _InverseDirection_R = value; }
        //}

        public ObservableCollection<AxisData> AxisDatas { get; set; } = new ObservableCollection<AxisData>();
        private AxisData _activeKeyboardControlledAxis;

        private void Motion_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            Button radio = sender as Button;
            if (radio == null) return;
            if (_activeKeyboardControlledAxis.MotionAxis != MotionAxis.None) return;
            string toolTipContent = radio.ToolTip as string;

            AxisEventData axisEventData = new AxisEventData() { _msg = "Motion" };
            axisEventData._AxisData = new AxisData() { MotionType = MotionType };
            AxisData axisData = null;
            if (toolTipContent == "Up")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Z;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Dn")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Z;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "RPos")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.R;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "RNeg")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.R;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Far")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Y;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Near")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Y;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Rt")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.X;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Lt")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.X;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "T1Pos")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.T1;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "T1Neg")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.T1;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "T2Pos")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.T2;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "T2Neg")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.T2;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }

            if (axisEventData._AxisData.MotionAxis != MotionAxis.None && axisEventData._AxisData.MotionForward != MotionForward.Halt)
            {
                var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisEventData._AxisData.MotionAxis && cell.MotionForward == MotionForward.Halt);
                if (null != tmp)
                {
                    tmp.MotionForward = axisEventData._AxisData.MotionForward;
                    _activeKeyboardControlledAxis = axisEventData._AxisData;
                    _Messenger?.Send(axisEventData._AxisData);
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
            AxisData axisData = null;
            if (toolTipContent == "Up")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Z;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Dn")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Z;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "RPos")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.R;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "RNeg")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.R;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Far")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Y;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Near")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.Y;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Rt")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.X;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Lt")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.X;
                axisData = AxisDatas.FirstOrDefault(a => a.MotionAxis == axisEventData._AxisData.MotionAxis);
                if (null != axisData && axisData.IsInverse)
                    axisEventData._AxisData.MotionForward = MotionForward.Positive;
                else
                    axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "T1Pos")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.T1;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "T1Neg")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.T1;
                axisEventData._AxisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "T2Pos")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.T2;
                axisEventData._AxisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "T2Neg")
            {
                axisEventData._AxisData.MotionAxis = MotionAxis.T2;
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
                        _Messenger?.Send(axisEventData._AxisData);
                    }
                }
            }
        }
    }
}
