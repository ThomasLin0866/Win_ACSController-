using ACS.SPiiPlusNET;
using static ACS.SPiiPlusNET.Api;

namespace Win_ACSController_472.Adapt
{
    public class AcsApiAdapt : IAcsApiAdapt
    {
        private readonly Api _api = new Api();

        public bool IsConnected { get; private set; }
        public bool IsTCP { get; set; }

        #region Event

        public event BufferEventHandler PROGRAMEND
        {
            add { _api.PROGRAMEND += value; }
            remove { _api.PROGRAMEND -= value; }
        }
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

        #endregion

        #region Connect/Close

        public void OpenCommEthernetTCP(string ip, int port)
        {
            _api.OpenCommEthernetTCP(ip, port);
            IsConnected = _api.IsConnected;
            IsTCP = true;
        }

        public void OpenCommSimulator()
        {
            _api.OpenCommSimulator();
            IsConnected = _api.IsConnected;
            IsTCP = false;
        }

        public void CloseComm()
        {
            _api.CloseComm();
            IsConnected = false;
        }

        public void CloseConnection()
        {
            CloseComm();
        }

        #endregion

        #region UMD

        public ACSC_CONNECTION_DESC[] GetConnectionsList() => _api.GetConnectionsList();
        public void TerminateConnection(ACSC_CONNECTION_DESC conn) => _api.TerminateConnection(conn);

        #endregion

        #region 錯誤處理/指令

        public int GetLastError() => _api.GetLastError();
        public string GetErrorString(int code) => _api.GetErrorString(code);
        public int GetProgramErrorCode(ProgramBuffer buffer) => _api.GetProgramError(buffer);
        public void Send(string command) => _api.Send(command);

        #endregion

        #region Variable/Buffer/Program ===

        public object ReadVariable(string varName, ProgramBuffer buffer, int startIdx, int endIdx)
            => _api.ReadVariable(varName, buffer, startIdx, endIdx);
        public object ReadVariableAsVector(string varName, ProgramBuffer buffer, int start, int end)
            => _api.ReadVariableAsVector(varName, buffer, start, end);
        public void WriteVariable(object value, string varName, ProgramBuffer buffer)
            => _api.WriteVariable(value, varName, buffer);
        public void WriteVariable(string varName, object varObject, int NBuf)
            => _api.WriteVariable(varObject, varName, (ProgramBuffer)NBuf);
        public void RunBuffer(ProgramBuffer buffer, string label = null)
            => _api.RunBuffer(buffer, label);
        public void StopBuffer(ProgramBuffer buffer)
            => _api.StopBuffer(buffer);
        public ProgramStates GetProgramState(ProgramBuffer buffer)
            => _api.GetProgramState(buffer);
        public void ClearBuffer(ProgramBuffer buffer, int start, int end)
            => _api.ClearBuffer(buffer, start, end);
        public void AppendBuffer(ProgramBuffer buffer, string text)
            => _api.AppendBuffer(buffer, text);
        public void CompileBuffer(ProgramBuffer buffer)
            => _api.CompileBuffer(buffer);
        public double GetDBufferIndex()
            => _api.GetDBufferIndex();

        #endregion

        #region PEG/DO設定 ===

        public void SetCallbackMask(Interrupts @event, ulong mask) => _api.SetCallbackMask(@event, mask);
        public void EnableEvent(Interrupts interruptMask) => _api.EnableEvent(interruptMask);
        public void DisableEvent(Interrupts interruptMask) => _api.DisableEvent(interruptMask);
        public ulong GetCallbackMask(Interrupts interruptMask) => _api.GetCallbackMask(interruptMask);
        public void PegIncNT(MotionFlags flags, Axis axis, double width, double firstPoint, double interval, double lastPoint, int tbNumber, double tbPeriodMs)
            => _api.PegIncNT(flags, axis, width, firstPoint, interval, lastPoint, tbNumber, tbPeriodMs);
        public void PegRandomNT(MotionFlags flags, Axis axis, double width, int mode, int firstIndex, int lastIndex, string pointArray, string stateArray, int tbNumber, double tbPeriodMs)
            => _api.PegRandomNT(flags, axis, width, mode, firstIndex, lastIndex, pointArray, stateArray, tbNumber, tbPeriodMs);
        public void StartPegNT(Axis axis) => _api.StartPegNT(axis);
        public void StopPegNT(Axis axis) => _api.StopPegNT(axis);
        public void AssignPegOutputsNT(Axis axis, int outputIndex, int bitNumber)
            => _api.AssignPegOutputsNT(axis, outputIndex, bitNumber);

        #endregion

        #region 指令/交易/命令 ===

        public string Transaction(string command) => _api.Transaction(command);
        public void Command(string outBuf) => _api.Command(outBuf);
        public void CommandAsync(string outBuf) => _api.CommandAsync(outBuf);

        #endregion

        #region Digital I/O ===

        public int GetInputPort(int port) => _api.GetInputPort(port);
        public int GetOutputPort(int port) => _api.GetOutputPort(port);
        public int GetInput(int port, int bit) => _api.GetInput(port, bit);
        public int GetOutput(int port, int bit) => _api.GetOutput(port, bit);
        public void SetOutputPort(int port, byte value) => _api.SetOutputPort(port, value);
        public void SetOutput(int port, int bit, int value) => _api.SetOutput(port, bit, value);

        #endregion

        public void SetVelocity(Axis axis, double velocity)
        {
            if (_api.GetAxesCount() > 1) _api.SetVelocity(axis, velocity);
        }
        public void SetVelocityImm(Axis axis, double velocity) 
        { 
            if (_api.GetAxesCount() > 1) _api.SetVelocityImm(axis, velocity); 
        }
        public void SetAcceleration(Axis axis, double acc)
        {
            if (_api.GetAxesCount() > 1) _api.SetAcceleration(axis, acc);
        }
        public void SetAccelerationImm(Axis axis, double acc)
        {
            if (_api.GetAxesCount() > 1) _api.SetAccelerationImm(axis, acc);
        }
        public void SetDeceleration(Axis axis, double dec)
        {
            if (_api.GetAxesCount() > 1) _api.SetDeceleration(axis, dec);
        }
        public void SetDecelerationImm(Axis axis, double dec)
        {
            if (_api.GetAxesCount() > 1) _api.SetDecelerationImm(axis, dec);
        }
        public void SetKillDeceleration(Axis axis, double kdec)
        {
            if (_api.GetAxesCount() > 1) _api.SetKillDeceleration(axis, kdec);
        }
        public void SetKillDecelerationImm(Axis axis, double kdec)
        {
            if (_api.GetAxesCount() > 1) _api.SetKillDecelerationImm(axis, kdec);
        }
        public void SetJerk(Axis axis, double jerk)
        {
            if (_api.GetAxesCount() > 1) _api.SetJerk(axis, jerk);
        }
        public void SetJerkImm(Axis axis, double jerk)
        {
            if (_api.GetAxesCount() > 1) _api.SetJerkImm(axis, jerk);
        }
        public void Enable(Axis axis)
        {
            if (_api.GetAxesCount() > 1) _api.Enable(axis);
        }
        public void EnableM(Axis[] axes)
        {
            if (_api.GetAxesCount() > 1) _api.EnableM(axes);
        }
        public void Disable(Axis axis)
        {
            if (_api.GetAxesCount() > 1) _api.Disable(axis);
        }
        public void DisableM(Axis[] axes)
        {
            if (_api.GetAxesCount() > 1) _api.DisableM(axes);
        }
        public void DisableAll()
        {
            if (_api.GetAxesCount() > 1) _api.DisableAll();
        }
        public void SetFPosition(Axis axis, double pos)
        {
            if (_api.GetAxesCount() > 1) _api.SetFPosition(axis, pos);
        }
        public void ToPoint(MotionFlags flags, Axis axis, double pos)
        {
            if (_api.GetAxesCount() > 1) _api.ToPoint(flags, axis, pos);
        }
        public void ToPointM(MotionFlags flags, Axis[] axes, double[] pos)
        {
            if (_api.GetAxesCount() > 1) _api.ToPointM(flags, axes, pos);
        }
        public void Halt(Axis axis)
        {
            if (_api.GetAxesCount() > 1) _api.Halt(axis);
        }
        public void HaltM(Axis[] axes)
        {
            if (_api.GetAxesCount() > 1) _api.HaltM(axes);
        }
        public void Jog(MotionFlags flags, Axis axis, double v)
        {
            if (_api.GetAxesCount() > 1) _api.Jog(flags, axis, v);
        }
        public void JogM(MotionFlags flags, Axis[] axes, GlobalDirection[] dirs, double v)
        {
            if (_api.GetAxesCount() > 1) _api.JogM(flags, axes, dirs, v);
        }
        public void WaitLogicalMotionEnd(Axis axis, int timeoutMs)
        {
            if (_api.GetAxesCount() > 1) _api.WaitLogicalMotionEnd(axis, timeoutMs);
        }
        public void WaitMotionEnd(Axis axis, int timeoutMs)
        {
            if (_api.GetAxesCount() > 1) _api.WaitMotionEnd(axis, timeoutMs);
        }
        public int GetMotorState(Axis axis)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE)
                return 0;

            int idx = (int)axis;
            var result = (int[])_api.ReadVariableAsVector("MST", ProgramBuffer.ACSC_NONE, idx, idx);
            if (result == null || result.Length == 0)
                return 0;

            return result[0];
        }

        public double GetFPosition(Axis axis)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE)
                return 0.0;

            int idx = (int)axis;
            var result = (double[])_api.ReadVariableAsVector("FPOS", ProgramBuffer.ACSC_NONE, idx, idx);
            if (result == null || result.Length == 0)
                return 0.0;

            return result[0];
        }
    }
}