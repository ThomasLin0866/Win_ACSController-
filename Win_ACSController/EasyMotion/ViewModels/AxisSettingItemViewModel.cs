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

        #endregion

        #region Commands

        public RelayCommand EnabledAxisCommand { get; set; }
        public RelayCommand ReverseCommand { get; set; }
        public RelayCommand<int> RunBufferCommand { get; set; }

        #endregion
    }
}