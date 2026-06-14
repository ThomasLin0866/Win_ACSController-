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

        #endregion

        #region Commands

        public RelayCommand EnabledAxisCommand { get; set; }
        public RelayCommand ReverseAxisCommand { get; set; }

        #endregion
    }
}