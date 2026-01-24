using ACS.SPiiPlusNET;
using System.Windows.Media.Media3D;
using Win_SuperBBase_DLL.ViewModel;

/*
 職責： 代表單個運動軸的狀態和參數。
內容：
屬性：AxisNumber, ReferencePosition, FeedbackPosition, PositionError, FeedbackVelocity, CurrentMotorState (可能是包含多個布林旗標的物件或列舉), FaultStatus (包含左右極限狀態)。
屬性：VelocitySetting, AccelerationSetting, DecelerationSetting, KillDecelerationSetting, JerkSetting (用於參數設定)。
可能實現 INotifyPropertyChanged (如果希望在服務層級就有變更通知)。
 */

namespace Win_ACSController_472.Model
{
    public class AxisEventData
    {
        public AxisEventData() { }
        public AxisEventData(Axis axis, string msg) { _Axis = axis; _msg = msg; }
        public AxisEventData(AxisData axisData, string msg) { _AxisData = axisData; _msg = msg; }
        public Axis _Axis { get; set; }
        public string _msg { get; set; }
        public AxisData _AxisData { get; set; }
    }

    public class AxisData : NotifyObjectBase
    {
        public Axis AxisNo { get; set; } = Axis.ACSC_NONE;
        public bool IsMoving { get; set; } = false;
        public bool IsInPosition { get; set; } = false;
        public bool IsAccelerating { get; set; } = false;
        public bool IsEnable { get; set; } = false;
        public bool IsPrePos { get; set; } = false;
        public bool IsInverse { get; set; } = false;

        public bool IsHoming { get; set; } = false;
        public bool IsBrushlessCommutation { get; set; } = false;

        public bool SoftwareRightLimit { get; set; } = false;
        public bool SoftwareLeftLimit { get; set; } = false;
        public bool RightLimit { get; set; } = false;
        public bool LeftLimit { get; set; } = false;

        public int FaultStatus { get; set; } = 0;
        public int MotorStatus { get; set; } = 0;

        public bool IsWriteable {  get; set; } = false;
        public double ReferencePosition { get; set; } = 0.0;
        public double FeedbackPosition { get; set; } = 0.0;
        public double ActualVelocity { get; set; } = 0.0;
        public double PositionError { get; set; } = 0.0;

        public double Velocity { get; set; } = 0.0;
        public double Acceleration { get; set; } = 0.0;
        public double Deceleration { get; set; } = 0.0;
        public double Kill_Deceleration { get; set; } = 0.0;
        public double Jerk { get; set; } = 0.0;
        public double Position_Distance { get; set; } = 0.0;
        public double Step_Distance { get; set; } = 0.0;

        public int GroupNo { get; set; } = -1;

        public MotorStates MotorStates { get; set; } = MotorStates.ACSC_NONE;

        public MotionAxis MotionAxis { get; set; } = MotionAxis.None;

        public MotionForward MotionForward { get; set; } = MotionForward.None;

        public MotionTypeEnum MotionType { get; set; } = MotionTypeEnum.None;

        public MotionFlags MotionFlags { get; set; } = MotionFlags.ACSC_AMF_RELATIVE;

        public GlobalDirection GlobalDirection { get => MotionForward == MotionForward.Negative ? GlobalDirection.ACSC_NEGATIVE_DIRECTION : GlobalDirection.ACSC_POSITIVE_DIRECTION; }

        public double TargetPosition_0 { get; set; } = 0.0;
        public double TargetPosition_1 { get; set; } = 0.0;

        private string _ModelName = "AxisData";
        public override string ModelName
        {
            get => _ModelName;
            set
            {
                _ModelName = value;
                OnPropertyChanged(nameof(ModelName));
            }
        }

        public AxisData()
        {
        }

        public AxisData(Axis axis)
        {
            AxisNo = axis;
            ModelName = AxisNo.ToString();
        }
    }

    public enum MotionAxis
    {
        None = 0,
        X = 1,
        Y = 2,
        Z = 3,
        R = 4,
        T1 = 5,
        T2 = 6,
        Total = 7
    }

    public enum MotionForward
    {
        None = 0,
        Positive = 1,
        Negative = 2,
        Halt = 3,
        Total = 4
    }

    public enum MotionTypeEnum
    {
        None = 0,
        Jog = 1,
        Step = 2,
        Total = 3
    }
}
