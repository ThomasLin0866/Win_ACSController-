using ACS.SPiiPlusNET;
using EasyMotion.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using Win_ACSController_472.Adapt;
using Win_ACSController_472.Interface;

namespace EasyMotion.Services
{
    public class EasyMotionService : IEasyMotionService
    {
        private readonly IAcsApiAdapt _acsApiAdapt;
        private readonly IBufferControlService _bufferControlService;
        private readonly IMotionControlService _motionControlService;
        private readonly IIOControlService _ioControlService;

        private readonly DispatcherTimer _monitorTimer;
        private readonly List<EasyAxisState> _axisStates;
        private bool _isPolling;

        public event Action<IReadOnlyList<EasyAxisState>> AxisStatesUpdated;
        public event Action<string> ErrorOccurred;
        public event Action<bool> ConnectionStateChanged;
        public event Action<Dictionary<int, ProgramStates>> BufferStatesUpdated;
        public event Action<string> ProgramErrorUpdated;

        public bool IsConnected => _acsApiAdapt != null && _acsApiAdapt.IsConnected;

        public EasyMotionService(
            IAcsApiAdapt acsApiAdapt,
            IBufferControlService bufferControlService,
            IMotionControlService motionControlService,
            IIOControlService ioControlService)
        {
            _acsApiAdapt = acsApiAdapt ?? throw new ArgumentNullException(nameof(acsApiAdapt));
            _bufferControlService = bufferControlService ?? throw new ArgumentNullException(nameof(bufferControlService));
            _motionControlService = motionControlService ?? throw new ArgumentNullException(nameof(motionControlService));
            _ioControlService = ioControlService ?? throw new ArgumentNullException(nameof(ioControlService));

            _axisStates = Enumerable.Range(0, 10).Select(i => new EasyAxisState
            {
                AxisNo = (Axis)i,
                Name = $"Axis{i}"
            }).ToList();

            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
        }

        public bool Connect(string ip, int port)
        {
            try
            {
                if (IsConnected) Disconnect();

                _acsApiAdapt.OpenCommEthernetTCP(ip, port);

                ConnectionStateChanged?.Invoke(IsConnected);
                if (IsConnected)
                {
                    StartMonitoring();
                    RefreshAxisStates();
                }

                return IsConnected;
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Connect failed: {ex.Message}");
                ConnectionStateChanged?.Invoke(false);
                return false;
            }
        }

        public void Disconnect()
        {
            try
            {
                StopMonitoring();
                _acsApiAdapt.CloseConnection();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Disconnect failed: {ex.Message}");
            }
            finally
            {
                ConnectionStateChanged?.Invoke(false);
            }
        }

        public void StartMonitoring()
        {
            if (!_monitorTimer.IsEnabled)
                _monitorTimer.Start();
        }

        public void StopMonitoring()
        {
            if (_monitorTimer.IsEnabled)
                _monitorTimer.Stop();
        }

        public string GetLastError()
        {
            try
            {
                int errorCode = _acsApiAdapt.GetLastError();
                if (errorCode == 0) 
                    return string.Empty;
                string errorString = _acsApiAdapt.GetErrorString(errorCode);
                return $"({errorCode}): {errorString}";
            }
            catch
            {
                return "Unknown error";
            }
        }

        public void EnableAxis(Axis axis)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE) return;

            _acsApiAdapt.Enable(axis);
            RefreshAxisStates();
        }

        public void DisableAxis(Axis axis)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE) return;

            _acsApiAdapt.Disable(axis);
            RefreshAxisStates();
        }

        public void MoveRelative(Axis axis, double distance)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE) return;

            _motionControlService.MoveToPoint(axis, distance, true);
        }

        public void MoveAbsolute(Axis axis, double position)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE) return;

            _motionControlService.MoveToPoint(axis, position, false);
        }

        public void JogPositive(Axis axis, double velocity)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE) return;

            _motionControlService.JogAxis(axis, Math.Abs(velocity), true);
        }

        public void JogNegative(Axis axis, double velocity)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE) return;

            _motionControlService.JogAxis(axis, -Math.Abs(velocity), true);
        }

        public void HaltAxis(Axis axis)
        {
            if (!IsConnected || axis == Axis.ACSC_NONE) return;

            _acsApiAdapt.Halt(axis);
        }

        public void HaltAll()
        {
            if (!IsConnected) return;

            foreach (var axis in _axisStates)
            {
                _acsApiAdapt.Halt(axis.AxisNo);
            }
        }

        public IReadOnlyList<EasyAxisState> GetAxisStates()
        {
            return _axisStates.Select(CloneState).ToList();
        }

        public ProgramStates GetProgramState(ProgramBuffer buffer)
        {
            if (!IsConnected)
                return ProgramStates.ACSC_NONE;

            try
            {
                return _bufferControlService.GetBufferProgramState(buffer);
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"GetProgramState failed: {ex.Message}");
                return ProgramStates.ACSC_NONE;
            }
        }

        public string GetProgramError(ProgramBuffer buffer)
        {
            if (!IsConnected)
                return "Not connected";
            try
            {
                int errorCode = _acsApiAdapt.GetProgramErrorCode(buffer);
                if (errorCode == 0) 
                    return string.Empty;
                string errorString = _acsApiAdapt.GetErrorString(errorCode);
                return $"({errorCode}): {errorString}";
            }
            catch (Exception ex)
            {
                return $"Error retrieving program error: {ex.Message}";
            }
        }

        public void RunBufferProgram(ProgramBuffer buffer, string label = null)
        {
            if (!IsConnected)
                return;

            try
            {
                _bufferControlService.RunBufferProgram(buffer, label);
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"RunBufferProgram failed: {ex.Message}");
            }
        }

        public void StopBufferProgram(ProgramBuffer buffer)
        {
            if (!IsConnected)
                return;

            try
            {
                _bufferControlService.StopBufferProgram(buffer);
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"StopBufferProgram failed: {ex.Message}");
            }
        }

        public void RunBufferProgram(int buffer, string label = null)
        {
            RunBufferProgram((ProgramBuffer)buffer, label);
        }

        public void CompileBuffer(ProgramBuffer buffer)
        {
            if (!IsConnected)
                return;

            try
            {
                _bufferControlService.CompileBuffer(buffer);
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"CompileBuffer failed: {ex.Message}");
            }
        }

        public void CompileBuffer(int buffer)
        {
            CompileBuffer((ProgramBuffer)buffer);
        }

        private void MonitorTimer_Tick(object sender, EventArgs e)
        {
            if (_isPolling || !IsConnected)
                return;

            _isPolling = true;
            try
            {
                RefreshAxisStates();
                RefreshBufferStates();
                RefreshProgramError();
                string errorMsg = GetLastError();
                if (!string.IsNullOrEmpty(errorMsg))
                {
                    ErrorOccurred?.Invoke($"Last error: {errorMsg}");
                }
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Monitor error: {ex.Message}");
            }
            finally
            {
                _isPolling = false;
            }
        }

        private void RefreshAxisStates()
        {
            foreach (var axis in _axisStates)
            {
                axis.IsEnabled = ReadAxisEnabled(axis.AxisNo);
                axis.FeedbackPosition = ReadAxisFeedbackPosition(axis.AxisNo);
            }

            AxisStatesUpdated?.Invoke(_axisStates.Select(CloneState).ToList());
        }

        private void RefreshBufferStates()
        {
            var states = new Dictionary<int, ProgramStates>();

            for (int i = 0; i <= 9; i++)
            {
                var buffer = (ProgramBuffer)i;
                states[i] = GetProgramState(buffer);
            }

            BufferStatesUpdated?.Invoke(states);
        }

        private void RefreshProgramError()
        {
            try
            {
                string error = GetProgramErrorSafe();
                ProgramErrorUpdated?.Invoke(error ?? string.Empty);
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Read ProgramError failed: {ex.Message}");
            }
        }

        private string GetProgramErrorSafe()
        {
            if (!IsConnected)
                return string.Empty;

            for (int i = 0; i <= 9; i++)
            {
                var buffer = (ProgramBuffer)i;
                string error = GetProgramError(buffer);

                if (!string.IsNullOrWhiteSpace(error))
                    return $"Buffer {i}: {error}";
            }

            return string.Empty;
        }

        private bool ReadAxisEnabled(Axis axis)
        {
            try
            {
                int mst = _acsApiAdapt.GetMotorState(axis);
                return (mst & (1 << 0)) != 0;
            }
            catch
            {
                return false;
            }
        }

        private double ReadAxisFeedbackPosition(Axis axis)
        {
            try
            {
                return _acsApiAdapt.GetFPosition(axis);
            }
            catch
            {
                return 0.0;
            }
        }

        private static EasyAxisState CloneState(EasyAxisState src)
        {
            return new EasyAxisState
            {
                AxisNo = src.AxisNo,
                Name = src.Name,
                IsEnabled = src.IsEnabled,
                IsReverse = src.IsReverse,
                FeedbackPosition = src.FeedbackPosition,
                IsMoving = src.IsMoving,
                IsInPosition = src.IsInPosition,
                FaultStatus = src.FaultStatus
            };
        }

        public void Dispose()
        {
            StopMonitoring();
            _monitorTimer.Tick -= MonitorTimer_Tick;
        }
    }
}