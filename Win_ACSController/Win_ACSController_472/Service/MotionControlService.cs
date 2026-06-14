using ACS.SPiiPlusNET;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Win_ACSController_472.Adapt;
using Win_ACSController_472.Interface;

namespace Win_ACSController_472.Service
{
    /// <summary>
    /// 專責運動控制（單軸/多軸移動、停止、速度/加減速/抖動設定等）
    /// </summary>
    public class MotionControlService : IMotionControlService
    {
        private readonly IAcsApiAdapt _acs;

        public MotionControlService(IAcsApiAdapt acsApiAdapt)
        {
            _acs = acsApiAdapt ?? throw new ArgumentNullException(nameof(acsApiAdapt));
        }

        public void EnableAxis(Axis axis)
        {
            if (axis == Axis.ACSC_NONE) return;
            _acs.Enable(axis);
        }

        public void EnableAxes(Axis[] axes)
        {
            if (axes == null) return;
            _acs.EnableM(axes);
        }

        public void DisableAxis(Axis axis)
        {
            if (axis == Axis.ACSC_NONE) return;
            _acs.Disable(axis);
        }

        public void DisableAxes(Axis[] axes)
        {
            if (axes == null) return;
            _acs.DisableM(axes);
        }

        public void DisableAllAxes()
        {
            _acs.DisableAll();
        }

        public void SetAxisVelocity(Axis axis, double velocity, bool immediate = true)
        {
            if (axis == Axis.ACSC_NONE) return;
            if (immediate)
                _acs.SetVelocityImm(axis, velocity);
            else
                _acs.SetVelocity(axis, velocity);
        }

        public void SetAxisAcceleration(Axis axis, double acceleration, bool immediate = true)
        {
            if (axis == Axis.ACSC_NONE) return;
            if (immediate)
                _acs.SetAccelerationImm(axis, acceleration);
            else
                _acs.SetAcceleration(axis, acceleration);
        }

        public void SetAxisDeceleration(Axis axis, double deceleration, bool immediate = true)
        {
            if (axis == Axis.ACSC_NONE) return;
            if (immediate)
                _acs.SetDecelerationImm(axis, deceleration);
            else
                _acs.SetDeceleration(axis, deceleration);
        }

        public void SetAxisKillDeceleration(Axis axis, double killDeceleration, bool immediate = true)
        {
            if (axis == Axis.ACSC_NONE) return;
            if (immediate)
                _acs.SetKillDecelerationImm(axis, killDeceleration);
            else
                _acs.SetKillDeceleration(axis, killDeceleration);
        }

        public void SetAxisJerk(Axis axis, double jerk, bool immediate = true)
        {
            if (axis == Axis.ACSC_NONE) return;
            if (immediate)
                _acs.SetJerkImm(axis, jerk);
            else
                _acs.SetJerk(axis, jerk);
        }

        public void SetAxisFeedbackPosition(Axis axis, double position)
        {
            if (axis == Axis.ACSC_NONE) return;
            _acs.SetFPosition(axis, position);
        }

        public void MoveToPoint(Axis axis, double targetPosition, bool isRelative = false)
        {
            if (axis == Axis.ACSC_NONE) return;
            _acs.ToPoint(isRelative ? MotionFlags.ACSC_AMF_RELATIVE : 0, axis, targetPosition);
        }

        public async Task MoveToPointAndWaitAsync(Axis axis, double targetPosition, bool isRelative, TimeSpan timeoutMs, CancellationToken token, bool logical = false)
        {
            if (axis == Axis.ACSC_NONE) return;

            _acs.ToPoint(isRelative ? MotionFlags.ACSC_AMF_RELATIVE : 0, axis, targetPosition);

            if (timeoutMs.TotalMilliseconds > 0)
                await WaitAxisStopAsync(axis, (int)timeoutMs.TotalMilliseconds, token, logical).ConfigureAwait(false);
        }

        private Task WaitAxisStopAsync(Axis axis, int timeoutMs, CancellationToken token, bool logical = false)
        {
            return Task.Run(() =>
            {
                using (token.Register(() =>
                {
                    try { _acs.Halt(axis); } catch { }
                }))
                {
                    token.ThrowIfCancellationRequested();
                    TryWaitMotionEnd(axis, timeoutMs, logical);
                }
            }, token);
        }

        public void MoveAxesToPoint(Axis[] axes, double[] targetPositions, bool isRelative = false)
        {
            if (axes == null || targetPositions == null) return;
            _acs.ToPointM(isRelative ? MotionFlags.ACSC_AMF_RELATIVE : 0, axes, targetPositions);
        }

        public async Task MoveAxesToPointAndWaitAsync(Axis[] axes, double[] targetPositions, bool isRelative, TimeSpan timeoutMs, CancellationToken token, bool logical = false)
        {
            if (axes == null || targetPositions == null) return;

            _acs.ToPointM(isRelative ? MotionFlags.ACSC_AMF_RELATIVE : 0, axes, targetPositions);

            if (timeoutMs.TotalMilliseconds > 0)
                await WaitAxesStopAsync(axes, (int)timeoutMs.TotalMilliseconds, token, logical).ConfigureAwait(false);
        }

        public Task WaitAxesStopAsync(Axis[] axes, int timeoutMs, CancellationToken token, bool logical = false)
        {
            if (axes == null || axes.Length == 0)
                return Task.CompletedTask;

            return Task.Run(() =>
            {
                CancellationTokenRegistration ctr = default(CancellationTokenRegistration);
                var sw = Stopwatch.StartNew();

                try
                {
                    ctr = token.Register(() =>
                    {
                        try { _acs.HaltM(axes); } catch { }
                    });

                    token.ThrowIfCancellationRequested();

                    foreach (var axis in axes)
                    {
                        if (axis == Axis.ACSC_NONE) break;

                        var elapsed = (int)sw.ElapsedMilliseconds;
                        var remaining = timeoutMs - elapsed;

                        if (remaining <= 0)
                        {
                            Debug.WriteLine($"WaitAxesStopAsync timeout. timeoutMs={timeoutMs}, elapsed={elapsed}, remaining={remaining}");
                            return;
                        }

                        token.ThrowIfCancellationRequested();

                        if (!TryWaitMotionEnd(axis, remaining * 10, logical))
                            return;

                        if (token.IsCancellationRequested)
                            return;
                    }
                }
                finally
                {
                    sw.Stop();
                    ctr.Dispose();
                }
            });
        }

        private bool TryWaitMotionEnd(Axis axis, int timeoutMs, bool logical)
        {
            try
            {
                if (logical)
                    _acs.WaitLogicalMotionEnd(axis, timeoutMs);
                else
                    _acs.WaitMotionEnd(axis, timeoutMs);

                return true;
            }
            catch (COMException ex) when (IsTimeoutException(ex))
            {
                Debug.WriteLine($"WaitMotionEnd timeout. Axis={axis}, TimeoutMs={timeoutMs}, Exception={ex.Message}");
                return false;
            }
        }

        private bool IsTimeoutException(COMException ex)
        {
            var message = ex.Message ?? string.Empty;

            if (message.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("time out", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            try
            {
                var lastError = _acs.GetLastError();
                var errorString = _acs.GetErrorString(lastError) ?? string.Empty;

                return errorString.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       errorString.IndexOf("time out", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch
            {
                return false;
            }
        }

        public void HaltAxis(Axis axis)
        {
            if (axis == Axis.ACSC_NONE) return;
            _acs.Halt(axis);
        }

        public void HaltAxes(Axis[] axes)
        {
            if (axes == null) return;
            _acs.HaltM(axes);
        }

        public void JogAxis(Axis axis, double velocityOrDirection, bool useVelocityFlag = false)
        {
            if (axis == Axis.ACSC_NONE) return;

            if (useVelocityFlag)
                _acs.Jog(MotionFlags.ACSC_AMF_VELOCITY, axis, velocityOrDirection);
            else
                _acs.Jog(MotionFlags.ACSC_NONE, axis, velocityOrDirection);
        }

        public void JogAxes(Axis[] axes, GlobalDirection[] globalDirections, double velocity, bool useVelocityFlag = false)
        {
            if (axes == null || globalDirections == null) return;

            if (useVelocityFlag)
                _acs.JogM(MotionFlags.ACSC_AMF_VELOCITY, axes, globalDirections, velocity);
            else
                _acs.JogM(MotionFlags.ACSC_NONE, axes, globalDirections, velocity);
        }

        public int GetMotorStateSafe(Axis axis)
        {
            try
            {
                int idx = (int)axis;
                object val = _acs.ReadVariable("MST", ProgramBuffer.ACSC_NONE, idx, idx);
                return Convert.ToInt32(val);
            }
            catch (COMException ex)
            {
                Debug.WriteLine($"COMException in GetMotorStateSafe for axis {axis}: {ex}");
                return -2;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Exception in GetMotorStateSafe for axis {axis}: {ex}");
                return -1;
            }
        }
    }
}