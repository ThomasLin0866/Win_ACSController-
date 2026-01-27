using CommunityToolkit.Mvvm.Messaging;
using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel.ControlModel
{
    public class MotionUserControlModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "MotionUserControlModel";
        private IMessenger _Messenger;

        public MotionUserControlModel(IMessenger messenger, bool isUseAxisR = false)
        {
            _Messenger = messenger;
            IsUseAxisR = isUseAxisR;
        }

        private bool _IsUseAxisR = false;
        public bool IsUseAxisR
        {
            get { return _IsUseAxisR; }
            set { if (_IsUseAxisR != value) { _IsUseAxisR = value; OnPropertyChanged(nameof(IsUseAxisR)); } }
        }
    }
}
