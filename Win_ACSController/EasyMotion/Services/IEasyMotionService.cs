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

        event Action<IReadOnlyList<EasyAxisState>> AxisStatesUpdated;
        event Action<string> ErrorOccurred;
        event Action<bool> ConnectionStateChanged;

        void EnableAxis(Axis axis);
        void DisableAxis(Axis axis);

        void MoveRelative(Axis axis, double distance);
        void MoveAbsolute(Axis axis, double position);

        void JogPositive(Axis axis, double velocity);
        void JogNegative(Axis axis, double velocity);
        void HaltAxis(Axis axis);
        void HaltAll();

        void RunBufferProgram(int bufferIndex, string bufferLavel = null);

        IReadOnlyList<EasyAxisState> GetAxisStates();
    }
}