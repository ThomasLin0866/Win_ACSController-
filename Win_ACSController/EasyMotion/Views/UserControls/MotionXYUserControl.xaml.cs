using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Win_ACSController_472.Model;

namespace EasyMotion.Views.UserControls
{
    /// <summary>
    /// MotionUserControl.xaml 的互動邏輯
    /// </summary>
    public partial class MotionXYUserControl : UserControl
    {
        private IMessenger _Messenger;

        public MotionXYUserControl() : this(null) { }

        public MotionXYUserControl(IMessenger messenger = null)
        {
            InitializeComponent();
            _Messenger = messenger ?? WeakReferenceMessenger.Default;

            if (AxisDatas == null) AxisDatas = new ObservableCollection<AxisData>();
            if (AxisDatas.Count == 0)
            {
                AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.X, MotionForward = MotionForward.Halt });
                AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Y, MotionForward = MotionForward.Halt });
            }

            _activeKeyboardControlledAxis = new AxisData() { MotionAxis = MotionAxis.None, MotionForward = MotionForward.Halt };

            PreviewKeyDown += MotionXYUserControl_PreviewKeyDown;
            PreviewKeyUp += MotionXYUserControl_PreviewKeyUp;
            Focusable = true;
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
                   typeof(MotionXYUserControl),
                   new PropertyMetadata(MotionTypeEnum.None, OnMotionTypePropertyChanged));

        public MotionTypeEnum MotionType
        {
            get { return (MotionTypeEnum)GetValue(MotionTypeProperty); }
            set { SetValue(MotionTypeProperty, value); }
        }

        private static void OnMotionTypePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MotionXYUserControl control)
            {
                MotionTypeEnum newValue = (MotionTypeEnum)e.NewValue;
            }
        }

        #endregion

        public ObservableCollection<AxisData> AxisDatas { get; set; } = new ObservableCollection<AxisData>();
        private AxisData _activeKeyboardControlledAxis;

        private void Motion_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            Button radio = sender as Button;
            if (radio == null) return;
            if (_activeKeyboardControlledAxis.MotionAxis != MotionAxis.None) return;

            string toolTipContent = radio.ToolTip as string;
            AxisData axisData = new AxisData { MotionType = MotionType };
            AxisData config = null;

            if (toolTipContent == "Far")
            {
                axisData.MotionAxis = MotionAxis.Y;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Negative : MotionForward.Positive;
            }
            else if (toolTipContent == "Near")
            {
                axisData.MotionAxis = MotionAxis.Y;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Positive : MotionForward.Negative;
            }
            else if (toolTipContent == "Rt")
            {
                axisData.MotionAxis = MotionAxis.X;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Negative : MotionForward.Positive;
            }
            else if (toolTipContent == "Lt")
            {
                axisData.MotionAxis = MotionAxis.X;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Positive : MotionForward.Negative;
            }

            if (axisData.MotionAxis != MotionAxis.None && axisData.MotionForward != MotionForward.Halt)
            {
                var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisData.MotionAxis && cell.MotionForward == MotionForward.Halt);
                if (tmp != null)
                {
                    tmp.MotionForward = axisData.MotionForward;
                    _activeKeyboardControlledAxis = axisData;
                    _Messenger?.Send(axisData);
                    e.Handled = true;
                }
            }
        }

        private void Motion_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            Button radio = sender as Button;
            if (radio == null) return;
            if (_activeKeyboardControlledAxis.MotionAxis == MotionAxis.None) return;

            string toolTipContent = radio.ToolTip as string;
            AxisData axisData = new AxisData { MotionType = MotionType };
            AxisData config = null;

            if (toolTipContent == "Far")
            {
                axisData.MotionAxis = MotionAxis.Y;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Negative : MotionForward.Positive;
            }
            else if (toolTipContent == "Near")
            {
                axisData.MotionAxis = MotionAxis.Y;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Positive : MotionForward.Negative;
            }
            else if (toolTipContent == "Rt")
            {
                axisData.MotionAxis = MotionAxis.X;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Negative : MotionForward.Positive;
            }
            else if (toolTipContent == "Lt")
            {
                axisData.MotionAxis = MotionAxis.X;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Positive : MotionForward.Negative;
            }

            if (axisData.MotionAxis != MotionAxis.None && axisData.MotionForward != MotionForward.Halt)
            {
                if (_activeKeyboardControlledAxis.MotionAxis == axisData.MotionAxis &&
                    _activeKeyboardControlledAxis.MotionForward == axisData.MotionForward)
                {
                    var tmp = AxisDatas.FirstOrDefault(cell =>
                        cell.MotionAxis == axisData.MotionAxis &&
                        cell.MotionForward != MotionForward.Halt);

                    if (tmp != null)
                    {
                        var haltData = new AxisData
                        {
                            MotionAxis = axisData.MotionAxis,
                            MotionForward = MotionForward.Halt,
                            MotionType = MotionType
                        };

                        tmp.MotionForward = MotionForward.Halt;
                        _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                        _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                        _Messenger?.Send(haltData);
                        e.Handled = true;
                    }
                }
            }
        }

        private void MotionXYUserControl_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat || _activeKeyboardControlledAxis.MotionAxis != MotionAxis.None)
                return;

            AxisData axisData = new AxisData { MotionType = MotionType };
            AxisData config = null;

            if (e.Key == Key.Up)
            {
                axisData.MotionAxis = MotionAxis.Y;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Negative : MotionForward.Positive;
            }
            else if (e.Key == Key.Down)
            {
                axisData.MotionAxis = MotionAxis.Y;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.Y);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Positive : MotionForward.Negative;
            }
            else if (e.Key == Key.Right)
            {
                axisData.MotionAxis = MotionAxis.X;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Negative : MotionForward.Positive;
            }
            else if (e.Key == Key.Left)
            {
                axisData.MotionAxis = MotionAxis.X;
                config = AxisDatas.FirstOrDefault(a => a.MotionAxis == MotionAxis.X);
                axisData.MotionForward = (config != null && config.IsInverse) ? MotionForward.Positive : MotionForward.Negative;
            }

            if (axisData.MotionAxis != MotionAxis.None && axisData.MotionForward != MotionForward.Halt)
            {
                var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisData.MotionAxis && cell.MotionForward == MotionForward.Halt);
                if (tmp != null)
                {
                    tmp.MotionForward = axisData.MotionForward;
                    _activeKeyboardControlledAxis = axisData;
                    _Messenger?.Send(axisData);
                    e.Handled = true;
                }
            }
        }

        private void MotionXYUserControl_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            if (_activeKeyboardControlledAxis.MotionAxis == MotionAxis.None)
                return;

            bool matched =
                (_activeKeyboardControlledAxis.MotionAxis == MotionAxis.X && (e.Key == Key.Left || e.Key == Key.Right)) ||
                (_activeKeyboardControlledAxis.MotionAxis == MotionAxis.Y && (e.Key == Key.Up || e.Key == Key.Down));

            if (!matched)
                return;

            var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == _activeKeyboardControlledAxis.MotionAxis && cell.MotionForward != MotionForward.Halt);
            if (tmp != null)
            {
                if (MotionType == MotionTypeEnum.Step)
                {
                    tmp.MotionForward = MotionForward.Halt;
                    _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                    _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                    e.Handled = true;
                    return;
                }

                var haltData = new AxisData
                {
                    MotionAxis = _activeKeyboardControlledAxis.MotionAxis,
                    MotionForward = MotionForward.Halt,
                    MotionType = MotionType
                };

                tmp.MotionForward = MotionForward.Halt;
                _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                _Messenger?.Send(haltData);
                e.Handled = true;
            }
        }
    }
}
