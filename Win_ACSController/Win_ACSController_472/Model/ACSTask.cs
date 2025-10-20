using System;
using System.Threading;
using System.Threading.Tasks;
using ACS.SPiiPlusNET;
using Win_ACSController_472.Interface;
using Win_SuperBBase_DLL.DeviceTask;

namespace Win_ACSController_472.Model
{
    public enum AcsTaskAction
    {
        Move,
        Halt,
        // 其他動作...
    }

    public class AcsMoveTask : IDeviceTask
    {
        public AcsTaskAction Action { get; }
        private readonly IAcsControllerService _acs;
        private readonly Axis _axis;
        private readonly double _position;
        public DeviceTaskType TaskType => DeviceTaskType.Motion;
        public string Description { get; private set; }

        public AcsMoveTask(IAcsControllerService acs, Axis axis, AcsTaskAction acsTaskAction , double position, string description = "")
        {
            _acs = acs;
            _axis = axis;
            Action = acsTaskAction;
            _position = position;
            Description = $"Move {_axis} to {_position}";
        }

        public async Task ExecuteAsync(CancellationToken token)
        {
            switch (Action)
            {
                case AcsTaskAction.Move:
                    {
                        _acs.MoveToPoint(_axis, _position);
                        while (_acs.GetAxisMotorState(_axis) == MotorStates.ACSC_MST_MOVE)
                        {
                            if (token.IsCancellationRequested)
                            {
                                _acs.HaltAxis(_axis); // 立即停止馬達
                                return;
                            }
                            await Task.Delay(20);
                        }
                        break;
                    }
                case AcsTaskAction.Halt:
                    {
                        _acs.HaltAxis(_axis);
                        break;
                    }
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
                    await Task.Delay(20);
                }
            } while (anyMoving);
        }
    }

}
