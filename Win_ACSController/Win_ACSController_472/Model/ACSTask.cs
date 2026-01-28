using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Win_ACSController_472.Interface;
using Win_SuperBBase_DLL.DeviceTask;
using Win_SuperBBase_DLL.Model;

namespace Win_ACSController_472.Model
{
    public class AcsMoveTask : IDeviceTask
    {
        #region Fields

        private readonly IAcsControllerService _acs;
        private readonly TimeSpan _pollTimeout;
        private readonly TimeSpan _moveTimeout;
        private readonly TimeSpan _extraTimeout;
        private readonly bool _waitUntilAxisStop;

        #endregion

        #region Properties

        public MotionTaskCommand Action { get; }
        public Axis Axis { get; }
        public Axis DependencyAxis { get; }
        public double Position { get; }
        public double DependencyPosition { get; }
        public string Description { get; }
        public double TakeTime { get; set; }
        public DeviceTaskType TaskType => DeviceTaskType.Motion;
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;

        #endregion

        public AcsMoveTask(
            IAcsControllerService acs, 
            Axis axis, 
            Axis dependencyAxis, 
            MotionTaskCommand action, 
            double position,
            double dependencyPosition = 0, 
            bool waitUntilAxisStop = false, 
            string description = "",
            TimeSpan pollTimeout = default,
            TimeSpan moveTimeout = default,
            TimeSpan extraTimeout = default)
        {
            _acs = acs;
            Action = action;
            Axis = axis;
            DependencyAxis = dependencyAxis;
            Position = position;
            DependencyPosition = dependencyPosition;
            _waitUntilAxisStop = waitUntilAxisStop;
            _pollTimeout = pollTimeout == default ? TimeSpan.FromMilliseconds(12) : pollTimeout;
            _moveTimeout = moveTimeout == default ? TimeSpan.FromSeconds(10) : moveTimeout;
            _extraTimeout = extraTimeout;
            Description = string.IsNullOrEmpty(description)
                ? $"{action} {axis} {position}" + (dependencyAxis != Axis.ACSC_NONE ? $", {dependencyAxis} {dependencyPosition}" : "")
                : description;
        }

        public async Task ExecuteAsync(CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            bool isSuccess = false;
            string message = "Done";
            try
            {
                switch (Action)
                {
                    case MotionTaskCommand.MoveTo_Position:
                        {
                            if (Axis != Axis.ACSC_NONE)
                            {
                                if (_waitUntilAxisStop)
                                    await WaitUntilAsync(() => !_acs.IsMoving(Axis), _moveTimeout, token);
                                _acs.MoveToPoint(Axis, Position, isRelative: false);
                                await _acs.WaitAxesSettledAsync(
                                        new[] { Axis, Axis.ACSC_NONE },
                                        totalTimeout: _moveTimeout,
                                        settleWindow: TimeSpan.FromMilliseconds(15),
                                        settlePoll: TimeSpan.FromMilliseconds(5),
                                        velThreshold: 0.01,
                                        peThreshold: 0.5,
                                        token: token
                                    ).ConfigureAwait(false);
                            }
                            else if (DependencyAxis != Axis.ACSC_NONE)
                            {
                                if (_waitUntilAxisStop)
                                    await WaitUntilAsync(() => !_acs.IsMoving(DependencyAxis), _moveTimeout, token);
                                _acs.MoveToPoint(DependencyAxis, Position, isRelative: false);
                                await _acs.WaitAxesSettledAsync(
                                        new[] { DependencyAxis, Axis.ACSC_NONE },
                                        totalTimeout: _moveTimeout,
                                        settleWindow: TimeSpan.FromMilliseconds(15),
                                        settlePoll: TimeSpan.FromMilliseconds(5),
                                        velThreshold: 0.01,
                                        peThreshold: 0.5,
                                        token: token
                                    ).ConfigureAwait(false);
                            }
                            isSuccess = true;
                            break;
                        }
                    case MotionTaskCommand.MoveTo_Position_Axes:
                        {
                            if (Axis != Axis.ACSC_NONE && DependencyAxis != Axis.ACSC_NONE)
                            {
                                if (_waitUntilAxisStop)
                                    await WaitUntilAsync(() => !_acs.IsMoving(Axis) && !_acs.IsMoving(DependencyAxis), _moveTimeout, token);
                                _acs.MoveAxesToPoint(new[] { Axis, DependencyAxis, Axis.ACSC_NONE }, new[] { Position, DependencyPosition, 0 }, isRelative: false);
                                await _acs.WaitAxesSettledAsync(
                                        new[] { Axis, DependencyAxis, Axis.ACSC_NONE },
                                        totalTimeout: _moveTimeout,
                                        settleWindow: TimeSpan.FromMilliseconds(12),
                                        settlePoll: TimeSpan.FromMilliseconds(6),
                                        velThreshold: 0.01,
                                        peThreshold: 0.5,
                                        token: token
                                    ).ConfigureAwait(false);
                            }
                            isSuccess = true;
                            break;
                        }
                    case MotionTaskCommand.Set_Velocity:
                        {
                            if (Axis != Axis.ACSC_NONE && Position > 0)
                            {
                                var axisVel = _acs.ActualVelocity(Axis);
                                if (axisVel != Position)
                                {
                                    if (_waitUntilAxisStop)
                                        await WaitUntilAsync(() => !_acs.IsMoving(Axis), _moveTimeout, token);
                                    Debug.WriteLine($"Change {Axis} Velocity {axisVel} => {Position}");
                                    await _acs.SetAxisVelocityAsync(Axis, Position);
                                    if (_waitUntilAxisStop)
                                        await WaitUntilAsync(() => !_acs.IsMoving(Axis), _moveTimeout, token);
                                }
                            }
                            if (DependencyAxis != Axis.ACSC_NONE && DependencyPosition > 0)
                            {
                                var dependencyAxisVel = _acs.ActualVelocity(DependencyAxis);
                                if (dependencyAxisVel != DependencyPosition)
                                {
                                    if (_waitUntilAxisStop)
                                        await WaitUntilAsync(() => !_acs.IsMoving(DependencyAxis), _moveTimeout, token);
                                    Debug.WriteLine($"Change {DependencyAxis} Velocity {dependencyAxisVel} => {DependencyPosition}");
                                    await _acs.SetAxisVelocityAsync(DependencyAxis, DependencyPosition);
                                    if (_waitUntilAxisStop)
                                        await WaitUntilAsync(() => !_acs.IsMoving(DependencyAxis), _moveTimeout, token);
                                }
                            }
                            isSuccess = true;
                            break;
                        }
                    case MotionTaskCommand.Halt:
                        {
                            if (Axis != Axis.ACSC_NONE)
                                _acs.HaltAxis(Axis);
                            isSuccess = true;
                            break;
                        }
                    case MotionTaskCommand.Wait_Until_Stop:
                        {
                            var axesToWait = (Axis != Axis.ACSC_NONE && DependencyAxis != Axis.ACSC_NONE)
                                ? new[] { Axis, DependencyAxis, Axis.ACSC_NONE }
                                : (Axis != Axis.ACSC_NONE)
                                ? new[] { Axis, Axis.ACSC_NONE }
                                : new[] { DependencyAxis, Axis.ACSC_NONE };

                            await _acs.WaitAxesStopAsync(
                                    axesToWait,
                                    timeoutMs: (int)_moveTimeout.TotalMilliseconds,
                                    token: token,
                                    logical: false /* physical end */
                                ).ConfigureAwait(false);

                            await _acs.WaitAxesSettledAsync(
                                    axesToWait,
                                    totalTimeout: TimeSpan.FromMilliseconds(48),      // 不需要太長；50 ms 夠用
                                    settleWindow: TimeSpan.FromMilliseconds(12),      // 建議 10–20 ms
                                    settlePoll: TimeSpan.FromMilliseconds(6),
                                    velThreshold: 0.01,                               // 依工程單位
                                    peThreshold: 0.5,                                 // 依精度需求
                                    token: token
                                ).ConfigureAwait(false);

                            isSuccess = true;
                            break;
                        }
                    case MotionTaskCommand.Wait_Until_Position:
                        {
                            var axesToWait = (Axis != Axis.ACSC_NONE && DependencyAxis != Axis.ACSC_NONE)
                                ? new[] { Axis, DependencyAxis, Axis.ACSC_NONE }
                                : (Axis != Axis.ACSC_NONE)
                                ? new[] { Axis, Axis.ACSC_NONE }
                                : new[] { DependencyAxis, Axis.ACSC_NONE };

                            // 一次到位：WaitMotionEnd + 極短安定窗（B 模式）
                            await _acs.WaitAxesSettledAsync(
                                axesToWait,
                                totalTimeout: _moveTimeout,                        // 例如 10 s，視行程而定
                                settleWindow: TimeSpan.FromMilliseconds(12),       // 建議 10–20 ms
                                settlePoll: TimeSpan.FromMilliseconds(6),
                                velThreshold: 0.01,
                                peThreshold: 0.5,
                                token: token
                            ).ConfigureAwait(false);

                            isSuccess = true;
                            break;
                        }
                    case MotionTaskCommand.Wait_Until_Settled:
                        {
                            var axesToWait = (Axis != Axis.ACSC_NONE && DependencyAxis != Axis.ACSC_NONE)
                                ? new[] { Axis, DependencyAxis, Axis.ACSC_NONE }
                                : (Axis != Axis.ACSC_NONE)
                                ? new[] { Axis, Axis.ACSC_NONE }
                                : new[] { DependencyAxis, Axis.ACSC_NONE };

                            await _acs.WaitAxesSettledAsync(
                                    axesToWait,
                                    totalTimeout: _moveTimeout,                       // 依行程設定的總 timeout
                                    settleWindow: TimeSpan.FromMilliseconds(12),      // 建議 15–20 ms
                                    settlePoll: TimeSpan.FromMilliseconds(6),         // 5 ms 很合適
                                    velThreshold: 0.01,                               // 依工程單位微調
                                    peThreshold: 0.5,                                 // 依工藝容差微調
                                    token: token
                                ).ConfigureAwait(false);

                            isSuccess = true;
                            break;
                        }
                    default:
                        message = $"Unknown action: {Action}";
                        break;
                }

                if ((_extraTimeout - sw.Elapsed).TotalMilliseconds > 0)
                {
                    await Task.Delay(_extraTimeout - sw.Elapsed, token);
                }
                //Debug.WriteLine($"[ExecuteAsync] {Axis}, {DependencyAxis} Take: {sw.ElapsedMilliseconds} ms");
            }
            catch (OperationCanceledException)
            {
                message = "Canceled";
                throw;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                throw;
            }
            finally
            {
                TakeTime = sw.Elapsed.TotalMilliseconds;
                OnTaskCompleted(isSuccess, message);
            }
        }

        protected virtual void OnTaskCompleted(bool isSuccess, string errorMessage)
        {
            TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(isSuccess, errorMessage));
        }

        private async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout, CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            while (!condition())
            {
                token.ThrowIfCancellationRequested();
                if (sw.Elapsed > timeout) break;
                await Task.Delay(_pollTimeout, token).ConfigureAwait(false);
            }
            //Debug.WriteLine($"WaitUntilAsync Take: {sw.ElapsedMilliseconds} ms");
        }

        private async Task WaitUntilPositionStableAsync(
            Axis axis,
            double threshold,
            TimeSpan stableDuration,
            CancellationToken token)
        {
            Stopwatch swStable = null;
            double lastPosition = _acs.FeedbackPosition(axis);

            while (true)
            {
                token.ThrowIfCancellationRequested();
                double currentPosition = _acs.FeedbackPosition(axis);

                if (Math.Abs(currentPosition - lastPosition) < threshold)
                {
                    // 進入穩定計時
                    if (swStable == null)
                        swStable = Stopwatch.StartNew();
                    else if (swStable.Elapsed >= stableDuration)
                        break; // 已穩定
                }
                else
                {
                    // 有變化，重置穩定計時
                    swStable = null;
                }

                lastPosition = currentPosition;
                await Task.Delay(_pollTimeout, token).ConfigureAwait(false);
            }
            Debug.WriteLine($"WaitUntilPositionStableAsync finished.");
        }
        private async Task WaitUntilAxesPositionStableAsync(
            Axis[] axes,
            double threshold,
            TimeSpan stableDuration,
            CancellationToken token)
        {
            Stopwatch swStable = null;
            var lastPositions = axes.Select(ax => _acs.FeedbackPosition(ax)).ToArray();

            while (true)
            {
                token.ThrowIfCancellationRequested();
                bool allStable = true;
                for (int i = 0; i < axes.Length; i++)
                {
                    double currentPosition = _acs.FeedbackPosition(axes[i]);
                    if (Math.Abs(currentPosition - lastPositions[i]) >= threshold)
                    {
                        allStable = false;
                        break;
                    }
                }

                if (allStable)
                {
                    if (swStable == null)
                        swStable = Stopwatch.StartNew();
                    else if (swStable.Elapsed >= stableDuration)
                        break; // 全部軸都穩定
                }
                else
                {
                    swStable = null;
                }

                for (int i = 0; i < axes.Length; i++)
                    lastPositions[i] = _acs.FeedbackPosition(axes[i]);

                await Task.Delay(_pollTimeout, token).ConfigureAwait(false);
            }
            Debug.WriteLine($"WaitUntilAxesPositionStableAsync finished.");
        }
    }

    public class AcsRunBufferTask : IDeviceTask
    {
        #region Fields

        private readonly IAcsControllerService _acs;
        private readonly ProgramBuffer _programBuffer;
        private readonly TimeSpan _pollTimeout;
        private readonly TimeSpan _moveTimeout;
        private readonly TimeSpan _extraTimeout;

        #endregion

        #region Properties

        public DeviceTaskType TaskType => DeviceTaskType.Motion;
        public string Description { get; }
        public double TakeTime { get; set; }
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;

        #endregion

        public AcsRunBufferTask(
            IAcsControllerService acs,
            ProgramBuffer bufferIndex,
            TimeSpan pollTimeout = default,
            TimeSpan moveTimeout = default,
            TimeSpan extraTimeout = default,
            string description = "")
        {
            _acs = acs;
            _programBuffer = bufferIndex;
            _pollTimeout = pollTimeout == default ? TimeSpan.FromMilliseconds(12) : pollTimeout;
            _moveTimeout = moveTimeout == default ? TimeSpan.FromSeconds(30) : moveTimeout;
            _extraTimeout = extraTimeout;
            Description = string.IsNullOrEmpty(description)
                ? $"Run Buffer {_programBuffer}"
                : description;
        }

        public async Task ExecuteAsync(CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            bool isSuccess = false;
            string message = "Done";
            try
            {
                _acs.RunBufferProgram(_programBuffer);

                // 等待 buffer 執行結束
                await WaitUntilAsync(() =>
                {
                    var state = _acs.GetBufferProgramState(_programBuffer);
                    //ProgramStates.ACSC_PST_COMPILED | ProgramStates.ACSC_PST_RUN
                    message = $"state:{state}";
                    return (state & ProgramStates.ACSC_PST_RUN) == 0;
                }, _moveTimeout, token);

                if ((_extraTimeout - sw.Elapsed).TotalMilliseconds > 0)
                {
                    await Task.Delay(_extraTimeout - sw.Elapsed, token);
                }
                isSuccess = true;
            }
            catch (OperationCanceledException)
            {
                message = "Canceled";
                throw;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                throw;
            }
            finally
            {
                TakeTime = sw.Elapsed.TotalMilliseconds;
                OnTaskCompleted(isSuccess, message);
            }
        }

        protected virtual void OnTaskCompleted(bool isSuccess, string errorMessage)
        {
            TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(isSuccess, errorMessage));
        }

        private async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout, CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            while (!condition())
            {
                token.ThrowIfCancellationRequested();
                if (sw.Elapsed > timeout) break;
                await Task.Delay(_pollTimeout, token).ConfigureAwait(false);
            }
            Debug.WriteLine($"WaitUntilAsync Take: {sw.ElapsedMilliseconds} ms");
        }
    }

    public class ACSTaskCommandMessage : BaseDeviceTaskCommandMessage
    {
        public ACSTaskCommandMessage(string sourceModule, MotionTaskCommand taskCommand, Dictionary<string, string> parameters = null) : base(sourceModule)
        {
            Instruction = taskCommand;
            if (parameters != null) Parameters = parameters;
        }
        public MotionTaskCommand Instruction { get; }
        public override string CommandType => "ACSTaskCommand";
        public Dictionary<string, string> Parameters { get; set; } = new Dictionary<string, string>();
    }
}
