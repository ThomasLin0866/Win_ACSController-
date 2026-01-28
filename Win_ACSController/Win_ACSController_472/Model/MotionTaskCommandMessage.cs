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
        Halt,                   /// 停止
        Jog,                    /// 連續移動
        Relative_Move,          /// 相對移動
        MoveTo_Position,        /// 單軸控制，若設定雙軸，則以Axis為主忽略DependencyAxis
        MoveTo_Position_Axes,   /// 多軸或單軸控制
        Wait_Until_Stop,        /// 等待停止
        Wait_Until_Position,    /// 以位置為門檻值判斷停止
        Wait_Until_Settled,     /// 等待穩定(停止+位置)
        Set_Velocity,           /// 設定速度
        Set_PEG,                /// 設定PEG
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
