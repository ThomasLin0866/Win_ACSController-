using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using Win_ACSController_472.Model;
using Win_ACSController_472.ViewModel.ControlModel;

namespace Win_ACSController_472.View.UserControls
{
    /// <summary>
    /// AxisUserControl.xaml 的互動邏輯
    /// </summary>
    public partial class AxisUserControl : UserControl
    {
        private bool _isPanel2Visible = false;

        public AxisUserControl()
        {
            InitializeComponent();
        }

        private void ButtonFlip_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            Storyboard storyboard;

            if (_isPanel2Visible)
            {
                // 目前顯示的是 Panel2，要切換回 Panel1
                storyboard = (Storyboard)this.Resources["SlideToPanel1"];
                (this.DataContext as AxisUserControlModel).IsWriteMode = false;
            }
            else
            {
                // 目前顯示的是 Panel1，要切換到 Panel2
                storyboard = (Storyboard)this.Resources["SlideToPanel2"];
                (this.DataContext as AxisUserControlModel).IsWriteMode = true;
            }

            // 開始動畫
            storyboard.Begin();

            // 切換狀態
            _isPanel2Visible = !_isPanel2Visible;
        }
    }
}
