using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Win_ACSController_472.Interface;
using Win_SuperBBase_DLL.DeviceTask;
using Win_SuperBBase_DLL.Model;

namespace Win_ACSController_472.Model
{
    public class AcsMoveTask : IDeviceTask
    {
        public MotionTaskCommand Action { get; }
        private readonly IAcsControllerService _acs;
        private readonly Axis _axis;
        private readonly Axis _dependencyAxis;
        private readonly double _position;
        private readonly double _dependencyPosition;
        public DeviceTaskType TaskType => DeviceTaskType.Motion;
        public string Description { get; private set; }
        private readonly bool _waitUntilAxisStop;
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;
        public double Position { get; private set; }
        public Axis Axis { get; private set; }
        public Axis DependencyAxis { get; private set; }
        public double DependencyPosition { get; private set; }
        private readonly TimeSpan _pollTimeout = TimeSpan.FromMilliseconds(10);
        private readonly TimeSpan _preTimeout = TimeSpan.FromMilliseconds(10);
        private readonly TimeSpan _moveTimeout = TimeSpan.FromMilliseconds(10);
        private readonly TimeSpan _extraTimeout = TimeSpan.FromMilliseconds(0);
        private bool isExtraTimeout = false;
        public TimeSpan TakeTime = TimeSpan.FromMilliseconds(0);
        private readonly TimeSpan _waitMovingTimeout = TimeSpan.FromMilliseconds(10);

        public AcsMoveTask(IAcsControllerService acs, Axis axis, Axis dependencyAxis, MotionTaskCommand acsTaskAction, double position, bool waitUntilAxisStop = false, string description = "", TimeSpan defaultTimeout = default)
        {
            _acs = acs;
            _axis = axis;
            Axis = axis;
            _dependencyAxis = dependencyAxis;
            DependencyAxis = dependencyAxis;
            Action = acsTaskAction;
            _position = position;
            switch (acsTaskAction)
            {
                case MotionTaskCommand.MoveTo_Position:
                case MotionTaskCommand.MoveTo_Position_Axes:
                case MotionTaskCommand.Relative_Move:
                    Description = $"{acsTaskAction.ToString()} {_axis} To {_position}";
                    break;
                case MotionTaskCommand.Set_Velocity:
                    Description = $"{acsTaskAction.ToString()} {_axis} Velocity {_position}";
                    break;
                case MotionTaskCommand.Wait_Until_Stop:
                    defaultTimeout = TimeSpan.FromMilliseconds(position);
                    Description = $"{acsTaskAction.ToString()} {_axis} Until Stop";
                    break;
                default:
                    {
                        Description = $"{acsTaskAction.ToString()} {_axis} {_position} {waitUntilAxisStop}";
                        break;
                    }
            }
            ;
            Position = position;
            _waitUntilAxisStop = waitUntilAxisStop;
            _moveTimeout = defaultTimeout;
        }

        public AcsMoveTask(IAcsControllerService acs, Axis axis, Axis dependencyAxis, MotionTaskCommand acsTaskAction, double position, double dependencyPosition, bool waitUntilAxisStop = false, string description = "", TimeSpan preTimeout = default, TimeSpan defaultTimeout = default, TimeSpan extraTimeout = default, TimeSpan waitMovingTimeout = default)
        {
            _acs = acs;
            _axis = axis;
            Axis = axis;
            _dependencyAxis = dependencyAxis;
            DependencyAxis = dependencyAxis;
            Action = acsTaskAction;
            _position = position;
            _dependencyPosition = dependencyPosition;
            _waitMovingTimeout = waitMovingTimeout;
            switch (acsTaskAction)
            {
                case MotionTaskCommand.MoveTo_Position:
                case MotionTaskCommand.Relative_Move:
                    Description = $"{acsTaskAction.ToString()} {_axis} To {_position}";
                    break;
                case MotionTaskCommand.MoveTo_Position_Axes:
                    Description = $"{acsTaskAction.ToString()} {_axis}, {dependencyAxis} To ({_position}, {dependencyPosition})";
                    break;
                case MotionTaskCommand.Set_Velocity:
                    Description = $"{acsTaskAction.ToString()} {_axis}, {dependencyAxis} Velocity {_position}, {dependencyPosition}";
                    break;
                default:
                    {
                        Description = $"{acsTaskAction.ToString()} {_axis} {_position} {dependencyAxis} {dependencyPosition} {waitUntilAxisStop}";
                        break;
                    }
            };
            Position = position;
            DependencyPosition = dependencyPosition;
            _waitUntilAxisStop = waitUntilAxisStop;
            _preTimeout = preTimeout;
            _moveTimeout = defaultTimeout;
            _extraTimeout = extraTimeout;
            isExtraTimeout = extraTimeout > TimeSpan.Zero;
        }

        public async Task ExecuteAsync(CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            switch (Action)
            {
                case MotionTaskCommand.MoveTo_Position:
                    {
                        if (_axis != Axis.ACSC_NONE)
                        {
                            if (_waitUntilAxisStop)
                            {
                                await WaitUntilStoppedAsync(_axis, _dependencyAxis, _preTimeout, _pollTimeout, token).ConfigureAwait(false);
                            }
                            _acs.MoveToPoint(_axis, _position, false);
                            if (_waitUntilAxisStop)
                            {
                                await WaitUntilStoppedAsync(_axis, _dependencyAxis, _moveTimeout, _pollTimeout, token).ConfigureAwait(false);
                            }
                        }
                        OnTaskCompleted(true, "Done");
                        break;
                    }
                case MotionTaskCommand.MoveTo_Position_Axes:
                    {
                        if (_axis != Axis.ACSC_NONE && _dependencyAxis != Axis.ACSC_NONE)
                        {
                            if (_waitUntilAxisStop)
                            {
                                //await WaitUntilStoppedAsync(_axis, _dependencyAxis, _preTimeout, _pollTimeout, token).ConfigureAwait(false);
                            }
                            _acs.MoveAxesToPoint(new Axis[] { _axis, _dependencyAxis, Axis.ACSC_NONE }, new double[] { _position, _dependencyPosition, 0 });
                            if (_waitMovingTimeout.TotalMilliseconds > 0)
                            {
                                await WaitUntilMovingOrTimeoutAsync(_axis, _dependencyAxis, _waitMovingTimeout, _pollTimeout, token).ConfigureAwait(false);
                            }
                            if (_waitUntilAxisStop)
                            {
                                //var swMoveWait = Stopwatch.StartNew();
                                //await WaitUntilStoppedAsync(_axis, _dependencyAxis, _moveTimeout, _pollTimeout, token).ConfigureAwait(false);
                                //Debug.WriteLine($"[MoveWait] {_axis}, {_dependencyAxis} : {swMoveWait.Elapsed.TotalMilliseconds}");

                                await _acs.WaitAxesSettledAsync(
                                        new[] { _axis, _dependencyAxis, Axis.ACSC_NONE },
                                        totalTimeout: _moveTimeout,   // 小於你上一段 wait 的餘裕
                                        settleWindow: TimeSpan.FromMilliseconds(15),
                                        settlePoll: TimeSpan.FromMilliseconds(5),
                                        velThreshold: 0.01,
                                        peThreshold: 0.5,
                                        token: token
                                    ).ConfigureAwait(false);

                                //Debug.WriteLine($"[MoveWait] {_axis}, {_dependencyAxis} : {swMoveWait.Elapsed.TotalMilliseconds}");
                            }
                        }
                        OnTaskCompleted(true, "Done");
                        break;
                    }
                case MotionTaskCommand.Set_Velocity:
                    {
                        if (_axis != Axis.ACSC_NONE && _position > 0)
                        {
                            var axisVel = _acs.GetAxisVelocity(_axis);
                            if (axisVel != _position)
                            {
                                if (_waitUntilAxisStop)
                                {
                                    await WaitUntilStoppedAsync(_axis, Axis.ACSC_NONE, _preTimeout, _pollTimeout, token).ConfigureAwait(false);
                                }
                                Debug.WriteLine($"Change {_axis.ToString()} Velocity {axisVel} => {_position}");
                                await _acs.SetAxisVelocityAsync(_axis, _position);
                                if (_waitUntilAxisStop)
                                {
                                    await WaitUntilStoppedAsync(_axis, Axis.ACSC_NONE, _moveTimeout, _pollTimeout, token).ConfigureAwait(false);
                                }
                            }
                        }
                        if (_dependencyAxis != Axis.ACSC_NONE && _dependencyPosition > 0)
                        {
                            var dependencyAxisVel = _acs.GetAxisVelocity(_dependencyAxis);
                            if (dependencyAxisVel != _dependencyPosition)
                            {
                                if (_waitUntilAxisStop)
                                {
                                    await WaitUntilStoppedAsync(_dependencyAxis, Axis.ACSC_NONE, _preTimeout, _pollTimeout, token).ConfigureAwait(false);
                                }
                                Debug.WriteLine($"Change {_dependencyAxis.ToString()} Velocity {dependencyAxisVel} => {_dependencyPosition}");
                                await _acs.SetAxisVelocityAsync(_dependencyAxis, _dependencyPosition);
                                if (_waitUntilAxisStop)
                                {
                                    await WaitUntilStoppedAsync(_dependencyAxis, Axis.ACSC_NONE, _moveTimeout, _pollTimeout, token).ConfigureAwait(false);
                                }
                            }
                        }
                        OnTaskCompleted(true, "Done");
                        break;
                    }
                case MotionTaskCommand.Halt:
                    {
                        _acs.HaltAxis(_axis);
                        break;
                    }
                case MotionTaskCommand.Wait_Until_Stop:
                    {
                        await WaitUntilStoppedAsync(_axis, _dependencyAxis, _moveTimeout, _pollTimeout, token).ConfigureAwait(false);
                        break;
                    }
            }

            if (isExtraTimeout && (_extraTimeout - sw.Elapsed).TotalMilliseconds > 0)
            {
                //var remaining = _extraTimeout - sw.Elapsed;
                //Debug.WriteLine($"[ExtraWait] {_axis}, {_dependencyAxis} : {remaining.TotalMilliseconds}");
                await Task.Delay(_extraTimeout - sw.Elapsed, token);
            }
            TakeTime = sw.Elapsed;
            //var remaining = _moveTimeout - sw.Elapsed;
            //if (false && (_moveTimeout - sw.Elapsed) > TimeSpan.Zero)
            //{
            //    Debug.WriteLine($"[ExtraWait] {_axis}, {_dependencyAxis} : {(_moveTimeout - sw.Elapsed).TotalMilliseconds}");
            //    await Task.Delay(_moveTimeout - sw.Elapsed, token);
            //}
            Debug.WriteLine($"[ExecuteAsync] {_axis}, {_dependencyAxis} : {TakeTime.TotalMilliseconds}");
        }

        protected virtual void OnTaskCompleted(bool isSuccess, string errorMessage)
        {
            TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(isSuccess, errorMessage));
        }

        private async Task WaitUntilStoppedAsync(Axis axis, Axis dependencyAxis, TimeSpan timeout, TimeSpan poll, CancellationToken token)
        {
            var sw = Stopwatch.StartNew();

            DateTime waitGetAllAxisStatusStart = DateTime.Now;
            // 如果沒有依賴軸，簡化條件
            bool hasDep = dependencyAxis != Axis.ACSC_NONE;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                bool moving = _acs.IsMoving(axis);
                bool depMoving = hasDep ? _acs.IsMoving(dependencyAxis) : false;

                if (!moving && !depMoving)
                {
                    break;
                }

                // 超時判斷
                if (sw.Elapsed > timeout)
                {
                    //var waitStopTakeTime = DateTime.Now - waitGetAllAxisStatusStart;
                    //Debug.WriteLine($"[WaitUntilStoppedAsync] Timeout reached for {axis.ToString()}, {dependencyAxis.ToString()} task {waitStopTakeTime.TotalMilliseconds}");
                    Debug.WriteLine($"[WaitUntilStoppedAsync] Timeout reached for {axis.ToString()}, {dependencyAxis.ToString()} task {sw.Elapsed.TotalMilliseconds}");
                    break;
                }

                await Task.Delay(poll, token).ConfigureAwait(false);
            }
            //var waitStopTakeTime = DateTime.Now - waitGetAllAxisStatusStart;
            //if (waitStopTakeTime.TotalMilliseconds > 100)
            //    Debug.WriteLine($"WaitUntilStoppedAsync:{axis.ToString()}, {dependencyAxis.ToString()} To ({_position}, {_dependencyPosition}) Take : {waitStopTakeTime.TotalMilliseconds}");
        }

        private async Task WaitUntilMovingOrTimeoutAsync(Axis axis, Axis dependencyAxis, TimeSpan timeout, TimeSpan poll, CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            bool hasDep = dependencyAxis != Axis.ACSC_NONE;
            while (sw.Elapsed < timeout)
            {
                token.ThrowIfCancellationRequested();
                bool moving = _acs.IsMoving(axis);
                bool depMoving = hasDep ? _acs.IsMoving(dependencyAxis) : false;
                if (moving || depMoving)
                    return;
                await Task.Delay(poll, token).ConfigureAwait(false);
            }
        }
    }

    public class AcsMultiAxisMoveTask : DeviceTask
    {
        private readonly IAcsControllerService _acs;
        private readonly Axis[] _axes;
        private readonly double[] _positions;

        public AcsMultiAxisMoveTask(IAcsControllerService acs, Axis[] axes, double[] positions)
        {
            _acs = acs;
            _axes = axes;
            _positions = positions;
            Description = $"Move axes [{string.Join(",", _axes)}] to [{string.Join(",", _positions)}]";
        }

        public override async Task ExecuteAsync(CancellationToken token)
        {
            _acs.MoveAxesToPoint(_axes, _positions);
            int waitCount = 0;
            while ((_acs.GetAxisMotorState(_axes[0]) != MotorStates.ACSC_MST_MOVE || _acs.GetAxisMotorState(_axes[1]) != MotorStates.ACSC_MST_MOVE) && waitCount < 100)
            {
                await Task.Delay(10, token);
                waitCount++;
            }
            // 等待所有軸都停止
            bool anyMoving;
            do
            {
                anyMoving = false;
                foreach (var axis in _axes)
                {
                    if (_acs.GetAxisMotorState(axis) == MotorStates.ACSC_MST_MOVE)
                    {
                        anyMoving = true;
                        break;
                    }
                }
                if (anyMoving)
                {
                    if (token.IsCancellationRequested)
                    {
                        foreach (var axis in _axes)
                        {
                            _acs.HaltAxis(axis);
                        }
                        return;
                    }
                    await Task.Delay(10, token);
                }
            } while (anyMoving);
        }
    }

    public class AcsRunBufferTask : IDeviceTask
    {
        private readonly IAcsControllerService _acs;
        private readonly Axis _axis;
        private readonly ProgramBuffer programBuffer;
        public DeviceTaskType TaskType => DeviceTaskType.Motion;
        public string Description { get; private set; }
        public AcsRunBufferTask(IAcsControllerService acs, Axis axis, int bufferIndex)
        {
            _acs = acs;
            _axis = axis;
            programBuffer = (ProgramBuffer)bufferIndex;
            Description = $"Run Buffer on {_axis}";
        }
        public AcsRunBufferTask(IAcsControllerService acs, Axis axis, ProgramBuffer bufferIndex)
        {
            _acs = acs;
            _axis = axis;
            programBuffer = bufferIndex;
            Description = $"Run Buffer on {_axis}";
        }
        public async Task ExecuteAsync(CancellationToken token)
        {
            //_acs.EnableAxis(_axis);
            _acs.RunBufferProgram(programBuffer);
            while (true)
            {
                var axisData = _acs.GetAllAxisStatus(_axis);
                if (null != axisData && !axisData.IsMoving)
                    break;
                if (token.IsCancellationRequested)
                {
                    _acs.HaltAxis(_axis);
                    return;
                }
                await Task.Delay(10, token);
            }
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
