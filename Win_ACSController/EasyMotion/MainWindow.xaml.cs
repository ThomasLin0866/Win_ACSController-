using CommunityToolkit.Mvvm.Messaging;
using EasyMotion.ViewModels;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Win_ACSController_472.Model;

namespace EasyMotion
{
    /// <summary>
    /// MainWindow.xaml 的互動邏輯
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly IMessenger _messenger;
        private readonly HashSet<Key> _pressedKeys = new HashSet<Key>();

        public MainWindow(IMessenger messenger, MainWindowViewModel viewModel)
        {
            InitializeComponent();

            _messenger = WeakReferenceMessenger.Default;
            DataContext = viewModel;

            Loaded += MainWindow_Loaded;
            PreviewKeyDown += MainWindow_PreviewKeyDown;
            PreviewKeyUp += MainWindow_PreviewKeyUp;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm)
            {
                ctrlXY.SetMessenger(_messenger);
                ctrlZR.SetMessenger(_messenger);
                ctrlXY.SetAxisDatas(vm.MotionAxisDatas);
                ctrlZR.SetAxisDatas(vm.MotionAxisDatas);
            }

            Keyboard.Focus(this);
            Focus();
        }

        private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (ShouldIgnoreHotkey())
                return;

            if (e.IsRepeat)
                return;

            if (_pressedKeys.Contains(e.Key))
                return;

            AxisData axisData = CreateAxisDataFromKey(e.Key, isKeyDown: true);
            if (axisData == null)
                return;

            _pressedKeys.Add(e.Key);
            _messenger?.Send(axisData);
            e.Handled = true;
        }

        private void MainWindow_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            if (_pressedKeys.Contains(e.Key))
                _pressedKeys.Remove(e.Key);

            AxisData axisData = CreateAxisDataFromKey(e.Key, isKeyDown: false);
            if (axisData == null)
                return;

            _messenger?.Send(axisData);
            e.Handled = true;
        }

        private bool ShouldIgnoreHotkey()
        {
            if (Keyboard.FocusedElement is TextBox)
                return true;

            if (Keyboard.FocusedElement is ComboBox)
                return true;

            if (Keyboard.FocusedElement is PasswordBox)
                return true;

            if (Keyboard.FocusedElement is TextBoxBase)
                return true;

            return false;
        }

        private AxisData CreateAxisDataFromKey(Key key, bool isKeyDown)
        {
            MotionAxis motionAxis = MotionAxis.None;
            MotionForward motionForward = MotionForward.Halt;

            MotionTypeEnum motionType = MotionTypeEnum.Step;
            if (DataContext is MainWindowViewModel vm)
            {
                motionType = vm.SelectedMotionType;
            }

            switch (key)
            {
                case Key.Up:
                    motionAxis = MotionAxis.Y;
                    motionForward = isKeyDown ? MotionForward.Positive : MotionForward.Halt;
                    break;
                case Key.Down:
                    motionAxis = MotionAxis.Y;
                    motionForward = isKeyDown ? MotionForward.Negative : MotionForward.Halt;
                    break;
                case Key.Right:
                    motionAxis = MotionAxis.X;
                    motionForward = isKeyDown ? MotionForward.Positive : MotionForward.Halt;
                    break;
                case Key.Left:
                    motionAxis = MotionAxis.X;
                    motionForward = isKeyDown ? MotionForward.Negative : MotionForward.Halt;
                    break;
                case Key.PageUp:
                    motionAxis = MotionAxis.Z;
                    motionForward = isKeyDown ? MotionForward.Positive : MotionForward.Halt;
                    break;
                case Key.PageDown:
                    motionAxis = MotionAxis.Z;
                    motionForward = isKeyDown ? MotionForward.Negative : MotionForward.Halt;
                    break;
                case Key.OemOpenBrackets:
                    motionAxis = MotionAxis.R;
                    motionForward = isKeyDown ? MotionForward.Negative : MotionForward.Halt;
                    break;
                case Key.Oem6:
                    motionAxis = MotionAxis.R;
                    motionForward = isKeyDown ? MotionForward.Positive : MotionForward.Halt;
                    break;
                default:
                    return null;
            }

            return new AxisData
            {
                MotionAxis = motionAxis,
                MotionForward = motionForward,
                MotionType = motionType
            };
        }   
    }
}
