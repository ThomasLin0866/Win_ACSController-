using ACS.SPiiPlusNET;

namespace Win_ACSController_472.Interface
{
    /// <summary>
    /// 專責 Buffer/程式區塊控制的服務介面。
    /// </summary>
    public interface IBufferControlService
    {
        ProgramStates GetBufferProgramState(ProgramBuffer buffer);
        void RunBufferProgram(ProgramBuffer buffer, string label = null);
        void StopBufferProgram(ProgramBuffer buffer);
        void ClearBuffer(ProgramBuffer buffer, int start = 0, int end = 200);
        void AppendBuffer(ProgramBuffer buffer, string text);
        void CompileBuffer(ProgramBuffer buffer);
        void WriteRunBuffer(string bufferText, int nBuf);
        double GetDBufferIndex();
    }
}