using System.Threading.Tasks;
using ACS.SPiiPlusNET;
using Win_ACSController_472.Interface;
using Win_SuperBBase_DLL.DeviceTask;

namespace Win_ACSController_472.Model
{
    public class AcsMoveTask : DeviceTask
    {
        private readonly IAcsControllerService _acs;
        private readonly Axis _axis;
        private readonly double _position;

        public AcsMoveTask(IAcsControllerService acs, Axis axis, double position)
        {
            _acs = acs;
            _axis = axis;
            _position = position;
            Description = $"Move {_axis} to {_position}";
        }

        public override async Task ExecuteAsync()
        {
            _acs.MoveToPoint(_axis, _position);
            while (_acs.GetAxisMotorState(_axis) == MotorStates.ACSC_MST_MOVE)
                await Task.Delay(20);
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

        public override async Task ExecuteAsync()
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
                    await Task.Delay(20);
            } while (anyMoving);
        }
    }

}
