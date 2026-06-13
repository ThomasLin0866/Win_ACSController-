using ACS.SPiiPlusNET;
using System;
using System.Threading;
using System.Threading.Tasks;
using Win_ACSController_472.Model;
using static ACS.SPiiPlusNET.Api;

namespace Win_ACSController_472.Adapt
{
    /// <summary>
    /// ACS硬體溝通協定的最底層抽象，包覆ACS驅動器API，負責與實體控制器直接溝通。
    /// 只負責硬體I/O、事件傳遞，不涉及任何高層商業(工藝/邏輯)。
    /// </summary>
    public interface IAcsApiAdapt
    {
        // ===== 連線功能 =====
        void OpenCommEthernetTCP(string ip, int port);
        void OpenCommSimulator();
        void CloseComm();
        void CloseConnection();

        bool IsConnected { get; }
        bool IsTCP { get; set; }

        // === 連線管理/UMD ===
        ACSC_CONNECTION_DESC[] GetConnectionsList();
        void TerminateConnection(ACSC_CONNECTION_DESC conn);

        // === 錯誤訊息查詢 ===
        int GetLastError();
        string GetErrorString(int code);
        int GetProgramErrorCode(ProgramBuffer buffer);

        // ==== 事件 ====
        event BufferEventHandler PROGRAMEND;
        event AxisEventHandler PEG;
        event AxisExtEventHandler PEG_EXT;
        event DefaultAxisEventHandler SYSTEMERROR;
        event InputEventHandler INPUT;
        event BufferEventHandler ACSPLPROGRAM;

        // === Variable/Buffer/Program ===
        object ReadVariable(string varName, ProgramBuffer buffer, int startIdx, int endIdx);
        object ReadVariableAsVector(string varName, ProgramBuffer buffer, int start, int end);
        void WriteVariable(object value, string varName, ProgramBuffer buffer);
        void WriteVariable(string varName, object varObject, int NBuf);

        void RunBuffer(ProgramBuffer buffer, string label = null);
        void StopBuffer(ProgramBuffer buffer);
        ProgramStates GetProgramState(ProgramBuffer buffer);
        void ClearBuffer(ProgramBuffer buffer, int start, int end);
        void AppendBuffer(ProgramBuffer buffer, string text);
        void CompileBuffer(ProgramBuffer buffer);
        double GetDBufferIndex();

        // === PEG/DO設定 ===
        void SetCallbackMask(Interrupts @event, ulong mask);
        void EnableEvent(Interrupts interruptMask);
        void DisableEvent(Interrupts interruptMask);
        ulong GetCallbackMask(Interrupts interruptMask);

        void PegIncNT(MotionFlags flags, Axis axis, double width, double firstPoint, double interval, double lastPoint, int tbNumber, double tbPeriodMs);
        void PegRandomNT(MotionFlags flags, Axis axis, double width, int mode, int firstIndex, int lastIndex, string pointArray, string stateArray, int tbNumber, double tbPeriodMs);
        void StartPegNT(Axis axis);
        void StopPegNT(Axis axis);
        void AssignPegOutputsNT(Axis axis, int outputIndex, int bitNumber);

        // === ACS 控制指令/交易/命令 ===
        string Transaction(string command);
        void Command(string outBuf);
        void CommandAsync(string outBuf);
        void Send(string command);

        // === Digital I/O ===
        int GetInputPort(int port);
        int GetOutputPort(int port);
        int GetInput(int port, int bit);
        int GetOutput(int port, int bit);
        void SetOutputPort(int port, byte value);
        void SetOutput(int port, int bit, int value);

        // === 運動控制、參數設定 ===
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
        void Enable(Axis axis);
        void EnableM(Axis[] axes);
        void Disable(Axis axis);
        void DisableM(Axis[] axes);
        void DisableAll();
        void SetFPosition(Axis axis, double pos);
        void ToPoint(MotionFlags flags, Axis axis, double pos);
        void ToPointM(MotionFlags flags, Axis[] axes, double[] pos);
        void Halt(Axis axis);
        void HaltM(Axis[] axes);
        void Jog(MotionFlags flags, Axis axis, double v);
        void JogM(MotionFlags flags, Axis[] axes, GlobalDirection[] dirs, double v);
        void WaitLogicalMotionEnd(Axis axis, int timeoutMs);
        void WaitMotionEnd(Axis axis, int timeoutMs);

        int GetMotorState(Axis axis);
        double GetFPosition(Axis axis);
    }
}