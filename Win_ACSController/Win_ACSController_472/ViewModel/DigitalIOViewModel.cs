using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
/*職責： 管理數位輸入和輸出的顯示與控制。
內容：
注入 IAcsControllerService 和 IMessenger。
集合：DigitalInputs (ObservableCollection<IOBitViewModel>)，DigitalOutputs (ObservableCollection<IOBitViewModel>)。
IOBitViewModel 是一個小的 ViewModel，代表單個 I/O 位元，包含 BitName (例如 "IN0", "OUT3"), IsOn (布林), 和一個 ToggleOutputCommand (僅對 DO)。
訂閱 I/O 狀態變更事件，並更新 DigitalInputs。
ToggleOutputCommand 會呼叫服務的 SetOutput 方法。*/
namespace Win_ACSController_472.ViewModel
{
    internal class DigitalIOViewModel
    {
    }
}
