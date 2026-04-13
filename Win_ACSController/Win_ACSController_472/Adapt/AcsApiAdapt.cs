using ACS.SPiiPlusNET;
using static ACS.SPiiPlusNET.Api;

namespace Win_ACSController_472.Adapt
{
    public class AcsApiAdapt : IAcsApiAdapt
    {
        private readonly Api _api = new Api();

        public event AxisEventHandler PEG
        {
            add { _api.PEG += value; }
            remove { _api.PEG -= value; }
        }
        public event AxisExtEventHandler PEG_EXT
        {
            add { _api.PEG_EXT += value; }
            remove { _api.PEG_EXT -= value; }
        }
        public event BufferEventHandler PROGRAMEND
        {
            add { _api.PROGRAMEND += value; }
            remove { _api.PROGRAMEND -= value; }
        }
        public event DefaultAxisEventHandler SYSTEMERROR
        {
            add { _api.SYSTEMERROR += value; }
            remove { _api.SYSTEMERROR -= value; }
        }
        public event InputEventHandler INPUT
        {
            add { _api.INPUT += value; }
            remove { _api.INPUT -= value; }
        }
        public event BufferEventHandler ACSPLPROGRAM
        {
            add { _api.ACSPLPROGRAM += value; }
            remove { _api.ACSPLPROGRAM -= value; }
        }

        public void OpenCommEthernetTCP(string ip, int port) => _api.OpenCommEthernetTCP(ip, port);
        public void OpenCommSimulator() => _api.OpenCommSimulator();
        public void CloseComm() => _api.CloseComm();
        public int GetLastError() => _api.GetLastError();
        public string GetErrorString(int errorCode) => _api.GetErrorString(errorCode);
        public object ReadVariable(string varName, ProgramBuffer buffer, int start, int end) => _api.ReadVariable(varName, buffer, start, end);
        public object ReadVariableAsVector(string varName, ProgramBuffer buffer, int start, int end) => _api.ReadVariableAsVector(varName, buffer, start, end);
        public void SetVelocity(Axis axis, double velocity) => _api.SetVelocity(axis, velocity);
        public void SetVelocityImm(Axis axis, double velocity) => _api.SetVelocityImm(axis, velocity);
        public void SetAcceleration(Axis axis, double acc) => _api.SetAcceleration(axis, acc);
        public void SetAccelerationImm(Axis axis, double acc) => _api.SetAccelerationImm(axis, acc);
        public void SetDeceleration(Axis axis, double dec) => _api.SetDeceleration(axis, dec);
        public void SetDecelerationImm(Axis axis, double dec) => _api.SetDecelerationImm(axis, dec);
        public void SetKillDeceleration(Axis axis, double kdec) => _api.SetKillDeceleration(axis, kdec);
        public void SetKillDecelerationImm(Axis axis, double kdec) => _api.SetKillDecelerationImm(axis, kdec);
        public void SetJerk(Axis axis, double jerk) => _api.SetJerk(axis, jerk);
        public void SetJerkImm(Axis axis, double jerk) => _api.SetJerkImm(axis, jerk);
        public void Enable(Axis axis) => _api.Enable(axis);
        public void EnableM(Axis[] axes) => _api.EnableM(axes);
        public void Disable(Axis axis) => _api.Disable(axis);
        public void DisableM(Axis[] axes) => _api.DisableM(axes);
        public void DisableAll() => _api.DisableAll();
        public void SetFPosition(Axis axis, double pos) => _api.SetFPosition(axis, pos);
        public void ToPoint(MotionFlags flags, Axis axis, double pos) => _api.ToPoint(flags, axis, pos);
        public void ToPointM(MotionFlags flags, Axis[] axes, double[] pos) => _api.ToPointM(flags, axes, pos);
        public void Halt(Axis axis) => _api.Halt(axis);
        public void HaltM(Axis[] axes) => _api.HaltM(axes);
        public void Jog(MotionFlags flags, Axis axis, double v) => _api.Jog(flags, axis, v);
        public void JogM(MotionFlags flags, Axis[] axes, GlobalDirection[] dirs, double v) => _api.JogM(flags, axes, dirs, v);
        public void SetCallbackMask(Interrupts intr, ulong mask) => _api.SetCallbackMask(intr, mask);
        public ulong GetCallbackMask(Interrupts intr) => _api.GetCallbackMask(intr);
        public void EnableEvent(Interrupts intr) => _api.EnableEvent(intr);
        public void DisableEvent(Interrupts intr) => _api.DisableEvent(intr);
        public void PegIncNT(MotionFlags flags, Axis axis, double width, double first, double interval, double last, int tb, double tbPeriod) =>
            _api.PegIncNT(flags, axis, width, first, interval, last, tb, tbPeriod);
        public void PegRandomNT(MotionFlags flags, Axis axis, double width, int mode, int firstIdx, int lastIdx, string pointArray, string stateArray, int tb, double tbPeriod) =>
            _api.PegRandomNT(flags, axis, width, mode, firstIdx, lastIdx, pointArray, stateArray, tb, tbPeriod);
        public void AssignPegOutputsNT(Axis axis, int outputIndex, int bitCode) => _api.AssignPegOutputsNT(axis, outputIndex, bitCode);
        public void StartPegNT(Axis axis) => _api.StartPegNT(axis);
        public void StopPegNT(Axis axis) => _api.StopPegNT(axis);
        public void WriteVariable(object value, string varName, ProgramBuffer buf) => _api.WriteVariable(value, varName, buf);
        public string Transaction(string cmd) => _api.Transaction(cmd);
        public void Command(string cmd) => _api.Command(cmd);
        public void CommandAsync(string cmd) => _api.CommandAsync(cmd);
        public int GetInputPort(int port) => _api.GetInputPort(port);
        public int GetInput(int port, int bit) => _api.GetInput(port, bit);
        public int GetOutputPort(int port) => _api.GetOutputPort(port);
        public int GetOutput(int port, int bit) => _api.GetOutput(port, bit);
        public void SetOutputPort(int port, byte data) => _api.SetOutputPort(port, data);
        public void SetOutput(int port, int bit, int val) => _api.SetOutput(port, bit, val);
        public ProgramStates GetProgramState(ProgramBuffer buf) => _api.GetProgramState(buf);
        public void RunBuffer(ProgramBuffer buf, string label) => _api.RunBuffer(buf, label);
        public void StopBuffer(ProgramBuffer buf) => _api.StopBuffer(buf);
        public void ClearBuffer(ProgramBuffer buf, int start, int end) => _api.ClearBuffer(buf, start, end);
        public void AppendBuffer(ProgramBuffer buf, string text) => _api.AppendBuffer(buf, text);
        public void CompileBuffer(ProgramBuffer buf) => _api.CompileBuffer(buf);
        public double GetDBufferIndex() => _api.GetDBufferIndex();
        public ACSC_CONNECTION_DESC[] GetConnectionsList() => _api.GetConnectionsList();
        public void TerminateConnection(ACSC_CONNECTION_DESC conn) => _api.TerminateConnection(conn);
        public void Send(string cmd) => _api.Send(cmd);
        public void WaitLogicalMotionEnd(Axis axis, int timeoutMs) => _api.WaitLogicalMotionEnd(axis, timeoutMs);
        public void WaitMotionEnd(Axis axis, int timeoutMs) => _api.WaitMotionEnd(axis, timeoutMs);
    }
}