using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Messaging;
using Win_ACSController_472.ViewModel;
using Win_ACSController_472.ViewModel.ControlModel;

namespace Win_ACSController_472
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window, IRecipient<string>
    {
        private readonly IMessenger _messenger;
        public ObservableCollection<string> LogMessages { get; private set; }

        public MainWindow()
        {
            InitializeComponent();
            LogMessages = new ObservableCollection<string>();
            _messenger = WeakReferenceMessenger.Default;
            _messenger.Register<string>(this);
            this.DataContext = new MainWindowViewModel(_messenger);
            dashBoard.DataContext = (this.DataContext as MainWindowViewModel).MotionDashboardViewModel;
            dashBoard.SetMessenger(_messenger);
            dashBoard.SetAxisDatas((dashBoard.DataContext as MotionDashboardControlModel).AxisDatas);
        }

        public void Receive(string message)
        {
            SetLog($"[{DateTime.Now:yyyy/MM/dd HH:mm:ss.f}]{message}");
        }

        private void SetLog(string logEntry)
        {
            // 當從 ViewModel 收到 string 類型的訊息時，此方法會被呼叫
            // 確保在 UI 執行緒上更新 LogMessages (如果它繫結到 UI，
            // 但 List<string> 本身不直接支援 UI 更新通知，除非您手動刷新或用 ObservableCollection)
            // 由於 Messenger 的回呼通常在發送者的執行緒上執行，
            // 如果發送者在 UI 執行緒，這裡也是 UI 執行緒。
            // 如果發送者可能在背景執行緒，您需要 Dispatcher.Invoke。
            // CommunityToolkit.Mvvm 的 Messenger 通常會嘗試在註冊者的同步上下文 (SynchronizationContext) 上回呼，
            // 對於 WPF UI 元素，這通常是 UI 執行緒。

            Application.Current.Dispatcher.Invoke(() => // 確保在 UI 執行緒操作
            {
                // 如果您想在 UI 上顯示這些 Log，您需要將它們繫結到一個 ItemsControl
                // 並且 LogMessages 應該是 ObservableCollection<string> 才能自動更新 UI
                // 例如，如果您有一個 ListBox 名為 LogListBox：
                // LogListBox.Items.Insert(0, logEntry); // 在頂部插入
                try
                {
                    lstLog.Items.Insert(0, logEntry);
                    if (lstLog.Items.Count > 100)
                    {
                        lstLog.Items.RemoveAt(100);
                    }
                    System.Diagnostics.Debug.WriteLine(logEntry); // 在偵錯輸出中查看
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error on OnEventTrigger: " + ex.ToString());
                }
            });
        }

        private void Velocity_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null) return;

            // 獲取輸入後的預期字串，用於更全面的驗證
            string currentText = textBox.Text;
            string newText = currentText.Remove(textBox.SelectionStart, textBox.SelectionLength).Insert(textBox.CaretIndex, e.Text);

            // 1. 首先處理特殊控制鍵，例如 Backspace (通常 PreviewTextInput 不會觸發 Backspace)
            //    但如果 e.Text 是控制字元，可以考慮是否放行 (雖然通常 e.Text 是可見字元)
            if (string.IsNullOrEmpty(e.Text)) // 例如某些控制鍵可能產生空 Text
            {
                return;
            }

            // 2. 檢查輸入的字元是否是允許的基礎字元 (數字, 小數點, 負號)
            //    e.Text 通常只包含一個字元，除非是輸入法合成的。
            //    這裡我們假設 e.Text 是單個字元。
            char inputChar = e.Text[0];

            if (!(char.IsDigit(inputChar) || inputChar == '.' || inputChar == '-'))
            {
                // 如果不是數字、小數點或負號，則阻止
                e.Handled = true;
                return;
            }

            // 3. 處理小數點的輸入邏輯
            if (inputChar == '.')
            {
                // 如果 TextBox 中已經存在小數點，則阻止再次輸入小數點
                if (currentText.Contains("."))
                {
                    e.Handled = true;
                    return;
                }
                // (可選) 如果希望小數點不能是第一個字元 (例如 ".5" 不允許，必須是 "0.5")
                // if (textBox.CaretIndex == 0 && string.IsNullOrEmpty(currentText))
                // {
                //     e.Handled = true;
                //     return;
                // }
            }

            // 4. 處理負號的輸入邏輯
            if (inputChar == '-')
            {
                // 負號只能出現在字串的開頭
                if (textBox.CaretIndex != 0)
                {
                    e.Handled = true;
                    return;
                }
                // 且 TextBox 中不能已經有負號
                if (currentText.Contains("-"))
                {
                    e.Handled = true;
                    return;
                }
            }

            // 5. (最重要的步驟) 驗證組合後的新字串是否能形成一個有效的 double (或 decimal)
            //    這可以處理更複雜的情況，例如 "1.2.3" 或 "--5" 或 "5-" 等。
            //    使用 NumberStyles.Any 允許小數點、負號、甚至是指數 (如果需要)
            //    使用 CultureInfo.InvariantCulture 確保小數點是 '.'
            if (!double.TryParse(newText, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _))
            {
                // 特殊情況：如果 newText 只是 "-" (允許用戶開始輸入負數)
                // 或者 newText 只是 "X." (允許用戶輸入小數點，例如 "123.")
                if (newText == "-" || (newText.EndsWith(".") && !newText.Substring(0, newText.Length - 1).Contains(".")))
                {
                    // 這些是中間狀態，暫時允許
                }
                else
                {
                    e.Handled = true; // 如果組合後不是有效的 double (且不是允許的中間狀態)，則阻止
                    return;
                }
            }
        }
    }
}