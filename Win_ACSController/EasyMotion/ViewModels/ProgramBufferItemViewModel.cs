using CommunityToolkit.Mvvm.Input;
using Win_SuperBBase_DLL.ViewModel;

namespace EasyMotion.ViewModels
{
    public class ProgramBufferItemViewModel : NotifyObjectBase
    {
        private bool _isRunning;
        private string _errorMessage = string.Empty;
        private string _displayName = string.Empty;

        public int BufferIndex { get; set; }

        public string DisplayName
        {
            get => _displayName;
            set => SetProperty(ref _displayName, value);
        }

        public bool IsRunning
        {
            get => _isRunning;
            set => SetProperty(ref _isRunning, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public RelayCommand RunStopCommand { get; set; }

        public RelayCommand CompileCommand { get; set; }
    }
}