using ACS.SPiiPlusNET;
using System;
using Win_ACSController_472.Adapt;
using Win_ACSController_472.Interface;

namespace Win_ACSController_472.Service
{
    /// <summary>
    /// 專責 IO 控制（DI/DO 埠讀寫、狀態查詢、DI Snap 事件註冊等）
    /// </summary>
    public class IOControlService : IIOControlService
    {
        private const ulong DefaultInputEventMask = 0xFFFFFFFFUL;
        private readonly IAcsApiAdapt _acs;

        public IOControlService(IAcsApiAdapt acsApiAdapt)
        {
            _acs = acsApiAdapt ?? throw new ArgumentNullException(nameof(acsApiAdapt));
        }

        public int GetInputPort(int portNumber)
        {
            ValidatePortNumber(portNumber);
            ThrowIfNotConnected();
            return _acs.GetInputPort(portNumber);
        }

        public int GetInput(int portNumber, int bitNumber)
        {
            ValidatePortNumber(portNumber);
            ValidateBitNumber(bitNumber);
            ThrowIfNotConnected();
            return _acs.GetInput(portNumber, bitNumber);
        }

        public int GetOutputPort(int portNumber)
        {
            ValidatePortNumber(portNumber);
            ThrowIfNotConnected();
            return _acs.GetOutputPort(portNumber);
        }

        public int GetOutput(int portNumber, int bitNumber)
        {
            ValidatePortNumber(portNumber);
            ValidateBitNumber(bitNumber);
            ThrowIfNotConnected();
            return _acs.GetOutput(portNumber, bitNumber);
        }

        public byte[] ReadDigitalInputPortRange(int startPort, int portCount)
        {
            ValidatePortRange(startPort, portCount);

            var data = new byte[portCount];
            ReadDigitalInputPortRange(startPort, portCount, data, 0);
            return data;
        }

        public void ReadDigitalInputPortRange(int startPort, int portCount, byte[] destination, int destinationIndex = 0)
        {
            ValidatePortRange(startPort, portCount);
            ValidateDestinationBuffer(destination, destinationIndex, portCount);
            ThrowIfNotConnected();

            for (int i = 0; i < portCount; i++)
            {
                destination[destinationIndex + i] = Convert.ToByte(_acs.GetInputPort(startPort + i));
            }
        }

        public void SetOutputPort(int portNumber, byte data)
        {
            ValidatePortNumber(portNumber);
            ThrowIfNotConnected();
            _acs.SetOutputPort(portNumber, data);
        }

        public void WriteDigitalOutputPortRange(int startPort, int portCount, byte[] data)
        {
            ValidatePortRange(startPort, portCount);

            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (data.Length < portCount)
                throw new ArgumentException("data 長度不可小於 portCount。", nameof(data));

            ThrowIfNotConnected();

            for (int i = 0; i < portCount; i++)
            {
                _acs.SetOutputPort(startPort + i, data[i]);
            }
        }

        public void SetOutput(int portNumber, int bitNumber, bool bitState)
        {
            ValidatePortNumber(portNumber);
            ValidateBitNumber(bitNumber);
            ThrowIfNotConnected();

            _acs.SetOutput(portNumber, bitNumber, bitState ? 1 : 0);
        }

        public void StartDigitalInputSnap(ulong inputMask = DefaultInputEventMask)
        {
            ThrowIfNotConnected();

            _acs.SetCallbackMask(Interrupts.ACSC_INTR_INPUT, inputMask);
            _acs.EnableEvent(Interrupts.ACSC_INTR_INPUT);
        }

        public void StopDigitalInputSnap()
        {
            ThrowIfNotConnected();
            _acs.DisableEvent(Interrupts.ACSC_INTR_INPUT);
        }

        private void ThrowIfNotConnected()
        {
            if (!_acs.IsConnected)
                throw new InvalidOperationException("ACS 尚未連線。");
        }

        private static void ValidatePortNumber(int portNumber)
        {
            if (portNumber < 0)
                throw new ArgumentOutOfRangeException(nameof(portNumber), "portNumber 不可小於 0。");
        }

        private static void ValidateBitNumber(int bitNumber)
        {
            if (bitNumber < 0)
                throw new ArgumentOutOfRangeException(nameof(bitNumber), "bitNumber 不可小於 0。");
        }

        private static void ValidatePortRange(int startPort, int portCount)
        {
            if (startPort < 0)
                throw new ArgumentOutOfRangeException(nameof(startPort), "startPort 不可小於 0。");

            if (portCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(portCount), "portCount 必須大於 0。");
        }

        private static void ValidateDestinationBuffer(byte[] destination, int destinationIndex, int requiredLength)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));

            if (destinationIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(destinationIndex), "destinationIndex 不可小於 0。");

            if (destination.Length - destinationIndex < requiredLength)
                throw new ArgumentException("destination 空間不足。", nameof(destination));
        }
    }
}