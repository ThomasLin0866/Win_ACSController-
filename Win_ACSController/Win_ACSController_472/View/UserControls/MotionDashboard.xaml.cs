using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using Win_ACSController_472.Model;
using Win_ACSController_472.ViewModel.ControlModel;

namespace Win_ACSController_472.View.UserControls
{
    /// <summary>
    /// MotionDashboard.xaml 的互動邏輯
    /// </summary>
    public partial class MotionDashboard : UserControl
    {
        private IMessenger _Messenger;

        public MotionDashboard()
        {
            InitializeComponent();
            _Messenger = WeakReferenceMessenger.Default;
            //AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.X, MotionForward = MotionForward.Halt });
            //AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Y, MotionForward = MotionForward.Halt });
            //AxisDatas.Add(new AxisData() { MotionAxis = MotionAxis.Z, MotionForward = MotionForward.Halt });
            //this.DataContext = new MotionDashboardVM(_Messenger, AxisDatas);
            Initialize();
        }

        public MotionDashboard(IMessenger messenger)
        {
            InitializeComponent();
            _Messenger = messenger;
            MotionDashboardViewModel = new MotionDashboardControlModel(_Messenger);
            this.DataContext = MotionDashboardViewModel;
            Initialize();
        }

        private void Initialize()
        {
            ctrlJog.SetMessenger(_Messenger);
            ctrlStep.SetMessenger(_Messenger);
            _activeKeyboardControlledAxis = new AxisData() { MotionAxis = MotionAxis.None, MotionForward = MotionForward.Halt };
            if (null != MotionDashboardViewModel)
            {
                ctrlJog.SetAxisDatas(MotionDashboardViewModel.AxisDatas);
                ctrlStep.SetAxisDatas(MotionDashboardViewModel.AxisDatas);
            }
        }

        public void SetMessenger(IMessenger messenger)
        {
            _Messenger = messenger;
            ctrlJog.SetMessenger(_Messenger);
            ctrlStep.SetMessenger(_Messenger);
        }

        public void SetAxisDatas(ObservableCollection<AxisData> axisDatas)
        {
            ctrlJog.SetAxisDatas(axisDatas);
            ctrlStep.SetAxisDatas(axisDatas);
        }

        public MotionDashboardControlModel MotionDashboardViewModel { get; set; }

        public ObservableCollection<AxisData> AxisDatas
        {
            get
            {
                if (null != MotionDashboardViewModel)
                {
                    return MotionDashboardViewModel.AxisDatas;
                }
                else
                {
                    return new ObservableCollection<AxisData>();
                }
            }
        }

        private bool _wasCtrlPressedForActiveAxis = false;
        private AxisData _activeKeyboardControlledAxis;

        private void Motion_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat || _activeKeyboardControlledAxis?.MotionAxis != MotionAxis.None) return;
            if (e.Key == Key.Escape)
            {
            }
            if (Keyboard.FocusedElement is TextBox)
                return;
            bool ctrlPressed = Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl);

            AxisData axisData = new AxisData() { MotionType = MotionTypeEnum.Jog };
            if (ctrlPressed)
            {
                if (e.Key == Key.Right)
                {
                    axisData.MotionAxis = MotionAxis.R;
                    axisData.MotionForward = MotionForward.Positive;
                }
                else if (e.Key == Key.Left)
                {
                    axisData.MotionAxis = MotionAxis.R;
                    axisData.MotionForward = MotionForward.Negative;
                }
            }
            else
            {
                if (e.Key == Key.PageUp)
                {
                    axisData.MotionAxis = MotionAxis.Z;
                    axisData.MotionForward = MotionForward.Positive;
                }
                else if (e.Key == Key.PageDown)
                {
                    axisData.MotionAxis = MotionAxis.Z;
                    axisData.MotionForward = MotionForward.Negative;
                }
                else if (e.Key == Key.Up)
                {
                    axisData.MotionAxis = MotionAxis.Y;
                    axisData.MotionForward = MotionForward.Positive;
                }
                else if (e.Key == Key.Down)
                {
                    axisData.MotionAxis = MotionAxis.Y;
                    axisData.MotionForward = MotionForward.Negative;
                }
                else if (e.Key == Key.Right)
                {
                    axisData.MotionAxis = MotionAxis.X;
                    axisData.MotionForward = MotionForward.Positive;
                }
                else if (e.Key == Key.Left)
                {
                    axisData.MotionAxis = MotionAxis.X;
                    axisData.MotionForward = MotionForward.Negative;
                }
            }

            if (axisData.MotionAxis != MotionAxis.None && axisData.MotionForward != MotionForward.Halt)
            {
                var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisData.MotionAxis && cell.MotionForward == MotionForward.Halt);
                if (null != tmp)
                {
                    tmp.MotionForward = axisData.MotionForward;
                    _activeKeyboardControlledAxis = axisData;
                    _Messenger?.Send(axisData);
                }
            }
            e.Handled = true;
        }

        private void Motion_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat || _activeKeyboardControlledAxis.MotionAxis == MotionAxis.None) return;
            bool ctrlPressed = Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl);

            AxisData axisData = new AxisData() { MotionType = MotionTypeEnum.Jog };
            if (ctrlPressed)
            {
                if (e.Key == Key.Right)
                {
                    axisData.MotionAxis = MotionAxis.R;
                    axisData.MotionForward = MotionForward.Positive;
                }
                else if (e.Key == Key.Left)
                {
                    axisData.MotionAxis = MotionAxis.R;
                    axisData.MotionForward = MotionForward.Negative;
                }
            }
            else
            {
                if (e.Key == Key.PageUp)
                {
                    axisData.MotionAxis = MotionAxis.Z;
                    axisData.MotionForward = MotionForward.Positive;
                }
                else if (e.Key == Key.PageDown)
                {
                    axisData.MotionAxis = MotionAxis.Z;
                    axisData.MotionForward = MotionForward.Negative;
                }
                else if (e.Key == Key.Up)
                {
                    axisData.MotionAxis = MotionAxis.Y;
                    axisData.MotionForward = MotionForward.Positive;
                }
                else if (e.Key == Key.Down)
                {
                    axisData.MotionAxis = MotionAxis.Y;
                    axisData.MotionForward = MotionForward.Negative;
                }
                else if (e.Key == Key.Right)
                {
                    axisData.MotionAxis = MotionAxis.X;
                    axisData.MotionForward = MotionForward.Positive;
                }
                else if (e.Key == Key.Left)
                {
                    axisData.MotionAxis = MotionAxis.X;
                    axisData.MotionForward = MotionForward.Negative;
                }
            }

            if (axisData.MotionAxis != MotionAxis.None && axisData.MotionForward != MotionForward.Halt)
            {
                if (_activeKeyboardControlledAxis.MotionAxis == axisData.MotionAxis && _activeKeyboardControlledAxis.MotionForward == axisData.MotionForward)
                {
                    var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisData.MotionAxis && cell.MotionForward != MotionForward.Halt);
                    if (null != tmp)
                    {
                        tmp.MotionForward = axisData.MotionForward = MotionForward.Halt;
                        _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                        _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                        _Messenger?.Send(axisData);
                    }
                }
                else if ((_activeKeyboardControlledAxis.MotionAxis == MotionAxis.Z && axisData.MotionAxis == MotionAxis.Y) && _activeKeyboardControlledAxis.MotionForward == axisData.MotionForward)
                {
                    var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == MotionAxis.Z && cell.MotionForward != MotionForward.Halt);
                    if (null != tmp)
                    {
                        axisData.MotionAxis = MotionAxis.Z;
                        tmp.MotionForward = axisData.MotionForward = MotionForward.Halt;
                        _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                        _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                        _Messenger?.Send(axisData);
                    }
                }
                else if ((_activeKeyboardControlledAxis.MotionAxis == MotionAxis.R && axisData.MotionAxis == MotionAxis.X) && _activeKeyboardControlledAxis.MotionForward == axisData.MotionForward)
                {
                    var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == MotionAxis.R && cell.MotionForward != MotionForward.Halt);
                    if (null != tmp)
                    {
                        axisData.MotionAxis = MotionAxis.R;
                        tmp.MotionForward = axisData.MotionForward = MotionForward.Halt;
                        _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                        _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                        _Messenger?.Send(axisData);
                    }
                }
                else if ((_activeKeyboardControlledAxis.MotionAxis == MotionAxis.Y && axisData.MotionAxis == MotionAxis.Z) && _activeKeyboardControlledAxis.MotionForward == axisData.MotionForward)
                {
                    var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == MotionAxis.Y && cell.MotionForward != MotionForward.Halt);
                    if (null != tmp)
                    {
                        axisData.MotionAxis = MotionAxis.Y;
                        tmp.MotionForward = axisData.MotionForward = MotionForward.Halt;
                        _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                        _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                        _Messenger?.Send(axisData);
                    }
                }
                else if ((_activeKeyboardControlledAxis.MotionAxis == MotionAxis.X && axisData.MotionAxis == MotionAxis.R) && _activeKeyboardControlledAxis.MotionForward == axisData.MotionForward)
                {
                    var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == MotionAxis.X && cell.MotionForward != MotionForward.Halt);
                    if (null != tmp)
                    {
                        axisData.MotionAxis = MotionAxis.X;
                        tmp.MotionForward = axisData.MotionForward = MotionForward.Halt;
                        _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                        _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                        _Messenger?.Send(axisData);
                    }
                }
            }
            e.Handled = true;
        }

        private void Motion_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            MotionUserControl motionUserControl = sender as MotionUserControl;
            if (motionUserControl == null) return;
            Button radio = sender as Button;
            if (radio == null) return;
            if (_activeKeyboardControlledAxis.MotionAxis != MotionAxis.None) return;
            string toolTipContent = radio.ToolTip as string;

            AxisData axisData = new AxisData();
            if (toolTipContent == "ZUp")
            {
                axisData.MotionAxis = MotionAxis.Z;
                axisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "ZDn")
            {
                axisData.MotionAxis = MotionAxis.Z;
                axisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "RPos")
            {
                axisData.MotionAxis = MotionAxis.R;
                axisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "RNeg")
            {
                axisData.MotionAxis = MotionAxis.R;
                axisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Up")
            {
                axisData.MotionAxis = MotionAxis.Y;
                axisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Dn")
            {
                axisData.MotionAxis = MotionAxis.Y;
                axisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Rt")
            {
                axisData.MotionAxis = MotionAxis.X;
                axisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Lt")
            {
                axisData.MotionAxis = MotionAxis.X;
                axisData.MotionForward = MotionForward.Negative;
            }

            if (axisData.MotionAxis != MotionAxis.None && axisData.MotionForward != MotionForward.Halt)
            {
                var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisData.MotionAxis && cell.MotionForward == MotionForward.Halt);
                if (null != tmp)
                {
                    tmp.MotionForward = axisData.MotionForward;
                    _activeKeyboardControlledAxis = axisData;
                    _Messenger?.Send(axisData);
                }
            }
        }

        private void Motion_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            Button radio = sender as Button;
            if (radio == null) return;

            if (_activeKeyboardControlledAxis.MotionAxis == MotionAxis.None) return;
            string toolTipContent = radio.ToolTip as string;

            AxisData axisData = new AxisData();
            if (toolTipContent == "ZUp")
            {
                axisData.MotionAxis = MotionAxis.Z;
                axisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "ZDn")
            {
                axisData.MotionAxis = MotionAxis.Z;
                axisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "RPos")
            {
                axisData.MotionAxis = MotionAxis.R;
                axisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "RNeg")
            {
                axisData.MotionAxis = MotionAxis.R;
                axisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Up")
            {
                axisData.MotionAxis = MotionAxis.Y;
                axisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Dn")
            {
                axisData.MotionAxis = MotionAxis.Y;
                axisData.MotionForward = MotionForward.Negative;
            }
            else if (toolTipContent == "Rt")
            {
                axisData.MotionAxis = MotionAxis.X;
                axisData.MotionForward = MotionForward.Positive;
            }
            else if (toolTipContent == "Lt")
            {
                axisData.MotionAxis = MotionAxis.X;
                axisData.MotionForward = MotionForward.Negative;
            }

            if (axisData.MotionAxis != MotionAxis.None && axisData.MotionForward != MotionForward.Halt)
            {
                if (_activeKeyboardControlledAxis.MotionAxis == axisData.MotionAxis && _activeKeyboardControlledAxis.MotionForward == axisData.MotionForward)
                {
                    var tmp = AxisDatas.FirstOrDefault(cell => cell.MotionAxis == axisData.MotionAxis && cell.MotionForward != MotionForward.Halt);
                    if (null != tmp)
                    {
                        tmp.MotionForward = axisData.MotionForward = MotionForward.Halt;
                        _activeKeyboardControlledAxis.MotionAxis = MotionAxis.None;
                        _activeKeyboardControlledAxis.MotionForward = MotionForward.Halt;
                        _Messenger?.Send(axisData);
                    }
                }
            }
        }

        private void TextBox_GotFocus(object sender, System.Windows.RoutedEventArgs e)
        {
            TextBox obj = (TextBox)sender;
            var vm = this.DataContext as MotionDashboardControlModel;
            if (null != vm)
            {
                string tag = obj.Tag as string;
                vm.EnableFocus(tag);
            }
        }

        private void TextBox_LostFocus(object sender, System.Windows.RoutedEventArgs e)
        {
            TextBox obj = (TextBox)sender;
            var vm = this.DataContext as MotionDashboardControlModel;
            if (null != vm)
            {
                string tag = obj.Tag as string;
                vm.DisableFocus(tag);
            }
        }

        private void SpeedTextBox_LostFocus(object sender, System.Windows.RoutedEventArgs e)
        {
            ConfirmLowStageSpeed();
        }

        private void SpeedTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            // 移走焦點會觸發 LostFocus，由它統一做檢查
            if (e.Key == Key.Enter) btnHalt.Focus();
        }

        private void SpeedStepButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            // Click 先於 Command 執行，等 StageSpeed 更新後再檢查
            Dispatcher.BeginInvoke(new System.Action(ConfirmLowStageSpeed), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void ConfirmLowStageSpeed()
        {
            var vm = this.DataContext as MotionDashboardControlModel;
            if (vm == null || vm.StageSpeed == vm.ConfirmedStageSpeed) return;
            if (vm.LowSpeedWarningThreshold.HasValue && vm.StageSpeed <= vm.LowSpeedWarningThreshold.Value)
            {
                var result = System.Windows.MessageBox.Show(System.Windows.Window.GetWindow(this), vm.LowSpeedWarningMessage, vm.LowSpeedWarningTitle,
                    System.Windows.MessageBoxButton.OKCancel, System.Windows.MessageBoxImage.Warning);
                if (result != System.Windows.MessageBoxResult.OK)
                {
                    vm.StageSpeed = vm.ConfirmedStageSpeed;
                    return;
                }
            }
            vm.ConfirmedStageSpeed = vm.StageSpeed;
        }

        private void UserControl_DataContextChanged(object sender, System.Windows.DependencyPropertyChangedEventArgs e)
        {
            MotionDashboardViewModel = this.DataContext as MotionDashboardControlModel;
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                TextBox obj = (TextBox)sender;
                var vm = this.DataContext as MotionDashboardControlModel;
                if (null != vm)
                {
                    string tag = obj.Tag as string;
                    vm.AxisFunction_MoveToPosition(tag, vm.StagePos(tag));
                    btnHalt.Focus();
                }
            }
        }
    }
}
