using CommunityToolkit.Mvvm.Input;
using Win_SuperBBase_DLL.ViewModel;

public class ProgramBufferItemViewModel : NotifyObjectBase
{
    public int BufferIndex { get; set; }
    public bool IsRunning { get; set; }
    public string ErrorMessage { get; set; }

    public RelayCommand RunStopCommand { get; set; }
}