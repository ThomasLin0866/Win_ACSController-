using ACS.SPiiPlusNET;
using System;
using Win_ACSController_472.Adapt;
using Win_ACSController_472.Interface;

namespace Win_ACSController_472.Service
{
    /// <summary>
    /// 專責 Buffer/程式區塊 控制（編譯、執行、停止、清除、附加、狀態查詢等）
    /// </summary>
    public class BufferControlService : IBufferControlService
    {
        private readonly IAcsApiAdapt _acs;

        public BufferControlService(IAcsApiAdapt acsApiAdapt)
        {
            _acs = acsApiAdapt ?? throw new ArgumentNullException(nameof(acsApiAdapt));
        }

        public ProgramStates GetBufferProgramState(ProgramBuffer buffer)
        {
            return _acs.GetProgramState(buffer);
        }

        public void RunBufferProgram(ProgramBuffer buffer, string label = null)
        {
            _acs.RunBuffer(buffer, label);
        }

        public void StopBufferProgram(ProgramBuffer buffer)
        {
            _acs.StopBuffer(buffer);
        }

        public void ClearBuffer(ProgramBuffer buffer, int start = 0, int end = 200)
        {
            _acs.ClearBuffer(buffer, start, end);
        }

        public void AppendBuffer(ProgramBuffer buffer, string text)
        {
            _acs.AppendBuffer(buffer, text);
        }

        public void CompileBuffer(ProgramBuffer buffer)
        {
            _acs.CompileBuffer(buffer);
        }

        public void WriteRunBuffer(string bufferText, int nBuf)
        {
            var buffer = (ProgramBuffer)nBuf;
            ClearBuffer(buffer, 0, 200);
            AppendBuffer(buffer, bufferText);
            CompileBuffer(buffer);
            RunBufferProgram(buffer, null);
        }

        public double GetDBufferIndex()
        {
            return _acs.GetDBufferIndex();
        }
    }
}