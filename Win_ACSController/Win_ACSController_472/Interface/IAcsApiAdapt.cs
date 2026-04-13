using ACS.SPiiPlusNET;
using static ACS.SPiiPlusNET.Api;

namespace Win_ACSController_472.Adapt
{
    public interface IAcsApiAdapt
    {
        // 事件包裝
        event AxisEventHandler PEG;
        event AxisExtEventHandler PEG_EXT;
        event BufferEventHandler PROGRAMEND;
        event DefaultAxisEventHandler SYSTEMERROR;
        event InputEventHandler INPUT;
        event BufferEventHandler ACSPLPROGRAM;

        // 連線管理
        void OpenCommEthernetTCP(string ip, int port);
        void OpenCommSimulator();
        void CloseComm();
        ACSC_CONNECTION_DESC[] GetConnectionsList();
        void TerminateConnection(ACSC_CONNECTION_DESC conn);

        // 錯誤處理
        int GetLastError();
        string GetErrorString(int errorCode);

        // 變數存取
        object ReadVariable(string varName, ProgramBuffer buffer, int start, int end);
        object ReadVariableAsVector(string varName, ProgramBuffer buffer, int start, int end);
        void WriteVariable(object value, string varName, ProgramBuffer buf);

        // 運動參數設定
        void SetVelocity(Axis axis, double velocity);
        void SetVelocityImm(Axis axis, double velocity);
        void SetAcceleration(Axis axis, double acc);
        void SetAccelerationImm(Axis axis, double acc);
        void SetDeceleration(Axis axis, double dec);
        void SetDecelerationImm(Axis axis, double dec);
        void SetKillDeceleration(Axis axis, double kdec);
        void SetKillDecelerationImm(Axis axis, double kdec);
        void SetJerk(Axis axis, double jerk);
        void SetJerkImm(Axis axis, double jerk);

        // 軸啟用/停用
        void Enable(Axis axis);
        void EnableM(Axis[] axes);
        void Disable(Axis axis);
        void DisableM(Axis[] axes);
        void DisableAll();

        // 軸位置
        void SetFPosition(Axis axis, double pos);

        // 運動命令
        void ToPoint(MotionFlags flags, Axis axis, double pos);
        void ToPointM(MotionFlags flags, Axis[] axes, double[] pos);
        void Halt(Axis axis);
        void HaltM(Axis[] axes);
        void Jog(MotionFlags flags, Axis axis, double v);
        void JogM(MotionFlags flags, Axis[] axes, GlobalDirection[] dirs, double v);

        // 事件遮罩與啟用
        void SetCallbackMask(Interrupts intr, ulong mask);
        ulong GetCallbackMask(Interrupts intr);
        void EnableEvent(Interrupts intr);
        void DisableEvent(Interrupts intr);

        // PEG/DO
        void PegIncNT(MotionFlags flags, Axis axis, double width, double first, double interval, double last, int tb, double tbPeriod);
        void PegRandomNT(MotionFlags flags, Axis axis, double width, int mode, int firstIdx, int lastIdx, string pointArray, string stateArray, int tb, double tbPeriod);
        void AssignPegOutputsNT(Axis axis, int outputIndex, int bitCode);
        void StartPegNT(Axis axis);
        void StopPegNT(Axis axis);

        // I/O
        int GetInputPort(int port);
        int GetInput(int port, int bit);
        int GetOutputPort(int port);
        int GetOutput(int port, int bit);
        void SetOutputPort(int port, byte data);
        void SetOutput(int port, int bit, int val);

        // Buffer/程式
        ProgramStates GetProgramState(ProgramBuffer buf);
        void RunBuffer(ProgramBuffer buf, string label);
        void StopBuffer(ProgramBuffer buf);
        void ClearBuffer(ProgramBuffer buf, int start, int end);
        void AppendBuffer(ProgramBuffer buf, string text);
        void CompileBuffer(ProgramBuffer buf);

        // ACSPL+ 指令
        string Transaction(string cmd);
        void Command(string cmd);
        void CommandAsync(string cmd);
        void Send(string cmd);

        // 其他
        double GetDBufferIndex();

        void WaitLogicalMotionEnd(Axis axis, int timeoutMs);
        void WaitMotionEnd(Axis axis, int timeoutMs);
    }
}