using System;

namespace Win_ACSController_472.Model
{
    public class PortStatusData
    {
        public int PortNumber { get; }
        public byte Value { get; } // 8-bit port value
        public DateTime Timestamp { get; }

        public PortStatusData(int portNumber, byte value)
        {
            PortNumber = portNumber;
            Value = value;
            Timestamp = DateTime.Now;
        }

        // Helper to get individual bit state
        public bool GetBitState(int bitNumber)
        {
            if (bitNumber < 0 || bitNumber > 7)
                throw new ArgumentOutOfRangeException(nameof(bitNumber), "Bit number must be between 0 and 7.");
            return (Value & (1 << bitNumber)) != 0;
        }
    }
}
