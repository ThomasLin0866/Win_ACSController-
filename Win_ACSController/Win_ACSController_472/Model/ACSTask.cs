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
        private readonly Axis _depedencyAxis;
        private readonly double _position;
        public DeviceTaskType TaskType => DeviceTaskType.Motion;
        public string Description { get; private set; }
        private readonly bool _waitUntilAxisStop;
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;
        public double Position { get; private set; }
        public Axis Axis { get; private set; }
        public Axis DepedencyAxis { get; private set; }

        public AcsMoveTask(IAcsControllerService acs, Axis axis, Axis depecencyAxis, MotionTaskCommand acsTaskAction, double position, bool waitUntilAxisStop = false, string description = "")
        {
            _acs = acs;
            _axis = axis;
            Axis = axis;
            _depedencyAxis = depecencyAxis;
            DepedencyAxis = depecencyAxis;
            Action = acsTaskAction;
            _position = position;
            switch (acsTaskAction)
            {
                case MotionTaskCommand.MoveTo_Position:
                case MotionTaskCommand.MoveTo_Position_Axes:
                case MotionTaskCommand.Relative_Move:
                    Description = $"{acsTaskAction.ToString()} {_axis} To {_position}";
                    break;
                default:
                    {
                        Description = $"{acsTaskAction.ToString()} {_axis} {_position} {waitUntilAxisStop}";
                        break;
                    }
            };
            Position = position;
            _waitUntilAxisStop = waitUntilAxisStop;
        }

        public async Task ExecuteAsync(CancellationToken token)
        {
            var poll = TimeSpan.FromMilliseconds(10);
            var preTimeout = TimeSpan.FromSeconds(60);
            var movTimeout = TimeSpan.FromSeconds(10);

            switch (Action)
            {
                case MotionTaskCommand.MoveTo_Position:
                    {
                        //DateTime waitMoveStart = DateTime.Now;
                        if (_waitUntilAxisStop)
                        {
                            await WaitUntilStoppedAsync(_axis, _depedencyAxis, movTimeout, poll, token).ConfigureAwait(false);
                        }
                        //await WaitUntilStoppedAsync(_axis, _depedencyAxis, preTimeout, poll, token).ConfigureAwait(false);
                        //var waitStopTakeTime = DateTime.Now - waitMoveStart;
                        //Console.WriteLine($"WaitUntilStoppedAsync:{waitStopTakeTime.TotalMilliseconds}");

                        // 執行移動
                        _acs.MoveToPoint(_axis, _position, false);
                        //await _acs.MoveToPointAndWaitAsync(_axis, _position, false, preTimeout, token).ConfigureAwait(false);

                        // 等待目標軸移動完成
                        if (_waitUntilAxisStop)
                        {
                            await WaitUntilStoppedAsync(_axis, _depedencyAxis, movTimeout, poll, token).ConfigureAwait(false);
                        }

                        switch (Action)
                        {
                            case MotionTaskCommand.MoveTo_Position:
                                OnTaskCompleted(true, "Done");
                                break;
                        }
                        break;
                    }
                case MotionTaskCommand.Halt:
                    {
                        _acs.HaltAxis(_axis);
                        break;
                    }
                case MotionTaskCommand.Wait_Until_Stop:
                    {
                        await WaitUntilStoppedAsync(_axis, _depedencyAxis, movTimeout, poll, token).ConfigureAwait(false);
                        break;
                    }
            }
        }

        protected virtual void OnTaskCompleted(bool isSuccess, string errorMessage)
        {
            TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(isSuccess, errorMessage));
        }

        private async Task WaitUntilStoppedAsync(
            Axis axis,
            Axis dependencyAxis,
            TimeSpan timeout,
            TimeSpan poll,
            CancellationToken token
        )
        {
            var sw = Stopwatch.StartNew();

            //DateTime waitGetAllAxisStatusStart = DateTime.Now;
            // 如果沒有依賴軸，簡化條件
            bool hasDep = dependencyAxis != Axis.ACSC_NONE;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                bool moving = _acs.IsMoving(axis);

                if (hasDep)
                {
                    var depMoving = _acs.IsMoving(dependencyAxis);
                    if (!moving && !depMoving)
                        break;
                }
                else
                {
                    if (!moving)
                        break;
                }

                if (sw.Elapsed > timeout)
                    break;

                await Task.Delay(poll, token).ConfigureAwait(false);
            }
            //var waitStopTakeTime = DateTime.Now - waitGetAllAxisStatusStart;
            //Console.WriteLine($"WaitUntilStoppedAsync:{waitStopTakeTime.TotalMilliseconds}");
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
