using ACS.SPiiPlusNET;

namespace EasyMotion.Models
{
    public class EasyAxisState
    {
        public Axis AxisNo { get; set; } = Axis.ACSC_NONE;
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; }
        public bool IsReverse { get; set; }

        public double FeedbackPosition { get; set; }
        public bool IsMoving { get; set; }
        public bool IsInPosition { get; set; }
        public int FaultStatus { get; set; }
    }
}