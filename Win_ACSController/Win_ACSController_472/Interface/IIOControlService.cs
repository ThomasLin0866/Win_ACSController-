using System;

namespace Win_ACSController_472.Interface
{
    /// <summary>
    /// 專責 ACS 標準數位 I/O 控制的服務介面。
    /// </summary>
    public interface IIOControlService
    {
        int GetInputPort(int portNumber);
        int GetInput(int portNumber, int bitNumber);

        int GetOutputPort(int portNumber);
        int GetOutput(int portNumber, int bitNumber);

        byte[] ReadDigitalInputPortRange(int startPort, int portCount);
        void ReadDigitalInputPortRange(int startPort, int portCount, byte[] destination, int destinationIndex = 0);

        void SetOutputPort(int portNumber, byte data);
        void WriteDigitalOutputPortRange(int startPort, int portCount, byte[] data);
        void SetOutput(int portNumber, int bitNumber, bool bitState);

        void StartDigitalInputSnap(ulong inputMask = 0xFFFFFFFFUL);
        void StopDigitalInputSnap();
    }
}