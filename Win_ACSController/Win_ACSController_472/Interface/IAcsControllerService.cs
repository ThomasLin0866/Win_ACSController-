using ACS.SPiiPlusNET;
using System;
using System.Threading;
using System.Threading.Tasks;
using Win_ACSController_472.Model;
using Win_ACSController_472.Service;

namespace Win_ACSController_472.Interface
{
    /// <summary>
    /// 定義與 ACS 運動控制器互動的服務介面。
    /// </summary>
    public interface IAcsControllerService : IDisposable
    {

        #region Connection Management

        /// <summary>
        /// 檢查目前是否已連線到控制器。
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 使用 TCP/IP 方式開啟與控制器的通訊。
        /// </summary>
        /// <param name="ipAddress">IP 位址。</param>
        /// <param name="port">埠號。</param>
        /// <returns>如果連線成功則為 true，否則為 false。</returns>
        bool OpenTcpIpConnection(string ipAddress, int port);

        /// <summary>
        /// 開啟與模擬器的通訊。
        /// </summary>
        /// <returns>如果連線成功則為 true，否則為 false。</returns>
        bool OpenSimulatorConnection();

        /// <summary>
        /// 嘗試重新連線到控制器，使用 TCP/IP 方式。會重複嘗試指定的次數，並在每次嘗試之間等待指定的毫秒數。
        /// </summary>
        /// <param name="ipAddress"></param>
        /// <param name="port"></param>
        /// <param name="maxRetry"></param>
        /// <param name="delayMs"></param>
        /// <returns></returns>
        Task<bool> TryReconnectTcpIpAsync(string ipAddress, int port, int maxRetry, int delayMs);

        /// <summary>
        /// 嘗試重新連線到模擬器。會重複嘗試指定的次數，並在每次嘗試之間等待指定的毫秒數。
        /// </summary>
        /// <param name="maxRetry"></param>
        /// <param name="delayMs"></param>
        /// <returns></returns>
        Task<bool> TryReconnectSimulatorAsync(int maxRetry, int delayMs);

        /// <summary>
        /// 關閉與控制器的通訊。
        /// </summary>
        void CloseConnection();

        /// <summary>
        /// 終止 SPiiPlus UMD (User Mode Driver) 的非本應用程式連線。
        /// </summary>
        void TerminateOtherUmdConnections();

        /// <summary>
        /// 當連線狀態改變時觸發的事件。
        /// </summary>
        event EventHandler<bool> ConnectionStatusChanged;

        /// <summary>
        /// 當位置誤差 (PE) 事件觸發時引發的事件。
        /// </summary>
        event EventHandler<PegEventArgs> PegFired;

        #endregion

        #region Peg Control

        void StartPeg(Axis axis = Axis.ACSC_AXIS_0);
        void StopPeg(Axis axis = Axis.ACSC_AXIS_0);

        /// <summary>
        /// 配置 PEG 以使用 X 軸點位陣列進行觸發。
        /// </summary>
        /// <param name="xAxis"></param>
        /// <param name="xPointArrayVar"></param>
        /// <param name="firstIndex"></param>
        /// <param name="lastIndex"></param>
        /// <param name="pulseWidthMs"></param>
        /// <param name="tbNumber"></param>
        /// <param name="tbPeriodMs"></param>
        /// <param name="randMode"></param>
        void ConfigurePegForXAxisPointArray(Axis xAxis = Axis.ACSC_AXIS_0, string xPointArrayVar = "PEG_ARRAY_X", int firstIndex = 0, int lastIndex = -1, double pulseWidthMs = 0.5, int tbNumber = 0, double tbPeriodMs = 1.0, int randMode = 0);

        void WritePegXPoints(double[] xPoints, string varName = "PEG_ARRAY_X");

        double GetDBufferIndex();
        void WriteVariable(string varName, object varObject, int NBuf);

        #endregion

        #region Controller Information

        /// <summary>
        /// 獲取控制器支援的總軸數。
        /// </summary>
        /// <returns>總軸數；如果未連線或失敗則回傳 -1。</returns>
        /// int GetTotalAxes();

        /// <summary>
        /// 獲取控制器支援的總緩衝區數量。
        /// </summary>
        /// <returns>總緩衝區數量；如果未連線或失敗則回傳 -1。</returns>
        int GetTotalBuffers();

        #endregion

        #region Axis Status and Parameters

        void InitializeAcsController(int minAxisNo, int maxAxisNo);

        /// <summary>
        /// 獲取指定軸的快取狀態。
        /// </summary>
        /// <param name="axis">軸編號。</param>
        /// <returns>指定軸的快取狀態資料。</returns>
        AxisData GetCachedAxisStatus(Axis axis);

        // --- 狀態讀取 ---
        /// <summary>
        /// 獲取指定軸的馬達狀態。
        /// </summary>
        int MotorStatus(Axis axis);

        /// <summary>
        /// 獲取指定軸的參考位置 (RPOS)。
        /// </summary>
        double ReferencePosition(Axis axis);

        /// <summary>
        /// 獲取指定軸的反饋位置 (FPOS)。
        /// </summary>
        double FeedbackPosition(Axis axis);

        /// <summary>
        /// 獲取指定軸的位置誤差 (PE)。
        /// </summary>
        double PositionError(Axis axis);

        /// <summary>
        /// 獲取指定軸的故障狀態 (FAULT)，用於判斷極限觸發等。
        /// </summary>
        /// <remarks>
        /// 回傳的 int 值通常需要進行位元運算以解析具體的故障類型 (如左右極限)。
        /// </remarks>
        int FaultStatus(Axis axis);

        // --- 運動參數讀寫 ---
        double ActualVelocity(Axis axis);
        void SetAxisVelocity(Axis axis, double velocity, bool immediate = true);
        Task SetAxisVelocityAsync(Axis axis, double velocity, bool immediate = true, CancellationToken token = default);

        double Acceleration(Axis axis);
        void SetAxisAcceleration(Axis axis, double acceleration, bool immediate = true);

        double Deceleration(Axis axis);
        void SetAxisDeceleration(Axis axis, double deceleration, bool immediate = true);

        double KillDeceleration(Axis axis);
        void SetAxisKillDeceleration(Axis axis, double killDeceleration, bool immediate = true);

        double Jerk(Axis axis);
        void SetAxisJerk(Axis axis, double jerk, bool immediate = true);

        AxisData GetAxisStatus(Axis axis);
        bool IsInPosition(Axis axis);
        bool IsMoving(Axis axis);
        bool IsAccelerating(Axis axis);
        bool IsEnabled(Axis axis);

        #endregion

        #region Axis Motion Control

        /// <summary>
        /// 啟用指定軸。
        /// </summary>
        void EnableAxis(Axis axis);

        /// <summary>
        /// 啟用多個軸。
        /// </summary>
        /// <param name="axes">要啟用的軸列表，最後一個元素必須是 ACSC_NONE (-1)。</param>
        void EnableAxes(Axis[] axes);

        /// <summary>
        /// 禁用指定軸。
        /// </summary>
        void DisableAxis(Axis axis);

        /// <summary>
        /// 禁用多個軸。
        /// </summary>
        /// <param name="axes">要禁用的軸列表，最後一個元素必須是 ACSC_NONE (-1)。</param>
        void DisableAxes(Axis[] axes);


        /// <summary>
        /// 禁用所有軸。
        /// </summary>
        void DisableAllAxes();

        /// <summary>
        /// 設定指定軸的目前反饋位置為指定值 (例如歸零)。
        /// </summary>
        void SetAxisFeedbackPosition(Axis axis, double position);

        /// <summary>
        /// 使指定軸以 PTP 模式運動到目標位置。
        /// </summary>
        /// <param name="axis">軸編號。</param>
        /// <param name="targetPosition">目標位置。</param>
        /// <param name="isRelative">是否為相對運動。</param>
        void MoveToPoint(Axis axis, double targetPosition, bool isRelative = false);

        /// <summary>
        /// 使指定軸以 PTP 模式運動到目標位置，並等待運動完成或超時。
        /// </summary>
        /// <param name="axis">軸編號。</param>
        /// <param name="targetPosition">目標位置。</param>
        /// <param name="isRelative">是否為相對運動。</param>
        /// <param name="timeoutMs">等待運動完成的超時時間 (毫秒)。</param>
        /// <param name="token">取消權杖。</param>
        /// <returns>一個表示異步操作的任務。</returns>
        Task MoveToPointAndWaitAsync(Axis axis, double targetPosition, bool isRelative, TimeSpan timeoutMs, CancellationToken token, bool logical = false);

        /// <summary>
        /// 使多個軸以 PTP 模式運動。
        /// </summary>
        /// <param name="axes">軸列表，最後一個元素必須是 ACSC_NONE (-1)。</param>
        /// <param name="targetPositions">對應的目標位置陣列。</param>
        /// <param name="isRelative">是否為相對運動。</param>
        void MoveAxesToPoint(Axis[] axes, double[] targetPositions, bool isRelative = false);

        /// <summary>
        /// 使多個軸以 PTP 模式運動，並等待運動完成或超時。
        /// </summary>
        /// <param name="axes"></param>
        /// <param name="targetPositions"></param>
        /// <param name="isRelative"></param>
        /// <param name="timeoutMs"></param>
        /// <param name="token"></param>
        /// <param name="logical"></param>
        /// <returns></returns>
        Task MoveAxesToPointAndWaitAsync(Axis[] axes, double[] targetPositions, bool isRelative, TimeSpan timeoutMs, CancellationToken token, bool logical = false);

        /// <summary>
        /// 等待指定軸群運動穩定。
        /// </summary>
        /// <param name="axes"></param>
        /// <param name="totalTimeout"></param>
        /// <param name="settleWindow"></param>
        /// <param name="settlePoll"></param>
        /// <param name="velThreshold"></param>
        /// <param name="peThreshold"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        Task WaitAxesSettledAsync(Axis[] axes, TimeSpan totalTimeout, TimeSpan settleWindow, TimeSpan settlePoll, double velThreshold, double peThreshold, CancellationToken token);

        /// <summary>
        /// 等待指定軸群停止運動。
        /// </summary>
        /// <param name="axes"></param>
        /// <param name="timeoutMs"></param>
        /// <param name="token"></param>
        /// <param name="logical"></param>
        /// <returns></returns>
        Task WaitAxesStopAsync(Axis[] axes, int timeoutMs, CancellationToken token, bool logical = false);

        /// <summary>
        /// 以指定減速度停止指定軸的運動。
        /// </summary>
        void HaltAxis(Axis axis);

        /// <summary>
        /// 以指定減速度停止多個軸的運動。
        /// </summary>
        /// <param name="axes">要停止的軸列表，最後一個元素必須是 ACSC_NONE (-1)。</param>
        void HaltAxes(Axis[] axes);

        /// <summary>
        /// 以指定減速度停止所有軸的運動。
        /// </summary>
        void HaltAllSystemAxes();

        /// <summary>
        /// 使指定軸以 JOG 模式運動。
        /// </summary>
        /// <param name="axis">軸編號。</param>
        /// <param name="velocity">目標速度 (帶方向)。如果為 GlobalDirection 枚舉，則使用預設速度。</param>
        /// <param name="useVelocityFlag">是否使用明確的速度值 (對應 MotionFlags.ACSC_AMF_VELOCITY)。</param>
        void JogAxis(Axis axis, double velocityOrDirection, bool useVelocityFlag = false);

        /// <summary>
        /// 使多個軸以 JOG 模式運動。
        /// </summary>
        /// <param name="axes">軸列表，最後一個元素必須是 ACSC_NONE (-1)。</param>
        /// <param name="globalDirections">對應的目標方向陣列。如果為 GlobalDirection 枚舉，則使用預設速度。</param>
        /// <param name="velocity">對應的目標速度。如果為 GlobalDirection 枚舉，則使用預設速度。</param>
        /// <param name="useVelocityFlag">是否使用明確的速度值 (對應 MotionFlags.ACSC_AMF_VELOCITY)。</param>
        void JogAxes(Axis[] axes, GlobalDirection[] globalDirections, double velocity, bool useVelocityFlag = false);

        #endregion

        #region Buffer Program Control

        void WriteRunBuffer(string BufferText, int NBuf);

        /// <summary>
        /// 獲取指定緩衝區程式的狀態。
        /// </summary>
        ProgramStates GetBufferProgramState(ProgramBuffer buffer);

        /// <summary>
        /// 執行指定緩衝區的程式。
        /// </summary>
        /// <param name="buffer">緩衝區編號。</param>
        /// <param name="label">可選的起始標籤名稱。</param>
        void RunBufferProgram(ProgramBuffer buffer, string label = null);

        /// <summary>
        /// 停止指定緩衝區程式的執行。
        /// </summary>
        void StopBufferProgram(ProgramBuffer buffer);

        #endregion

        #region Digital I/O Control

        /// <summary>
        /// 讀取指定數位輸入埠的狀態 (整個埠的值)。
        /// </summary>
        /// <param name="portNumber">埠號。</param>
        /// <param name="data">讀取到的埠狀態值。</param>
        /// <returns>操作是否成功。</returns>
        bool ReadDigitalInputPort(int portNumber, out byte data);

        /// <summary>
        /// 讀取指定數位輸入埠的多個連續埠的狀態。
        /// </summary>
        bool ReadDigitalInputPortRange(int startPort, int portCount, byte[] data);


        /// <summary>
        /// 讀取指定數位輸入位元的狀態。
        /// </summary>
        bool ReadDigitalInputBit(int portNumber, int bitNumber, out bool bitState);


        /// <summary>
        /// 寫入指定數位輸出埠的狀態 (整個埠的值)。
        /// </summary>
        bool WriteDigitalOutputPort(int portNumber, byte data);

        /// <summary>
        /// 寫入指定數位輸出埠的多個連續埠的狀態。
        /// </summary>
        bool WriteDigitalOutputPortRange(int startPort, int portCount, byte[] data);

        /// <summary>
        /// 設定指定數位輸出位元的狀態。
        /// </summary>
        bool WriteDigitalOutputBit(int portNumber, int bitNumber, bool bitState);

        /// <summary>
        /// 讀取指定數位輸出埠的目前狀態 (整個埠的值)。
        /// </summary>
        bool ReadDigitalOutputPort(int portNumber, out byte data);

        /// <summary>
        /// 讀取指定數位輸出位元的目前狀態。
        /// </summary>
        bool ReadDigitalOutputBit(int portNumber, int bitNumber, out bool bitState);

        // --- DI Snap (中斷相關) ---
        /// <summary>
        /// 啟動數位輸入快照 (用於中斷)。
        /// </summary>
        bool StartDigitalInputSnap();

        /// <summary>
        /// 停止數位輸入快照。
        /// </summary>
        bool StopDigitalInputSnap();

        #endregion

        #region ACSPL+ Command Transaction

        void Command(string outBuf);
        void CommandAsync(string outBuf);

        /// <summary>
        /// 發送 ACSPL+ 指令到控制器並獲取回應。
        /// </summary>
        /// <param name="command">要發送的指令字串。</param>
        /// <returns>控制器的回應字串。</returns>
        string ExecuteTransaction(string command);

        #endregion

        #region Events (from Controller)

        /// <summary>
        /// 當物理運動結束時觸發。參數為觸發事件的軸的遮罩。
        /// </summary>
        event Action<AxisMasks> PhysicalMotionEnded;

        /// <summary>
        /// 當緩衝區程式結束時觸發。參數為結束的緩衝區的遮罩。
        /// </summary>
        event Action<BufferMasks> BufferProgramEnded;

        /// <summary>
        /// 啟用控制器事件的監聽。
        /// </summary>
        /// <param name="interruptMask">要啟用的中斷遮罩。</param>
        void EnableControllerEvent(Interrupts interruptMask);

        // 可以考慮加入 DI 狀態改變的事件 (如果服務內部有輪詢或使用中斷)
        // event Action<int_port, int_bit, bool_newState> DigitalInputChanged;

        /// <summary>
        /// 當軸狀態改變時觸發。參數為改變的軸及其新狀態資料。
        /// </summary>
        event Action<Axis, AxisData> AxisStatusChanged;

        /// <summary>
        /// 當位置誤差 (PE) 事件觸發時引發的事件。參數為觸發事件的軸及其位置誤差值。
        /// </summary>
        event Action<string> AcsErrorMessageChanged;

        #endregion
    }
}
