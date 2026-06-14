using ACS.SPiiPlusNET;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Win_ACSController_472.Interface
{
    /// <summary>
    /// 專責運動控制的服務介面。
    /// </summary>
    public interface IMotionControlService
    {
        void EnableAxis(Axis axis);
        void EnableAxes(Axis[] axes);
        void DisableAxis(Axis axis);
        void DisableAxes(Axis[] axes);
        void DisableAllAxes();

        void SetAxisVelocity(Axis axis, double velocity, bool immediate = true);
        void SetAxisAcceleration(Axis axis, double acceleration, bool immediate = true);
        void SetAxisDeceleration(Axis axis, double deceleration, bool immediate = true);
        void SetAxisKillDeceleration(Axis axis, double killDeceleration, bool immediate = true);
        void SetAxisJerk(Axis axis, double jerk, bool immediate = true);
        void SetAxisFeedbackPosition(Axis axis, double position);

        void MoveToPoint(Axis axis, double targetPosition, bool isRelative = false);
        Task MoveToPointAndWaitAsync(Axis axis, double targetPosition, bool isRelative, TimeSpan timeoutMs, CancellationToken token, bool logical = false);

        void MoveAxesToPoint(Axis[] axes, double[] targetPositions, bool isRelative = false);
        Task MoveAxesToPointAndWaitAsync(Axis[] axes, double[] targetPositions, bool isRelative, TimeSpan timeoutMs, CancellationToken token, bool logical = false);
        Task WaitAxesStopAsync(Axis[] axes, int timeoutMs, CancellationToken token, bool logical = false);

        void HaltAxis(Axis axis);
        void HaltAxes(Axis[] axes);

        void JogAxis(Axis axis, double velocityOrDirection, bool useVelocityFlag = false);
        void JogAxes(Axis[] axes, GlobalDirection[] globalDirections, double velocity, bool useVelocityFlag = false);

        int GetMotorStateSafe(Axis axis);
    }
}