using CommunityToolkit.Mvvm.ComponentModel;
/*職責： 代表數位輸入或輸出的狀態。
內容： PortNumber, IsInput (布林), PortValue (byte 或 int), BitStates (可能是 bool[] 或可觀察集合)。
*/
namespace Win_ACSController_472.Model
{
    internal class IOBitStatus : ObservableObject
    {
        // 使用 [ObservableProperty] 特性自動產生公開屬性和通知邏輯 (需要 C# 9.0+ 和啟用 Source Generators)
        // 如果您的專案設定支援，這是最簡潔的方式。
        // [ObservableProperty]
        // private string _name;

        // [ObservableProperty]
        // private bool _isOn;

        // [ObservableProperty]
        // [NotifyPropertyChangedFor(nameof(DisplayName))] // 如果 DisplayName 依賴於 PortNumber
        // private int _portNumber;

        // [ObservableProperty]
        // private int _bitNumber;

        // [ObservableProperty]
        // private bool _isOutput;


        // --- 或者，如果您想手動實現屬性 (不使用原始碼產生器，但仍使用 SetProperty) ---
        private string _name;
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value); // SetProperty 來自 ObservableObject
        }

        private bool _isOn;
        public bool IsOn
        {
            get => _isOn;
            set => SetProperty(ref _isOn, value);
        }

        private int _portNumber;
        public int PortNumber
        {
            get => _portNumber;
            private set => SetProperty(ref _portNumber, value); // 通常在建構後不變
        }

        private int _bitNumber;
        public int BitNumber
        {
            get => _bitNumber;
            private set => SetProperty(ref _bitNumber, value); // 通常在建構後不變
        }

        private bool _isOutput;
        public bool IsOutput
        {
            get => _isOutput;
            private set => SetProperty(ref _isOutput, value); // 通常在建構後不變
        }
        // ----------------------------------------------------------------------------


        /// <summary>
        /// 建構函式
        /// </summary>
        public IOBitStatus(int portNumber, int bitNumber, string name, bool initialIsOnState, bool isOutput = false)
        {
            _portNumber = portNumber; // 直接賦值給欄位，因為 setter 是 private
            _bitNumber = bitNumber;
            _isOutput = isOutput;
            _name = name;             // 如果使用 [ObservableProperty]，這些會觸發通知 (如果產生器設計如此)
            _isOn = initialIsOnState; // 或者在建構函式中直接賦值欄位，然後手動 OnPropertyChanged (如果不用 SetProperty)
                                      // 但由於我們繼承了 ObservableObject，並且上面手動實現了 SetProperty，
                                      // 所以直接賦值給屬性是更好的做法，以便觸發通知 (如果初始值與欄位預設值不同)
                                      // 或者，更常見的是，在建構函式中直接賦值給 backing field，
                                      // 因為通常建構時不需要觸發 PropertyChanged。
                                      // 如果 Name, IsOn 也希望在建構時就觸發一次通知（例如UI已繫結），
                                      // 則可以呼叫 SetProperty 或將它們改為 public set 然後賦值。
                                      // 為了簡潔和初始設定，通常直接賦值欄位：
                                      // this.PortNumber = portNumber; // 雖然 setter 是 private，但在類內部可以訪問
                                      // this.BitNumber = bitNumber;
                                      // this.IsOutput = isOutput;
                                      // this.Name = name;
                                      // this.IsOn = initialIsOnState;
                                      // 但由於 PortNumber, BitNumber, IsOutput 的 setter 是 private，
                                      // 並且我們希望它們在建構後是唯讀的（從外部看），所以直接賦值欄位 _portNumber 等是可以的。
                                      // Name 和 IsOn 通常是希望可以從外部或 ViewModel 更新的，所以它們的 setter 是 public。
        }

        // IOBitStatus 通常不需要 Name 和 Dispose (除非有特殊需求)
        // 它作為一個 Model 物件，其生命週期和識別通常由其容器 (例如 ViewModel 中的集合) 管理。
        // 如果確實需要釋放資源，可以單獨實現 IDisposable。
    }
}
