using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Win_ACSController_472.Adapt;

namespace Win_ACSController_472.Service
{
    /// <summary>
    /// 專責 IO 控制（DI/DO 埠讀寫、狀態查詢、DI Snap 事件註冊等）
    /// </summary>
    public class IOControlService
    {
        private readonly IAcsApiAdapt _acs;

        public IOControlService(IAcsApiAdapt acsApiAdapt)
        {
            _acs = acsApiAdapt ?? throw new ArgumentNullException(nameof(acsApiAdapt));
        }

        public int GetInputPort(int portNumber) => _acs.GetInputPort(portNumber);

        public byte[] ReadDigitalInputPortRange(int startPort, int portCount)
        {
            byte[] data = new byte[portCount];
            try
            {
                for (int i = 0; i < portCount; i++)
                {
                    data[i] = (byte)_acs.GetInputPort(startPort + i);
                }
            }
            catch (Exception ex) 
            { 
                Debug.WriteLine($"讀取 DI Port Range 失敗: {ex.Message}");
            }
            return data;
        }

        public int GetInput(int portNumber, int bitNumber) => _acs.GetInput(portNumber, bitNumber);

        public void SetOutputPort(int portNumber, byte data) => _acs.SetOutputPort(portNumber, data);

        public void WriteDigitalOutputPortRange(int startPort, int portCount, byte[] data)
        {
            try
            {
                for (int i = 0; i < portCount; i++)
                {
                    _acs.SetOutputPort(startPort + i, data[i]);
                }
            }
            catch (Exception ex) 
            {
                Debug.WriteLine($"寫入 DO Port Range 失敗: {ex.Message}");
            }
        }

        public void SetOutput(int portNumber, int bitNumber, bool bitState) => _acs.SetOutput(portNumber, bitNumber, bitState ? 1 : 0);

        public int GetOutputPort(int portNumber) => _acs.GetOutputPort(portNumber);

        public int GetOutput(int portNumber, int bitNumber) => _acs.GetOutput(portNumber, bitNumber);

        public void StartDigitalInputSnap() => _acs.EnableEvent(Interrupts.ACSC_INTR_INPUT);

        public void StopDigitalInputSnap() => _acs.DisableEvent(Interrupts.ACSC_INTR_INPUT);
    }
}
