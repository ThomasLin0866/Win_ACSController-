using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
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
            switch (Action)
            {
                case MotionTaskCommand.MoveTo_Position:
                    {
                        // 等待兩軸完全停止
                        DateTime waitStopStart = DateTime.Now;
                        _acs.EnableAxis(_axis);
                        if (_depedencyAxis == Axis.ACSC_NONE)
                        {
                            // 只等待主軸停止
                            while (true)
                            {
                                var axisData = _acs.GetAllAxisStatus(_axis);
                                if (null == axisData || !axisData.IsMoving)
                                    break;

                                if (token.IsCancellationRequested)
                                {
                                    _acs.HaltAxis(_axis);
                                    return;
                                }
                                await Task.Delay(10, token);
                                if ((DateTime.Now - waitStopStart).TotalSeconds > 60)
                                    break;
                            }
                        }
                        else
                        {
                            while (true)
                            {
                                var axisData = _acs.GetAllAxisStatus(_axis);
                                var axisDepedency = _acs.GetAllAxisStatus(_depedencyAxis);
                                if (null == axisData || !axisData.IsMoving && !axisDepedency.IsMoving)
                                    break;

                                if (token.IsCancellationRequested)
                                {
                                    _acs.HaltAxis(_axis);
                                    _acs.HaltAxis(_depedencyAxis);
                                    return;
                                }
                                await Task.Delay(10, token);
                                if ((DateTime.Now - waitStopStart).TotalSeconds > 60)
                                    break;
                            }
                        }
                        var waitStopTakeTime = DateTime.Now - waitStopStart;

                        // 執行移動
                        _acs.EnableAxis(_axis);
                        _acs.MoveToPoint(_axis, _position);

                        // 等待目標軸移動完成
                        DateTime waitMoveStart = DateTime.Now;
                        _acs.EnableAxis(_axis);
                        while (true)
                        {
                            var axisData = _acs.GetAllAxisStatus(_axis);
                            if (null == axisData || !axisData.IsMoving)
                                break;
                            else if (!_waitUntilAxisStop)
                            {
                                break;
                            }

                            if (token.IsCancellationRequested)
                            {
                                _acs.HaltAxis(_axis);
                                _acs.HaltAxis(_depedencyAxis);
                                return;
                            }
                            await Task.Delay(10, token);
                            if ((DateTime.Now - waitMoveStart).TotalSeconds > 10)
                                break;
                        }
                        var waitMoveTakeTime = DateTime.Now - waitMoveStart;

                        if (_waitUntilAxisStop)
                        {
                            // 最後再次確認兩軸都停止
                            DateTime finalWaitStart = DateTime.Now;
                            if (_depedencyAxis == Axis.ACSC_NONE)
                            {
                                while (true)
                                {
                                    var axisData = _acs.GetAllAxisStatus(_axis);
                                    if (null == axisData || !axisData.IsMoving)
                                        break;

                                    if (token.IsCancellationRequested)
                                    {
                                        _acs.HaltAxis(_axis);
                                        return;
                                    }
                                    await Task.Delay(10, token);
                                }
                            }
                            else
                            {
                                while (true)
                                {
                                    var axisData = _acs.GetAllAxisStatus(_axis);
                                    var axisDepedency = _acs.GetAllAxisStatus(_depedencyAxis);
                                    if (null == axisData || !axisData.IsMoving && !axisDepedency.IsMoving)
                                        break;
                                    if (token.IsCancellationRequested)
                                    {
                                        _acs.HaltAxis(_axis);
                                        _acs.HaltAxis(_depedencyAxis);
                                        return;
                                    }
                                    await Task.Delay(10, token);
                                }
                            }
                            var finalWaitTakeTime = DateTime.Now - finalWaitStart;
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
                        if (_depedencyAxis == Axis.ACSC_NONE)
                        {
                            while (true)
                            {
                                var axisData = _acs.GetAllAxisStatus(_axis);
                                if (null == axisData || !axisData.IsMoving)
                                    break;

                                if (token.IsCancellationRequested)
                                {
                                    _acs.HaltAxis(_axis);
                                    return;
                                }
                                await Task.Delay(10, token);
                            }
                        }
                        else
                        {
                            while (true)
                            {
                                var axisData = _acs.GetAllAxisStatus(_axis);
                                var axisDepedency = _acs.GetAllAxisStatus(_depedencyAxis);
                                if (null == axisData || !axisData.IsMoving && !axisDepedency.IsMoving)
                                    break;

                                if (token.IsCancellationRequested)
                                {
                                    _acs.HaltAxis(_axis);
                                    _acs.HaltAxis(_depedencyAxis);
                                    return;
                                }
                                await Task.Delay(10, token);
                            }
                        }
                        break;
                    }
            }
        }

        protected virtual void OnTaskCompleted(bool isSuccess, string errorMessage)
        {
            TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(isSuccess, errorMessage));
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
            _acs.EnableAxis(_axis);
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
