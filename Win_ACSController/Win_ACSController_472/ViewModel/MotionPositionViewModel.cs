using Win_SuperBBase_DLL.ViewModel;

namespace Win_ACSController_472.ViewModel
{
    public class MotionPositionViewModel : NotifyObjectBase
    {
        public override string ModelName { get; set; } = "MotionPositionViewModel";

        private double _PositionX = 0;
        private double _PositionY = 0;
        private double _PositionZ = 0;

        public int Index { get; set; }
        public string Content { get; set; }
        public double PositionX
        {
            get { return _PositionX; }
            set
            {
                if (_PositionX != value)
                {
                    _PositionX = value;
                    OnPropertyChanged(nameof(PositionX));
                }
            }
        }
        public double PositionY
        {
            get { return _PositionY; }
            set
            {
                if (_PositionY != value)
                {
                    _PositionY = value;
                    OnPropertyChanged(nameof(PositionY));
                }
            }
        }
        public double PositionZ
        {
            get { return _PositionZ; }
            set
            {
                if (_PositionZ != value)
                {
                    _PositionZ = value;
                    OnPropertyChanged(nameof(PositionZ));
                }
            }
        }

        public MotionPositionViewModel() { }
        public MotionPositionViewModel(int index, string content, double posX, double posY, double posZ = 0)
        {
            Index = index;
            Content = content;
            PositionX = posX;
            PositionY = posY;
            PositionZ = posZ;
        }
    }
}
