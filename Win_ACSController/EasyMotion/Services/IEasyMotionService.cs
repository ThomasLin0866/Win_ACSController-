using ACS.SPiiPlusNET;
using EasyMotion.Models;
using System;
using System.Collections.Generic;

namespace EasyMotion.Services
{
    public interface IEasyMotionService : IDisposable
    {
        bool IsConnected { get; }

        bool Connect(string ip, int port);
        void Disconnect();

        void StartMonitoring();
        void StopMonitoring();
        string GetLastError();

        event Action<IReadOnlyList<EasyAxisState>> AxisStatesUpdated;
        event Action<string> ErrorOccurred;
        event Action<bool> ConnectionStateChanged;
        event Action<Dictionary<int, ProgramStates>> BufferStatesUpdated;
        event Action<string> ProgramErrorUpdated;

        void EnableAxis(Axis axis);
        void DisableAxis(Axis axis);

        void MoveRelative(Axis axis, double distance);
        void MoveAbsolute(Axis axis, double position);

        void JogPositive(Axis axis, double velocity);
        void JogNegative(Axis axis, double velocity);
        void HaltAxis(Axis axis);
        void HaltAll();

        ProgramStates GetProgramState(ProgramBuffer buffer);
        string GetProgramError(ProgramBuffer buffer);
        void RunBufferProgram(ProgramBuffer buffer, string label = null);
        void RunBufferProgram(int buffer, string label = null);
        void StopBufferProgram(ProgramBuffer buffer);
        void CompileBuffer(ProgramBuffer buffer);
        void CompileBuffer(int buffer);

        IReadOnlyList<EasyAxisState> GetAxisStates();
    }
}