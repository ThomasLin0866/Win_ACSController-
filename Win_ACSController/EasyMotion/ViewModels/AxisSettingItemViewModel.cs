using CommunityToolkit.Mvvm.Input;
using Win_SuperBBase_DLL.ViewModel;

namespace EasyMotion.ViewModels
{
    public class AxisSettingItemViewModel : NotifyObjectBase
    {
        #region Fields

        private string _name;
        private bool _isEnabled;
        private bool _isReverse;
        private bool _isProgramBufferRunning;

        private int _programBuffer0 = -1;
        private int _programBuffer1 = -1;
        private int _programBuffer2 = -1;
        private int _programBuffer3 = -1;
        private int _programBuffer4 = -1;
        private int _programBuffer5 = -1;
        private int _programBuffer6 = -1;
        private int _programBuffer7 = -1;
        private int _programBuffer8 = -1;
        private int _programBuffer9 = -1;

        private bool _isProgramBuffer0Running;
        private bool _isProgramBuffer1Running;
        private bool _isProgramBuffer2Running;
        private bool _isProgramBuffer3Running;
        private bool _isProgramBuffer4Running;
        private bool _isProgramBuffer5Running;
        private bool _isProgramBuffer6Running;
        private bool _isProgramBuffer7Running;
        private bool _isProgramBuffer8Running;
        private bool _isProgramBuffer9Running;

        #endregion

        #region Properties

        public int Index { get; set; }
        public int AxisNo { get; set; }

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set => SetProperty(ref _isEnabled, value);
        }

        public bool IsReverse
        {
            get => _isReverse;
            set => SetProperty(ref _isReverse, value);
        }

        public bool IsProgramBufferRunning
        {
            get => _isProgramBufferRunning;
            set => SetProperty(ref _isProgramBufferRunning, value);
        }

        public int ProgramBuffer0 { get => _programBuffer0; set => SetProperty(ref _programBuffer0, value); }
        public int ProgramBuffer1 { get => _programBuffer1; set => SetProperty(ref _programBuffer1, value); }
        public int ProgramBuffer2 { get => _programBuffer2; set => SetProperty(ref _programBuffer2, value); }
        public int ProgramBuffer3 { get => _programBuffer3; set => SetProperty(ref _programBuffer3, value); }
        public int ProgramBuffer4 { get => _programBuffer4; set => SetProperty(ref _programBuffer4, value); }
        public int ProgramBuffer5 { get => _programBuffer5; set => SetProperty(ref _programBuffer5, value); }
        public int ProgramBuffer6 { get => _programBuffer6; set => SetProperty(ref _programBuffer6, value); }
        public int ProgramBuffer7 { get => _programBuffer7; set => SetProperty(ref _programBuffer7, value); }
        public int ProgramBuffer8 { get => _programBuffer8; set => SetProperty(ref _programBuffer8, value); }
        public int ProgramBuffer9 { get => _programBuffer9; set => SetProperty(ref _programBuffer9, value); }

        public bool IsProgramBuffer0Running { get => _isProgramBuffer0Running; set => SetProperty(ref _isProgramBuffer0Running, value); }
        public bool IsProgramBuffer1Running { get => _isProgramBuffer1Running; set => SetProperty(ref _isProgramBuffer1Running, value); }
        public bool IsProgramBuffer2Running { get => _isProgramBuffer2Running; set => SetProperty(ref _isProgramBuffer2Running, value); }
        public bool IsProgramBuffer3Running { get => _isProgramBuffer3Running; set => SetProperty(ref _isProgramBuffer3Running, value); }
        public bool IsProgramBuffer4Running { get => _isProgramBuffer4Running; set => SetProperty(ref _isProgramBuffer4Running, value); }
        public bool IsProgramBuffer5Running { get => _isProgramBuffer5Running; set => SetProperty(ref _isProgramBuffer5Running, value); }
        public bool IsProgramBuffer6Running { get => _isProgramBuffer6Running; set => SetProperty(ref _isProgramBuffer6Running, value); }
        public bool IsProgramBuffer7Running { get => _isProgramBuffer7Running; set => SetProperty(ref _isProgramBuffer7Running, value); }
        public bool IsProgramBuffer8Running { get => _isProgramBuffer8Running; set => SetProperty(ref _isProgramBuffer8Running, value); }
        public bool IsProgramBuffer9Running { get => _isProgramBuffer9Running; set => SetProperty(ref _isProgramBuffer9Running, value); }

        #endregion

        #region Commands

        public RelayCommand EnabledAxisCommand { get; set; }
        public RelayCommand ReverseCommand { get; set; }
        public RelayCommand RunBufferCommand { get; set; }

        #endregion
    }
}