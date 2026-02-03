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
        private readonly TimeSpan _preMoveTimeout;
        private readonly TimeSpan _moveTimeout;
        private readonly TimeSpan _extraTimeout;
        private readonly bool _waitUntilAxisStop;

        private const double DefaultVelThreshold = 0.01;
        private const double DefaultPeThreshold = 0.5;
        private static readonly TimeSpan DefaultSettleWindow = TimeSpan.FromMilliseconds(15);
        private static readonly TimeSpan DefaultSettlePoll = TimeSpan.FromMilliseconds(6);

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
            TimeSpan extraTimeout = default,
            TimeSpan preMoveTimeout = default)
        {
            _acs = acs;
            Action = action;
            Axis = axis;
            DependencyAxis = dependencyAxis;
            Position = position;
            DependencyPosition = dependencyPosition;
            _waitUntilAxisStop = waitUntilAxisStop;
            _pollTimeout = pollTimeout == default ? TimeSpan.FromMilliseconds(12) : pollTimeout;
            _preMoveTimeout = preMoveTimeout == default ? TimeSpan.Zero : preMoveTimeout;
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
                if (_preMoveTimeout > TimeSpan.Zero)
                    await Task.Delay(_preMoveTimeout, token);
                switch (Action)
                {
                    case MotionTaskCommand.MoveTo_Position:
                        {
                            await MoveSingleAxisAndWaitAsync(Axis != Axis.ACSC_NONE ? Axis : DependencyAxis,
                                                     Axis != Axis.ACSC_NONE ? Position : DependencyPosition,
                                                     _waitUntilAxisStop, token);
                            isSuccess = true;
                            break;
                        }
                    case MotionTaskCommand.MoveTo_Position_Axes:
                        await MoveAxesAndWaitAsync(_waitUntilAxisStop, token);
                        isSuccess = true;
                        break;
                    case MotionTaskCommand.Set_Velocity:
                        await SetAxesVelocityAsync(_waitUntilAxisStop, token);
                        isSuccess = true;
                        break;
                    case MotionTaskCommand.Halt:
                        foreach (var ax in BuildAxesArray(Axis, DependencyAxis))
                            if (ax != Axis.ACSC_NONE)
                                _acs.HaltAxis(ax);
                        isSuccess = true;
                        break;
                    case MotionTaskCommand.Wait_Until_Stop:
                    case MotionTaskCommand.Wait_Until_Position:
                    case MotionTaskCommand.Wait_Until_Settled:
                        {
                            var axesToWait = BuildAxesArray(Axis, DependencyAxis);
                            if (Action == MotionTaskCommand.Wait_Until_Stop)
                            {
                                await _acs.WaitAxesStopAsync(
                                    axesToWait,
                                    timeoutMs: (int)_moveTimeout.TotalMilliseconds,
                                    token: token,
                                    logical: false
                                ).ConfigureAwait(false);

                                await _acs.WaitAxesSettledAsync(
                                    axesToWait,
                                    totalTimeout: TimeSpan.FromMilliseconds(48),
                                    settleWindow: DefaultSettleWindow,
                                    settlePoll: DefaultSettlePoll,
                                    velThreshold: DefaultVelThreshold,
                                    peThreshold: DefaultPeThreshold,
                                    token: token
                                ).ConfigureAwait(false);
                            }
                            else
                            {
                                await _acs.WaitAxesSettledAsync(
                                    axesToWait,
                                    totalTimeout: _moveTimeout,
                                    settleWindow: DefaultSettleWindow,
                                    settlePoll: DefaultSettlePoll,
                                    velThreshold: DefaultVelThreshold,
                                    peThreshold: DefaultPeThreshold,
                                    token: token
                                ).ConfigureAwait(false);
                            }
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
            }
            catch (OperationCanceledException)
            {
                message = "Canceled";
                HaltAllRelatedAxes();
                throw;
            }
            catch (Exception ex)
            {
                message = ex.ToString();
                HaltAllRelatedAxes();
                throw;
            }
            finally
            {
                TakeTime = sw.Elapsed.TotalMilliseconds;
                OnTaskCompleted(isSuccess, message);
            }
        }

        protected virtual Axis[] BuildAxesArray(params Axis[] axes)
        {
            var list = axes
                .Where(ax => ax != Axis.ACSC_NONE)
                .Distinct()
                .ToList();
            if (list.Count == 0)
                return new[] { Axis.ACSC_NONE };
            list.Add(Axis.ACSC_NONE);
            return list.ToArray();
        }

        protected virtual void HaltAllRelatedAxes()
        {
            foreach (var ax in BuildAxesArray(Axis, DependencyAxis))
            {
                if (ax != Axis.ACSC_NONE)
                    _acs.HaltAxis(ax);
            }
        }

        protected (Axis[] axes, double[] positions) BuildAxesAndPositions()
        {
            var axes = BuildAxesArray(Axis, DependencyAxis);
            var posList = new List<double>();
            foreach (var ax in axes)
            {
                if (ax == Axis.ACSC_NONE)
                    posList.Add(0);
                else if (ax == Axis)
                    posList.Add(Position);
                else if (ax == DependencyAxis)
                    posList.Add(DependencyPosition);
                else
                    posList.Add(0);
            }
            return (axes, posList.ToArray());
        }

        private void ReportAcsTaskResult(
            string sourceModule,
            MotionTaskCommand command,
            Axis[] axesInvolved,
            IAcsControllerService acsService,
            bool isSuccess,
            string errorMessage,
            bool isAllAxesInSafePosition,
            IReadOnlyList<Axis> errorAxes = null,
            string errorDetail = null)
        {
            // 取得每個軸的最終位置
            var finalPositions = new Dictionary<Axis, double>();
            foreach (var ax in axesInvolved)
            {
                if (ax != Axis.ACSC_NONE)
                    finalPositions[ax] = acsService.FeedbackPosition(ax);
            }

            var msg = new ACSTaskCommandMessage(sourceModule, command, null)
            {
                AxesInvolved = axesInvolved.Where(ax => ax != Axis.ACSC_NONE).ToArray(),
                FinalPositions = finalPositions,
                IsAllAxesInSafePosition = isAllAxesInSafePosition,
                ErrorAxes = errorAxes ?? Array.Empty<Axis>(),
                ErrorDetail = errorDetail,
                // 你也可以填入 Parameters 或其他欄位
            };

            // 這裡可以將 msg 傳遞給 UI、流程控制、日誌系統等
            // 例如：
            // Messenger.Default.Send(msg);
            // 或
            // _logger.LogAcsTaskResult(msg);
        }

        protected virtual void OnTaskCompleted(bool isSuccess, string errorMessage)
        {
            // 取得本次參與的軸
            var axes = BuildAxesArray(Axis, DependencyAxis);
            // 假設安全判斷邏輯如下（可依實際需求調整）
            bool isAllSafe = axes.All(ax => ax == Axis.ACSC_NONE || _acs.IsInPosition(ax));
            // 假設有異常軸
            var errorAxes = axes.Where(ax => ax != Axis.ACSC_NONE && !_acs.IsInPosition(ax)).ToArray();

            // 建立並回報 ACSTaskCommandMessage
            //ReportAcsTaskResult(
            //    sourceModule: "AcsMoveTask",
            //    command: Action,
            //    axesInvolved: axes,
            //    acsService: _acs,
            //    isSuccess: isSuccess,
            //    errorMessage: errorMessage,
            //    isAllAxesInSafePosition: isAllSafe,
            //    errorAxes: errorAxes,
            //    errorDetail: isSuccess ? null : errorMessage
            //);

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
        }

        private async Task MoveAxesAndWaitAsync(bool waitUntilAxisStop, CancellationToken token)
        {
            var (axes, positions) = BuildAxesAndPositions();
            if (axes.Length <= 1) return;

            if (waitUntilAxisStop)
                await WaitUntilAsync(() => axes.Take(axes.Length - 1).All(ax => !_acs.IsMoving(ax)), _moveTimeout, token);

            _acs.MoveAxesToPoint(axes, positions, isRelative: false);

            await _acs.WaitAxesSettledAsync(
                axes,
                totalTimeout: _moveTimeout,
                settleWindow: DefaultSettleWindow,
                settlePoll: DefaultSettlePoll,
                velThreshold: DefaultVelThreshold,
                peThreshold: DefaultPeThreshold,
                token: token
            ).ConfigureAwait(false);
        }

        private async Task MoveSingleAxisAndWaitAsync(Axis axis, double position, bool waitUntilAxisStop, CancellationToken token)
        {
            if (axis == Axis.ACSC_NONE) return;
            var axes = BuildAxesArray(axis);
            if (waitUntilAxisStop)
                await WaitUntilAsync(() => !_acs.IsMoving(axis), _moveTimeout, token);

            _acs.MoveToPoint(axis, position, isRelative: false);

            await _acs.WaitAxesSettledAsync(
                axes,
                totalTimeout: _moveTimeout,
                settleWindow: DefaultSettleWindow,
                settlePoll: DefaultSettlePoll,
                velThreshold: DefaultVelThreshold,
                peThreshold: DefaultPeThreshold,
                token: token
            ).ConfigureAwait(false);
        }

        private async Task SetAxesVelocityAsync(bool waitUntilAxisStop, CancellationToken token)
        {
            var (axes, positions) = BuildAxesAndPositions();
            for (int i = 0; i < axes.Length - 1; i++) // 最後一個是 ACSC_NONE
            {
                var ax = axes[i];
                var vel = positions[i];
                if (vel > 0)
                {
                    var axisVel = _acs.ActualVelocity(ax);
                    if (axisVel != vel)
                    {
                        if (waitUntilAxisStop)
                            await WaitUntilAsync(() => !_acs.IsMoving(ax), _moveTimeout, token);
                        Debug.WriteLine($"Change {ax} Velocity {axisVel} => {vel}");
                        await _acs.SetAxisVelocityAsync(ax, vel);
                        if (waitUntilAxisStop)
                            await WaitUntilAsync(() => !_acs.IsMoving(ax), _moveTimeout, token);
                    }
                }
            }
        }
    }

    public class AcsMoveTaskTest : AcsMoveTask
    {
        public AcsMoveTaskTest(IAcsControllerService acs, Axis axis, Axis depAxis, MotionTaskCommand action, double pos, double depPos)
            : base(acs, axis, depAxis, action, pos, depPos) { }

        protected override Axis[] BuildAxesArray(params Axis[] axes)
        {
            // 測試時可回傳固定值或記錄參數
            return new[] { Axis.ACSC_AXIS_0, Axis.ACSC_NONE };
        }

        protected override void HaltAllRelatedAxes()
        {
            // 測試時可記錄呼叫次數或驗證 mock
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
                message = ex.ToString();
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
        public ACSTaskCommandMessage(
            string sourceModule, 
            MotionTaskCommand taskCommand, 
            Dictionary<string, string> parameters = null) 
            : base(sourceModule)
        {
            Instruction = taskCommand;
            if (parameters != null) Parameters = parameters;
        }
        public MotionTaskCommand Instruction { get; }
        public override string CommandType => "ACSTaskCommand";
        public Dictionary<string, string> Parameters { get; set; } = new Dictionary<string, string>();

        // 新增：運動任務專屬結果
        public IReadOnlyList<Axis> AxesInvolved { get; set; }
        public Dictionary<Axis, double> FinalPositions { get; set; }
        public bool IsAllAxesInSafePosition { get; set; }
        public IReadOnlyList<Axis> ErrorAxes { get; set; }
        public string ErrorDetail { get; set; }
    }
}
