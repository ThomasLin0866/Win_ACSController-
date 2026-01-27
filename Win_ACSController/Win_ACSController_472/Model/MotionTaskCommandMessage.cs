using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Win_SuperBBase_DLL.Model;

namespace Win_ACSController_472.Model
{
    public enum MotionTaskCommand
    {
        Halt,
        Jog,
        Relative_Move,
        MoveTo_Position,
        MoveTo_Position_Axes,
        Wait_Until_Stop,
        Wait_Until_Position,
        Wait_Until_Settled,
        Set_Velocity,
        Set_PEG,
        Unknown
    }

    public class MotionTaskCommandMessage : BaseDeviceTaskCommandMessage
    {
        public MotionTaskCommand Instruction { get; set; }
        public Dictionary<string, string> Parameters { get; set; } = new Dictionary<string, string>();
        public override string CommandType => "Motion Command";

        // 子類別只需要將 SourceModule 傳遞給 Base 即可
        public MotionTaskCommandMessage(string sourceModule, MotionTaskCommand taskCommand, Dictionary<string, string> parameters = null)
            : base(sourceModule)
        {
            Instruction = taskCommand;
            if (parameters != null) Parameters = parameters;
        }
    }
}
