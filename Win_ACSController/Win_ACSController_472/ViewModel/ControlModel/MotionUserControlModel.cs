using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.IO;
using Win_SuperBBase_DLL.Model;
using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel.ControlModel
{
    public class MotionUserControlModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "MotionUserControlModel";
        private IMessenger _Messenger;

        public MotionUserControlModel(IMessenger messenger)
        {
            _Messenger = messenger;
            CIniFile MotionStatusFile = new CIniFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "MotionData.ini"));
            IsUseAxisR = MotionStatusFile.GetKeyValue("AxisDataR", "No", "-1") != "-1";
        }

        private bool _IsUseAxisR = false;
        public bool IsUseAxisR
        {
            get { return _IsUseAxisR; }
            set { if (_IsUseAxisR != value) { _IsUseAxisR = value; OnPropertyChanged(nameof(IsUseAxisR)); } }
        }
    }
}
