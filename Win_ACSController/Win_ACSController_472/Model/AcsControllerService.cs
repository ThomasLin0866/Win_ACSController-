using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using Win_ACSController_472.Enums;
using Win_ACSController_472.Helpers;
using Win_ACSController_472.Interface;
using Timer = System.Timers.Timer;

namespace Win_ACSController_472.Model
{
    public class PegEventArgs : EventArgs
    {
        public AxisMasks AxisMask { get; }
        public IReadOnlyList<Axis> Axes { get; }
        public int? PointIndex { get; }
        public long? ControllerTick { get; } // 若你有某個控制器時間基準
        public DateTime PcTimestampUtc { get; }

        public PegEventArgs(AxisMasks mask, IReadOnlyList<Axis> axes, int? pointIndex = null, long? controllerTick = null)
        {
            AxisMask = mask;
            Axes = axes;
            PointIndex = pointIndex;
            ControllerTick = controllerTick;
            PcTimestampUtc = DateTime.UtcNow;
        }
    }

    public class AcsControllerService : IAcsControllerService
    {
        public AcsControllerService(IMessenger messenger) 
        {
            this._messenger = messenger;

            _acs = new Api();

            _acs.PHYSICALMOTIONEND += OnAcsPhysicalMotionEnd;
            _acs.PROGRAMEND += OnAcsProgramEnd;
        }

        #region Fields

        private readonly IMessenger _messenger;
        private readonly Api _acs;
        private bool _isConnected = false;
        private Axis[] _allAxesList = null; // 用於 HaltAll 等操作

        public event EventHandler<bool> ConnectionStatusChanged;
        public event Action<AxisMasks> PhysicalMotionEnded;
        public event Action<BufferMasks> BufferProgramEnded;
        public event EventHandler<PegEventArgs> PegFired;

        private bool _IsTCP = true;

        private const int MaxAxes = 8;
        private bool[] _IsMovingList = null;
        private bool[] _IsInPosList = null;
        private bool[] _IsAccList = null;
        private bool[] _IsEnableList = null;

        #endregion

        #region Polling

        private Timer _errorPollingTimer;
        private string _lastErrorMessage = string.Empty;
        public event Action<string> AcsErrorMessageChanged;
        private void StartErrorPolling(int intervalMs = 1000)
        {
            if (_errorPollingTimer == null)
            {
                _errorPollingTimer = new Timer(intervalMs);
                _errorPollingTimer.Elapsed += ErrorPollingTimer_Elapsed;
                _errorPollingTimer.AutoReset = true;
            }
            _errorPollingTimer.Start();
        }

        private void StopErrorPolling()
        {
            _errorPollingTimer?.Stop();
        }

        private void ErrorPollingTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            if (_isConnected && _acs != null)
            {
                // 假設 ACS 有 GetLastError() 或 ErrorMessage 屬性
                int errorCode = 0;
                string errorMsg = string.Empty;
                try
                {
                    // 根據 ACS SDK 實際API調整
                    errorCode = _acs.GetLastError();
                    if (errorCode != 0)
                    {
                        errorMsg = _acs.GetErrorString(errorCode);
                        _acs.Send("FCLEAR");
                    }
                }
                catch (Exception ex) 
                {
                    /* 忽略例外 */
                    Debug.WriteLine($"ErrorPollingTimer_Elapsed Exception : {ex.Message}\r\n{ex.StackTrace}");
                    AcsErrorMessageChanged?.Invoke($"ErrorPollingTimer_Elapsed Exception : {ex.Message}");
                }

                if (!string.IsNullOrEmpty(errorMsg) && errorMsg != _lastErrorMessage)
                {
                    _lastErrorMessage = $"Error({errorCode}):{errorMsg}";
                    AcsErrorMessageChanged?.Invoke(_lastErrorMessage);
                }
            }
        }

        private System.Timers.Timer _statusScanner;
        private int[] _mstCache = new int[32];
        private double[] _fposCache = new double[32];

        private void InitializeScanner()
        {
            Task.Run(async () =>
            {
                while (_isConnected)
                {
                    try
                    {
                        // 這就是您之前提的 ScanStatusAsync，負責「搬資料」
                        await ScanStatusAsync();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"掃描失敗: {ex.Message}");
                    }

                    // 控制更新率，30ms 是一個平衡點 (不卡通訊也不延遲)
                    await Task.Delay(30);
                }
            });
        }

        private async Task ScanStatusAsync()
        {
            if (!_isConnected) return;

            try
            {
                // 定義要監控的軸範圍 (例如 0 到 7)
                int start = 0;
                int end = 5;

                // --- 核心優化：批量抓取所有必要的變數 ---
                // 一次通訊拿回 8 軸的 MST, FPOS, RPOS, PE, FVEL, FAULT
                var mstArray = (int[])await Task.Run(() => _acs.ReadVariableAsVector("MST", ProgramBuffer.ACSC_NONE, start, end));
                var fposArray = (double[])await Task.Run(() => _acs.ReadVariableAsVector("FPOS", ProgramBuffer.ACSC_NONE, start, end));
                var rposArray = (double[])await Task.Run(() => _acs.ReadVariableAsVector("RPOS", ProgramBuffer.ACSC_NONE, start, end));
                var peArray = (double[])await Task.Run(() => _acs.ReadVariableAsVector("PE", ProgramBuffer.ACSC_NONE, start, end));
                var fvelArray = (double[])await Task.Run(() => _acs.ReadVariableAsVector("FVEL", ProgramBuffer.ACSC_NONE, start, end));
                var faultArray = (int[])await Task.Run(() => _acs.ReadVariableAsVector("FAULT", ProgramBuffer.ACSC_NONE, start, end));
                var flagArray = (int[])await Task.Run(() => _acs.ReadVariableAsVector("MFLAGS", ProgramBuffer.ACSC_NONE, start, end));

                // --- 將數據塞入快取 (根據您提供的 bit 邏輯) ---
                for (int i = start; i <= end; i++)
                {
                    Axis axis = (Axis)i;
                    int mst = mstArray[i];
                    int fault = faultArray[i];
                    int flag = flagArray[i];

                    var data = new AxisData
                    {
                        AxisNo = axis,
                        // 參考您提供的 bit 定義
                        IsEnable = IsBitSet(mst, 0),
                        IsInPosition = IsBitSet(mst, 4),
                        IsMoving = IsBitSet(mst, 5),
                        IsAccelerating = IsBitSet(mst, 6),

                        ReferencePosition = rposArray[i],
                        FeedbackPosition = fposArray[i],
                        PositionError = peArray[i],
                        ActualVelocity = fvelArray[i],

                        // 參考您提供的 FAULT bit 定義
                        RightLimit = IsBitSet(fault, 0),
                        LeftLimit = IsBitSet(fault, 1),
                        SoftwareRightLimit = IsBitSet(fault, 5),
                        SoftwareLeftLimit = IsBitSet(fault, 6),

                        IsHoming = IsBitSet(flag, 3),
                        IsBrushlessCommutation = IsBitSet(flag, 9),
                    };

                    /*?MST(0)
                  0 ON  Enabled (#ENABLED)
                  1 OFF Open Loop (#OPEN)
                  4 ON  In Position (#INPOS)
                  5 OFF Moving (#MOVE)
                  6 OFF Accelerating (#ACC)
                 25 OFF Settled In Radius 1 (#INTARGA)
                 26 OFF Settled In Radius 2 (#INTARGB)
                 27 OFF Settled In Radius 3 (#INTARGC)
                    */
                    /* ?FAULT(0)
                  0 OFF Hardware Right Limit (#RL)
                  1 OFF Hardware Left Limit (#LL)
                  2 OFF Network Error (#NT)
                  4 OFF Motor Overheat (#HOT)
                  5 OFF Software Right Limit (#SRL)
                  6 OFF Software Left Limit (#SLL)
                  7 OFF Encoder 1 Not Connected (#ENCNC)
                  8 OFF Encoder 2 Not Connected (#ENC2NC)
                  9 OFF Drive Fault (#DRIVE)
                 10 OFF Encoder 1 Error (#ENC)
                 11 OFF Encoder 2 Error (#ENC2)
                 12 OFF Non-Critical Pos. Error (#PE)
                 13 OFF Critical Position Error (#CPE)
                 14 OFF Velocity Limit (#VL)
                 15 OFF Acceleration Limit (#AL)
                 16 OFF Drive/Motor Overcurrent (#CL)
                 17 OFF Servo Processor Alarm (#SP)
                 18 OFF Safe Torque Off (#STO)
                 20 OFF HSSI Not Connected (#HSSINC)
                */
                    /* ?MFLAGS(0)
                  0 OFF Dummy Axis (#DUMMY)
                  1 OFF Open Loop Control (#OPEN)
                  2 OFF Microstepper mode (#MICRO)
                  3 ON  Homing OK (Absolute Feedback) (#HOME)
                  4 OFF P/D Stepper (#STEPPER)
                  5 OFF Stepper-To-Encoder Loop (#ENCLOOP)
                  6 OFF Stepper with Encoder Feedback (#STEPENC)
                  7 OFF NanoMotion Piezoceramic Motor (#NANO)
                  8 ON  Brushless Motor (#BRUSHL)
                  9 ON  Brushless Commutation OK (#BRUSHOK)
                 10 OFF 2 Phase Motor (#PHASE2)
                 11 OFF Dynamic Brake Mode (#DBRAKE)
                 12 OFF Invert Encoder Direction (#INVENC)
                 13 OFF Invert Driver Output (#INVDOUT)
                 14 ON  Enable Notch Filter (#NOTCH)
                 15 OFF Disable Second Order Filter (#NOFILT)
                 16 ON  Enable BI-Quad Filter (#BI_QUAD)
                 17 ON  Default Connection (#DEFCON)
                 18 OFF Fast Sin-Cos (#FASTSC)
                 19 ON  Protracted ENABLE (#ENMOD)
                 20 OFF Dual Loop Control (#DUALLOOP)
                 21 ON  Linear Motor (#LINEAR)
                 22 OFF Absolute Encoder Commutation (#ABSCOMM)
                 23 OFF Mechanical Brake (#BRAKE)
                 24 OFF Remote HSSI Drive (#HSSI)
                 25 OFF Gantry (#GANTRY)
                 26 OFF Enable BI-Quad1 Filter (#BI_QUAD1)
                 27 ON  Hall Commutation (#HALL)
                 28 ON  Invert Hall Direction (#INVHALL)
                 29 OFF Modulo Axis (#MODULO)
                 30 ON  User Bit 1 (#USER1)
                 31 OFF User Bit 2 (#USER2)
                    */

                    // 更新到 ConcurrentDictionary
                    _axisStatusCache[axis] = data;

                    // 同時更新您之前的 bool[] 陣列 (如果其他地方有用到)
                    if (_IsMovingList != null) _IsMovingList[i] = data.IsMoving;
                    if (_IsInPosList != null) _IsInPosList[i] = data.IsInPosition;
                    if (_IsAccList != null) _IsAccList[i] = data.IsAccelerating;
                    if (_IsEnableList != null) _IsEnableList[i] = data.IsEnable;
                }
            }
            catch { /* 處理斷線或通訊錯誤 */ }
        }

        private readonly System.Collections.Concurrent.ConcurrentDictionary<Axis, AxisData> _axisStatusCache
                        = new System.Collections.Concurrent.ConcurrentDictionary<Axis, AxisData>();

        public AxisData GetCachedAxisStatus(Axis axis)
        {
            _axisStatusCache.TryGetValue(axis, out var data);
            return data;
        }

        private void RegisterPegEvents()
        {
            try
            {
                // 你可二選一（PEG 或 TRIGGER）；這裡示範 PEG
                _acs.PEG += OnAcsPeg;                // AxisEventHandler
                _acs.PEG_EXT += OnAcsPegExt;         // AxisExtEventHandler（帶更多遮罩資訊）
                                                     // 如果未來採用 TRIGGER 模式：
                                                     // _acs.TRIGGER += OnAcsTrigger;
                                                     // _acs.TRIGGER_EXT += OnAcsTriggerExt;
            }
            catch (Exception ex)
            {
                Trace.TraceError($"RegisterPegEvents failed: {ex.Message}");
            }
        }

        public void EnsurePegEventsEnabled()
        {
            if (!_isConnected) return;
            try
            {
                // 1) 對 PEG 中斷打開遮罩（所有軸）
                _acs.SetCallbackMask(Interrupts.ACSC_INTR_PEG, (ulong)AxisMasks.ACSC_ALL);

                // 2) 啟用 PEG 事件
                _acs.EnableEvent(Interrupts.ACSC_INTR_PEG);

                // （可選）若你要 PEG_EXT 版，也可以：
                // _acs.SetCallbackMaskExt(Interrupts.ACSC_INTR_PEG, new AXMASK_EXT { ... });
                // _acs.EnableEventExt(Interrupts.ACSC_INTR_PEG);

                // 3) 驗證遮罩確實生效（除錯用）
                var mask = _acs.GetCallbackMask(Interrupts.ACSC_INTR_PEG);
                Debug.WriteLine($"[PEG] callback mask = 0x{mask:X}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"EnsurePegEventsEnabled failed: {ex.Message}");
            }
        }

        private void UnregisterPegEvents()
        {
            try
            {
                _acs.PEG -= OnAcsPeg;
                _acs.PEG_EXT -= OnAcsPegExt;
                // _acs.TRIGGER -= OnAcsTrigger;
                // _acs.TRIGGER_EXT -= OnAcsTriggerExt;
            }
            catch { /* ignore */ }
        }


        private void OnAcsPeg(AxisMasks axisMask)
        {
            try
            {
                var axes = AxisMaskHelper.ToAxes(axisMask, maxAxes: 8 /*依實際改*/);
                Debug.WriteLine($"OnAcsPeg {axes.First()}");
                PegFired?.Invoke(this, new PegEventArgs(axisMask, axes));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"OnAcsPeg failed: {ex.Message}");
            }
        }

        private void OnAcsPegExt(AxisMasksStruct extMask)
        {
            try
            {
                AxisMasks axisMask0To63 = extMask.AxisMasks0To63;
                var axes = AxisMaskHelper.ToAxes(axisMask0To63, maxAxes: 8 /*依實際改*/);
                Debug.WriteLine($"OnAcsPegExt {axes.First()}");
                PegFired?.Invoke(this, new PegEventArgs(axisMask0To63, axes));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"OnAcsPegExt failed: {ex.Message}");
            }
        }

        // 視你的 PEG 流程是否維護一個遞增索引（例如 ACSPL+ 內：PEG 命中時自加）
        // 也可以由 PEG 階段自動把「即將命中的」點索引寫到共享變數，事件發生時 PC 讀取。
        private int? TryReadPegIndex()
        {
            try
            {
                // 例：?PEG_IDX（你自訂的變數名）
                object v = _acs.ReadVariable("PEG_IDX", ProgramBuffer.ACSC_NONE, -1, -1);
                return Convert.ToInt32(v);
            }
            catch { return null; }
        }

        private long? TryReadControllerTick()
        {
            try
            {
                // 例：讀某個你自訂的 Tick 變數或系統變數
                // object v = _acs.ReadVariable("TICK", ProgramBuffer.ACSC_NONE, -1, -1);
                // return Convert.ToInt64(v);
                return null;
            }
            catch { return null; }
        }

        /// <summary>
        /// PEG 設定（簡化版）：只設定 PEG 邏輯，不強制綁定 DO。
        /// 若你同時也要用 DO 輸出，請另外呼叫 AssignPegOutputsNT(...)。
        /// </summary>
        public void ConfigurePegForAxis(
            Axis axis,
            PegMode mode,
            double pulseWidthMs,
            // Incremental 用
            double? firstPoint = null,
            double? interval = null,
            double? lastPoint = null,
            // PointArray 用
            string pointArrayVar = null, // 例如 "PEG_ARRAY"
            int firstIndex = 0,
            int lastIndex = -1,
            int tbNumber = 0,
            double tbPeriodMs = 1.0)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return;

            // pulseWidth 轉成 ACS 需要的單位（若 API 直接吃毫秒則可直接傳）
            double width = pulseWidthMs;

            switch (mode)
            {
                case PegMode.Incremental:
                    if (!firstPoint.HasValue || !interval.HasValue || !lastPoint.HasValue)
                        throw new ArgumentException("Incremental 模式需要 firstPoint/interval/lastPoint");
                    // PegIncNT(flags, axis, width, firstPoint, interval, lastPoint, tbNumber, tbPeriod)
                    _acs.PegIncNT(MotionFlags.ACSC_NONE, axis, width,
                                  firstPoint.Value, interval.Value, lastPoint.Value,
                                  tbNumber, tbPeriodMs);
                    break;

                case PegMode.PointArray:
                    if (string.IsNullOrWhiteSpace(pointArrayVar))
                        throw new ArgumentException("PointArray 模式需要 pointArrayVar（控制器內的變數名）");

                    if (lastIndex < 0) lastIndex = firstIndex; // 單點或你也可改成陣列長度-1

                    // PegRandomNT(flags, axis, width, mode, firstIndex, lastIndex, pointArray, stateArray, tbNumber, tbPeriod)
                    // 這裡 mode 參數依 ACS 文件：0/1 決定正/負邊緣等，若不確定先給 0
                    int randMode = 0;
                    string stateArrayVar = null; // 若不使用 state array，可給 null 或空字串（視 SDK 版本）
                    _acs.PegRandomNT(MotionFlags.ACSC_NONE, axis, width,
                                     randMode, firstIndex, lastIndex,
                                     pointArrayVar, stateArrayVar,
                                     tbNumber, tbPeriodMs);
                    break;

                default:
                    throw new NotSupportedException($"未支援的 PEG 模式：{mode}");
            }
        }

        public void WritePegXPoints(double[] xPoints, string varName = "PEG_ARRAY_X")
        {
            if (!_isConnected) return;
            _acs.WriteVariable(xPoints, varName, ProgramBuffer.ACSC_NONE);
            _acs.WriteVariable(xPoints.Length, "PEG_X_COUNT", ProgramBuffer.ACSC_NONE); // 可選
        }

        public void ConfigurePegForXAxisPointArray(Axis xAxis = Axis.ACSC_AXIS_0, string xPointArrayVar = "PEG_ARRAY_X", int firstIndex = 0, int lastIndex = -1, double pulseWidthMs = 0.5, int tbNumber = 0, double tbPeriodMs = 1.0, int randMode = 0)// ACS PegRandomNT 的 mode，通常 0 先就好
        {
            if (!_isConnected || xAxis == Axis.ACSC_NONE) return;

            if (lastIndex < 0)
            {
                // 若你前面有寫 PEG_X_COUNT，可從控制器讀回長度，這裡示範走 host 端帶入。
                // 為簡化，預設 lastIndex 由呼叫方傳正確值。
                throw new ArgumentException("lastIndex 未指定，請傳入 xPoints.Length - 1。");
            }

            var limitVal = DetectRandomPegLimit(_acs, xAxis, xPointArrayVar, lastIndex, 32);
            Debug.WriteLine($"PEG 接受點數為 : {limitVal}");
            if (limitVal < 0)
            {
                throw new ArgumentException("limitVal < 0");
            }

            _acs.PegRandomNT(
                MotionFlags.ACSC_NONE,
                xAxis,
                pulseWidthMs,
                randMode,
                firstIndex,
                limitVal,
                xPointArrayVar,
                "",         // 不用 state array 可給 null（視 SDK 版本允不允許）
                tbNumber,
                tbPeriodMs
            );
        }

        public int DetectRandomPegLimit(Api _acs, Axis xAxis = Axis.ACSC_AXIS_0, string arrayName = "PEG_ARRAY_X",
                                        int maxTry = 8192, int step = 128)
        {
            // 假設你已經寫入 PEG_ARRAY_X 並至少有 maxTry 個值（或你可以動態填充）
            var ok = 0;
            for (int n = step; n <= maxTry; n += step)
            {
                try
                {
                    _acs.PegRandomNT(MotionFlags.ACSC_NONE,
                                     xAxis,
                                     width: 0.5,
                                     mode: 0,
                                     firstIndex: 0,
                                     lastIndex: n - 1,
                                     pointArray: arrayName,
                                     stateArray: "",     // 別傳 null
                                     tbNumber: 0,
                                     tbPeriod: 1.0);
                    ok = n;
                }
                catch
                {
                    break; // 這一步失敗，上一個 ok 就是極限或接近極限
                }
            }
            return ok; // 建議再保留 5~10% 安全邊界作為 pageSize
        }

        /// <summary>
        /// （可選）把 PEG 綁到 DO 的 bit（若你想讓控制器同時輸出 DO）
        /// </summary>
        public void AssignPegOutputBit(Axis axis, int outputIndex, int bitNumber)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return;
            int bitCode = 1 << bitNumber;
            _acs.AssignPegOutputsNT(axis, outputIndex, bitCode);
        }



        public void StartPeg(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return;
            _acs.StartPegNT(axis);
        }

        public void StopPeg(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return;
            _acs.StopPegNT(axis);
        }

        #endregion

        #region Properties

        public bool IsConnected => _isConnected;

        public bool IsTCP
        {
            get { return _IsTCP; }
            set
            {
                if (_IsTCP == value) return;
                _IsTCP = value;
            }
        }

        #endregion

        #region Command

        public bool OpenTcpIpConnection(string ipAddress, int port)
        {
            try
            {
                IsTCP = true;
                if (_isConnected) CloseConnection(); // 先關閉已有的連線

                _acs.OpenCommEthernetTCP(ipAddress, port);
                _isConnected = true;
                InitializeAfterConnection();
                ConnectionStatusChanged?.Invoke(this, true);
                return true;
            }
            catch (Exception ex)
            {
                _messenger?.Send(new AxisEventData(Axis.ACSC_NONE, $"TCP/IP 連線失敗 ({ipAddress}:{port}): {ex.Message}"));
                _isConnected = false;
                ConnectionStatusChanged?.Invoke(this, false);
                return false;
            }
        }

        public async Task<bool> TryReconnectTcpIpAsync(string ipAddress, int port, int maxRetry = 3, int delayMs = 2000)
        {
            for (int i = 0; i < maxRetry; i++)
            {
                if (OpenTcpIpConnection(ipAddress, port))
                    return true;
                await Task.Delay(delayMs);
            }
            return false;
        }

        public bool OpenSimulatorConnection()
        {
            try
            {
                IsTCP = false;
                if (_isConnected) CloseConnection();

                _acs.OpenCommSimulator();
                _isConnected = true;
                InitializeAfterConnection();
                ConnectionStatusChanged?.Invoke(this, true);
                return true;
            }
            catch (Exception ex)
            {
                Trace.TraceError($"模擬器連線失敗: {ex.Message}");
                _isConnected = false;
                ConnectionStatusChanged?.Invoke(this, false);
                return false;
            }
        }

        public async Task<bool> TryReconnectSimulatorAsync(int maxRetry = 3, int delayMs = 2000)
        {
            for (int i = 0; i < maxRetry; i++)
            {
                if (OpenSimulatorConnection())
                    return true;
                await Task.Delay(delayMs);
            }
            return false;
        }

        private void InitializeAfterConnection()
        {
            if (!_isConnected) return;
            // 獲取軸總數並準備 _allAxesList
            int totalAxes = GetTotalAxes();
            if (totalAxes > 0)
            {
                _allAxesList = new Axis[totalAxes + 1];
                for (int i = 0; i < totalAxes; i++)
                {
                    _allAxesList[i] = (Axis)i;
                }
                _allAxesList[totalAxes] = Axis.ACSC_NONE;
            }
            InitializeArrays();
            StartErrorPolling();
            InitializeScanner();

            //RegisterPegEvents();
            //EnsurePegEventsEnabled();
            //StartStatusBackgroundLoop();
        }

        public void InitializeArrays()
        {
            _IsMovingList = new bool[MaxAxes];
            _IsInPosList = new bool[MaxAxes];
            _fposCache = new double[MaxAxes];
        }

        public void CloseConnection()
        {
            if (_isConnected)
            {
                try
                {
                    StopErrorPolling();
                    _acs.CloseComm();
                }
                catch (Exception ex)
                {
                    Trace.TraceError($"關閉通訊時發生錯誤: {ex.Message}");
                }
                finally
                {
                    _isConnected = false;
                    _allAxesList = null;
                    ConnectionStatusChanged?.Invoke(this, false);
                }
            }
        }

        public void TerminateOtherUmdConnections()
        {
            try
            {
                // 假設 "MyApplicationName.exe" 是您目前應用程式的執行檔名
                // 您可能需要一種更可靠的方式來獲取目前應用程式的名稱
                string currentAppName = Process.GetCurrentProcess().ProcessName + ".exe";//ACS.Framework.exe

                ACSC_CONNECTION_DESC[] connectionList = _acs.GetConnectionsList();
                foreach (ACSC_CONNECTION_DESC conn in connectionList)
                {
                    if (currentAppName.Equals((string)conn.Application, StringComparison.OrdinalIgnoreCase) == false)
                    {
                        _acs.TerminateConnection(conn);
                        Trace.TraceInformation($"已終止 UMD 連線: {conn.Application}");
                    }
                }
                for (int index = 0; index < connectionList.Length; index++)
                {

                    if (currentAppName.CompareTo((string)connectionList[index].Application) != 0)
                        _acs.TerminateConnection(connectionList[index]);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError($"終止其他 UMD 連線時發生錯誤: {ex.ToString()}");
            }
        }

        public int GetTotalAxes()
        {
            if (!_isConnected) return -1;
            try
            {
                // 使用 Transaction 或 GetSysInfo，根據您 Form1.cs 的偏好
                string strTemp = _acs.Transaction("?SYSINFO(13)");
                return Convert.ToInt32(strTemp.Trim());
            }
            catch (Exception ex)
            {
                Trace.TraceError($"獲取總軸數失敗: {ex.Message}");
                return -1;
            }
        }

        public int GetTotalBuffers()
        {
            if (!_isConnected) return -1;
            try
            {
                string strTemp = _acs.Transaction("?SYSINFO(10)");
                return Convert.ToInt32(strTemp.Trim());
            }
            catch (Exception ex)
            {
                Trace.TraceError($"獲取總緩衝區數失敗: {ex.Message}");
                return -1;
            }
        }

        // --- Axis Status and Parameters ---
        public MotorStates GetAxisMotorState(Axis axis)
        {
            try
            {
                if (_isConnected)
                {
                    var m_nMotorState = _acs.GetMotorState(axis);
                    if ((m_nMotorState & MotorStates.ACSC_MST_MOVE) != 0) return MotorStates.ACSC_MST_MOVE;
                    if ((m_nMotorState & MotorStates.ACSC_MST_INPOS) != 0) return MotorStates.ACSC_MST_INPOS;
                    if ((m_nMotorState & MotorStates.ACSC_MST_ACC) != 0) return MotorStates.ACSC_MST_ACC;
                    if ((m_nMotorState & MotorStates.ACSC_MST_ENABLE) != 0) return MotorStates.ACSC_MST_ENABLE;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateAxisMotorState Exception: {ex.Message}");
            }
            return MotorStates.ACSC_NONE;
        }

        public bool GetAxisIsMove(Axis axis)
        {
            if (!_isConnected) return false;
            try
            {
                var m_nMotorState = _acs.GetMotorState(axis);
                return (m_nMotorState & MotorStates.ACSC_MST_MOVE) == MotorStates.ACSC_MST_MOVE;
            }
            catch (Exception ex) { Trace.TraceError($"讀取軸 {axis} IsMove 失敗: {ex.Message}"); return false; }
        }

        public bool GetAxisACC(Axis axis)
        {
            if (!_isConnected) return false;
            try
            {
                var m_nMotorState = _acs.GetMotorState(axis);
                return (m_nMotorState & MotorStates.ACSC_MST_ACC) == MotorStates.ACSC_MST_ACC;
            }
            catch (Exception ex) { Trace.TraceError($"讀取軸 {axis} ACC 失敗: {ex.Message}"); return false; }
        }

        public bool GetAxisInPos(Axis axis)
        {
            if (!_isConnected) return false;
            try
            {
                var m_nMotorState = _acs.GetMotorState(axis);
                return (m_nMotorState & MotorStates.ACSC_MST_INPOS) == MotorStates.ACSC_MST_INPOS;
            }
            catch (Exception ex) { Trace.TraceError($"讀取軸 {axis} InPos 失敗: {ex.Message}"); return false; }
        }

        public double GetAxisReferencePosition(Axis axis) => _isConnected ? _acs.GetRPosition(axis) : 0.0;
        public double GetAxisFeedbackPosition(Axis axis) 
        {
            double rtn = 0.0;
            if (_isConnected)
            {
                try
                {
                    rtn = _acs.GetFPosition(axis);
                }
                catch (Exception ex)
                {
                    Trace.TraceError($"讀取軸 {axis} FPOS 失敗: {ex.Message}");
                }
            }
            return rtn;
        }

        public double GetAxisPositionError(Axis axis)
        {
            if (!_isConnected) return 0.0;
            try
            {
                return (double)_acs.ReadVariable("PE", ProgramBuffer.ACSC_NONE, (int)axis, (int)axis);
            }
            catch (Exception ex) { Trace.TraceError($"讀取軸 {axis} PE 失敗: {ex.Message}"); return 0.0; }
        }

        public double GetAxisFeedbackVelocity(Axis axis)
        {
            if (!_isConnected) return 0.0;
            try
            {
                return (double)_acs.ReadVariable("FVEL", ProgramBuffer.ACSC_NONE, (int)axis, (int)axis);
            }
            catch (Exception ex) { Trace.TraceError($"讀取軸 {axis} FVEL 失敗: {ex.Message}"); return 0.0; }
        }

        public int GetAxisFaultStatus(Axis axis)
        {
            if (!_isConnected) return 0;
            try
            {
                // 假設 FAULT 變數是一個陣列，需要用 ReadVariableVector 或 ReadVariable(..., axis, axis)
                object faultVar = _acs.ReadVariable("FAULT", ProgramBuffer.ACSC_NONE, (int)axis, (int)axis);
                if (faultVar is int faultStatus) return faultStatus;
                if (faultVar is double dblFault) return (int)dblFault; // 某些變數可能以 double 回傳
                // 如果是陣列，需要處理
                // object faultVector = _acs.ReadVariableAsVector("FAULT", ProgramBuffer.ACSC_NONE, 0, GetTotalAxes() -1);
                // if (faultVector is Array arr && (int)axis < arr.Length) return (int)arr.GetValue((int)axis);

            }
            catch (Exception ex) { Trace.TraceError($"讀取軸 {axis} FAULT 失敗: {ex.Message}"); }
            return 0;
        }

        public double GetAxisVelocity(Axis axis) => _isConnected ? _acs.GetVelocity(axis) : 0.0;

        public void SetAxisVelocity(Axis axis, double velocity, bool immediate = true)
        {
            if (!_isConnected) return;
            try
            {
                if (immediate) _acs.SetVelocityImm(axis, velocity);
                else _acs.SetVelocity(axis, velocity);
            }
            catch (Exception ex) { Trace.TraceError($"設定軸 {axis} 速度失敗: {ex.Message}"); }
        }
        public async Task SetAxisVelocityAsync(Axis axis, double velocity, bool immediate = true, CancellationToken token = default)
        {
            if (!_isConnected) return;
            try
            {
                await Task.Run(() =>
                {
                    if (immediate)
                        _acs.SetVelocityImm(axis, velocity);
                    else
                        _acs.SetVelocity(axis, velocity);
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Trace.TraceError($"設定軸 {axis} 速度失敗: {ex.Message}");
            }
        }
        // 類似地實作 Get/Set Acceleration, Deceleration, KillDeceleration, Jerk

        public double GetAxisAcceleration(Axis axis) => _isConnected ? _acs.GetAcceleration(axis) : 0.0;
        public void SetAxisAcceleration(Axis axis, double acceleration, bool immediate = true)
        {
            if (!_isConnected) return;
            if (immediate) _acs.SetAccelerationImm(axis, acceleration); else _acs.SetAcceleration(axis, acceleration);
        }

        public double GetAxisDeceleration(Axis axis) => _isConnected ? _acs.GetDeceleration(axis) : 0.0;
        public void SetAxisDeceleration(Axis axis, double deceleration, bool immediate = true)
        {
            if (!_isConnected) return;
            if (immediate) _acs.SetDecelerationImm(axis, deceleration); else _acs.SetDeceleration(axis, deceleration);
        }

        public double GetAxisKillDeceleration(Axis axis) => _isConnected ? _acs.GetKillDeceleration(axis) : 0.0;
        public void SetAxisKillDeceleration(Axis axis, double killDeceleration, bool immediate = true)
        {
            if (!_isConnected) return;
            if (immediate) _acs.SetKillDecelerationImm(axis, killDeceleration); else _acs.SetKillDeceleration(axis, killDeceleration);
        }

        public double GetAxisJerk(Axis axis) => _isConnected ? _acs.GetJerk(axis) : 0.0;
        public void SetAxisJerk(Axis axis, double jerk, bool immediate = true)
        {
            if (!_isConnected) return;
            if (immediate) _acs.SetJerkImm(axis, jerk); else _acs.SetJerk(axis, jerk);
        }

        public AxisData GetAllAxisStatus(Axis axis)
        {
            if (!_isConnected) return null;
            try
            {
                // 透過一個 Transaction 指令，用 '?' 查詢多個變數，用 CR (Chr(13)) 分隔
                // ACS 會返回一個多行的字串，每行是對應變數的值
                int axisIndex = (int)axis;
                string command = $"?MST({axisIndex}),RPOS({axisIndex}),FPOS({axisIndex}),PE({axisIndex}),FVEL({axisIndex}),FAULT({axisIndex})";
                //?MST(0),RPOS(0),FPOS(0),PE(0),FVEL(0),FAULT(0)
                string response = _acs.Transaction(command);

                // 解析回應字串
                string[] values = response.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (values.Length >= 6)
                {
                    var axisData = new AxisData() { AxisNo = axis };
                    for (int i = 0; i < values.Length; i++)
                    {
                        string sNo = values[i].Substring(0, 3).Trim();
                        string sFlag = values[i].Substring(4, 3).Trim();
                        switch (i)
                        {
                            case 0: axisData.IsEnable = sFlag == "ON"; break;
                            case 2: axisData.IsInPosition = sFlag == "ON"; break;
                            case 3: axisData.IsMoving = sFlag == "ON"; break;
                            case 4: axisData.IsAccelerating = sFlag == "ON"; break;
                            case 16: axisData.SoftwareRightLimit = sFlag == "ON"; break;
                            case 17: axisData.SoftwareLeftLimit = sFlag == "ON"; break;
                            case 8: axisData.ReferencePosition = double.Parse(values[i].Trim()); break;
                            case 9: axisData.FeedbackPosition = double.Parse(values[i].Trim()); break;
                            case 10: axisData.ActualVelocity = double.Parse(values[i].Trim()); break;
                            case 11: axisData.PositionError = double.Parse(values[i].Trim()); break;
                            case 12: axisData.RightLimit = sFlag == "ON"; break;
                            case 13: axisData.LeftLimit = sFlag == "ON"; break;
                        }
                        if (i >= 12 && i <= 30)
                        {
                            if(sFlag == "ON")
                            {
                                axisData.AxisFaultStatus = int.Parse(sNo);
                            }
                        }
                    }
                    return axisData;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError($"批次讀取軸 {axis} 狀態失敗: {ex.Message}");
            }
            return null;
        }

        public AxisData GetAxisProfiles(Axis axis)
        {
            if (!_isConnected) return null;
            try
            {
                // 透過一個 Transaction 指令，用 '?' 查詢多個變數，用 CR (Chr(13)) 分隔
                // ACS 會返回一個多行的字串，每行是對應變數的值
                int axisIndex = (int)axis;
                string command = $"?VEL({axisIndex}),RPOS({axisIndex}),FPOS({axisIndex}),PE({axisIndex}),FVEL({axisIndex}),FAULT({axisIndex})";
                string response = _acs.Transaction(command);

                // 解析回應字串
                string[] values = response.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (values.Length >= 6)
                {
                    return new AxisData
                    {
                        MotorStates = (MotorStates)int.Parse(values[0]),
                        ReferencePosition = double.Parse(values[1]),
                        FeedbackPosition = double.Parse(values[2]),
                        PositionError = double.Parse(values[3]),
                        Velocity = double.Parse(values[4]),
                        AxisFaultStatus = int.Parse(values[5])
                    };
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError($"批次讀取軸 {axis} 狀態失敗: {ex.Message}");
            }
            return null;
        }

        public AxisData GetCombinedStatus(Axis axis)
        {
            if (!_isConnected) return null;

            try
            {
                int mst = GetMotorStateSafe(axis);
                double fpos = GetVariable("FPOS", ProgramBuffer.ACSC_NONE, axis);
                double rpos = GetVariable("RPOS", ProgramBuffer.ACSC_NONE, axis);
                double pe = GetVariable("PE", ProgramBuffer.ACSC_NONE, axis);
                double fvel = GetVariable("FVEL", ProgramBuffer.ACSC_NONE, axis);
                int fault = GetVariableAsInt("FAULT", ProgramBuffer.ACSC_NONE, axis);
                
                return new AxisData
                {
                    AxisNo = axis,
                    IsEnable = IsBitSet(mst, 0),
                    IsInPosition = IsBitSet(mst, 4),
                    IsMoving = IsBitSet(mst, 5),
                    IsAccelerating = IsBitSet(mst, 6),
                    ReferencePosition = rpos,
                    FeedbackPosition = fpos,
                    PositionError = pe,
                    ActualVelocity = fvel,
                    RightLimit = IsBitSet(fault, 0),         // #RL
                    LeftLimit = IsBitSet(fault, 1),          // #LL
                    SoftwareRightLimit = IsBitSet(fault, 5), // #SRL
                    SoftwareLeftLimit = IsBitSet(fault, 6),  // #SLL
                };
                /*?MST(0)
                  0 ON  Enabled (#ENABLED)
                  1 OFF Open Loop (#OPEN)
                  4 ON  In Position (#INPOS)
                  5 OFF Moving (#MOVE)
                  6 OFF Accelerating (#ACC)
                 25 OFF Settled In Radius 1 (#INTARGA)
                 26 OFF Settled In Radius 2 (#INTARGB)
                 27 OFF Settled In Radius 3 (#INTARGC)
                ?MFLAGS(0)
                  0 OFF Dummy Axis (#DUMMY)
                  1 OFF Open Loop Control (#OPEN)
                  2 OFF Microstepper mode (#MICRO)
                  3 ON  Homing OK (Absolute Feedback) (#HOME)
                  4 OFF P/D Stepper (#STEPPER)
                  5 OFF Stepper-To-Encoder Loop (#ENCLOOP)
                  6 OFF Stepper with Encoder Feedback (#STEPENC)
                  7 OFF NanoMotion Piezoceramic Motor (#NANO)
                  8 ON  Brushless Motor (#BRUSHL)
                  9 ON  Brushless Commutation OK (#BRUSHOK)
                 10 OFF 2 Phase Motor (#PHASE2)
                 11 OFF Dynamic Brake Mode (#DBRAKE)
                 12 OFF Invert Encoder Direction (#INVENC)
                 13 OFF Invert Driver Output (#INVDOUT)
                 14 ON  Enable Notch Filter (#NOTCH)
                 15 OFF Disable Second Order Filter (#NOFILT)
                 16 ON  Enable BI-Quad Filter (#BI_QUAD)
                 17 ON  Default Connection (#DEFCON)
                 18 OFF Fast Sin-Cos (#FASTSC)
                 19 ON  Protracted ENABLE (#ENMOD)
                 20 OFF Dual Loop Control (#DUALLOOP)
                 21 ON  Linear Motor (#LINEAR)
                 22 OFF Absolute Encoder Commutation (#ABSCOMM)
                 23 OFF Mechanical Brake (#BRAKE)
                 24 OFF Remote HSSI Drive (#HSSI)
                 25 OFF Gantry (#GANTRY)
                 26 OFF Enable BI-Quad1 Filter (#BI_QUAD1)
                 27 ON  Hall Commutation (#HALL)
                 28 ON  Invert Hall Direction (#INVHALL)
                 29 OFF Modulo Axis (#MODULO)
                 30 ON  User Bit 1 (#USER1)
                 31 OFF User Bit 2 (#USER2)
                ?FAULT(0)
                  0 OFF Hardware Right Limit (#RL)
                  1 OFF Hardware Left Limit (#LL)
                  2 OFF Network Error (#NT)
                  4 OFF Motor Overheat (#HOT)
                  5 OFF Software Right Limit (#SRL)
                  6 OFF Software Left Limit (#SLL)
                  7 OFF Encoder 1 Not Connected (#ENCNC)
                  8 OFF Encoder 2 Not Connected (#ENC2NC)
                  9 OFF Drive Fault (#DRIVE)
                 10 OFF Encoder 1 Error (#ENC)
                 11 OFF Encoder 2 Error (#ENC2)
                 12 OFF Non-Critical Pos. Error (#PE)
                 13 OFF Critical Position Error (#CPE)
                 14 OFF Velocity Limit (#VL)
                 15 OFF Acceleration Limit (#AL)
                 16 OFF Drive/Motor Overcurrent (#CL)
                 17 OFF Servo Processor Alarm (#SP)
                 18 OFF Safe Torque Off (#STO)
                 20 OFF HSSI Not Connected (#HSSINC)
                */
            }
            catch { return null; }
        }

        private bool IsBitSet(int value, int bit) => (value & (1 << bit)) != 0;

        public bool IsMoving_Communicate(Axis axis)
        {
            if (!_isConnected) return false;

            try
            {
                int mst = GetMotorStateSafe(axis);
                return IsBitSet(mst, 5);
            }
            catch { return false; }
        }

        public bool IsMoving(Axis axis)
        {
            if (!_isConnected || _IsMovingList == null) return false; 
            return _IsMovingList[(int)axis];
        }

        public int GetMotorStateSafe(Axis axis)
        {
            // 1. 雙重檢查連線狀態
            if (!_isConnected || _acs == null) return 0;

            try
            {
                int idx = (int)axis;
                object val = _acs.ReadVariable("MST", ProgramBuffer.ACSC_NONE, idx, idx);
                return Convert.ToInt32(val);
            }
            catch (COMException ex)
            {
                // 捕獲通訊錯誤（例如斷線造成的 RPC 伺服器不可用）
                _messenger?.Send(new AxisEventData(axis, $"通訊中斷: {ex.Message}"));
                return 0;
            }
            catch (Exception ex)
            {
                _messenger?.Send(new AxisEventData(axis, $"讀取失敗: {ex.Message}"));
                return 0;
            }
        }

        public double GetVariable(string varName, ProgramBuffer buffer, Axis axis)
        {
            if (!_isConnected) return 0.0;
            try
            {
                int idx = (int)axis;
                object val = _acs.ReadVariable(varName, buffer, idx, idx);
                return Convert.ToDouble(val);
            }
            catch (Exception ex)
            {
                _messenger?.Send(new AxisEventData(axis, $"讀取變數 {varName} 失敗: {ex.Message}"));
                return 0.0;
            }
        }

        public int GetVariableAsInt(string varName, ProgramBuffer buffer, Axis axis)
        {
            if (!_isConnected) return 0;
            try
            {
                int idx = (int)axis;
                object val = _acs.ReadVariable(varName, buffer, idx, idx);
                return Convert.ToInt32(val);
            }
            catch (Exception ex)
            {
                _messenger?.Send(new AxisEventData(axis, $"讀取變數 {varName} 失敗: {ex.Message}"));
                return 0;
            }
        }

        // --- Axis Motion Control ---
        public void EnableAxis(Axis axis) { if (_isConnected && null != _acs && axis != Axis.ACSC_NONE) _acs.Enable(axis); _messenger?.Send(new AxisEventData(axis, "EnableAxis")); }
        public void EnableAxes(Axis[] axes) { if (_isConnected && null != _acs) _acs.EnableM(axes); }
        public void DisableAxis(Axis axis) { if (_isConnected && null != _acs && axis != Axis.ACSC_NONE) _acs.Disable(axis); _messenger?.Send(new AxisEventData(axis, "DisableAxis")); }
        public void DisableAxes(Axis[] axes) { if (_isConnected && null != _acs) _acs.DisableM(axes); }
        public void DisableAllAxes() { if (_isConnected && null != _acs) _acs.DisableAll(); }
        public void SetAxisFeedbackPosition(Axis axis, double position) { if (_isConnected) _acs.SetFPosition(axis, position); }

        public void MoveToPoint(Axis axis, double targetPosition, bool isRelative = false)
        {
            if (!_isConnected || Axis.ACSC_NONE == axis) return;
            try
            {
                _acs.ToPoint(isRelative ? MotionFlags.ACSC_AMF_RELATIVE : 0, axis, targetPosition);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"{axis.ToString()} MoveToPoint {targetPosition} Exception : {ex.Message}");
            }
        }

        public async Task MoveToPointAndWaitAsync(Axis axis, double targetPosition, bool isRelative, TimeSpan timeoutMs, CancellationToken token, bool logical = false)
        {
            if (!_isConnected || Axis.ACSC_NONE == axis) return;

            _acs.ToPoint(isRelative ? MotionFlags.ACSC_AMF_RELATIVE : 0, axis, targetPosition);

            try
            {
                if (timeoutMs.TotalMilliseconds > 0)
                    await WaitAxisStopAsync(axis, (int)timeoutMs.TotalMilliseconds, token, logical).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"MoveToPointAndWaitAsync Exception: {ex.Message}");
                throw;
            }
        }

        private Task WaitAxisStopAsync(Axis axis, int timeoutMs, CancellationToken token, bool logical = false)
        {
            return Task.Run(() =>
            {
                using (token.Register(() => { try { _acs.Halt(axis); } catch { } }))
                {
                    if (logical) _acs.WaitLogicalMotionEnd(axis, timeoutMs);
                    else _acs.WaitMotionEnd(axis, timeoutMs);
                }
            }, token);
        }

        public void MoveAxesToPoint(Axis[] axes, double[] targetPositions, bool isRelative = false)
        {
            if (!_isConnected) return;
            try
            {
                _acs.ToPointM(isRelative ? MotionFlags.ACSC_AMF_RELATIVE : 0, axes, targetPositions);
            }
            catch (Exception ex)
            {
                if (axes.Length >=3 && targetPositions.Length >= 2)
                    Debug.WriteLine($"({axes[0].ToString()}, {axes[1].ToString()}) MoveAxesToPoint ({targetPositions[0]}, {targetPositions[1]}) Exception : {ex.Message}");
                else
                    Debug.WriteLine($"MoveAxesToPoint Exception : {ex.Message}");
            }
        }

        public async Task MoveAxesToPointAndWaitAsync(Axis[] axes, double[] targetPositions, bool isRelative, TimeSpan timeoutMs, CancellationToken token, bool logical = false)
        {
            if (!_isConnected) return;
            _acs.ToPointM(isRelative ? MotionFlags.ACSC_AMF_RELATIVE : 0, axes, targetPositions);
            try
            {
                if (timeoutMs.TotalMilliseconds > 0)
                    await WaitAxesStopAsync(axes, (int)timeoutMs.TotalMilliseconds, token, logical).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"MoveAxesToPointAndWaitAsync Exception: {ex.Message}");
                throw;
            }
        }

        private Task WaitAxesStopAsync(Axis[] axes, int timeoutMs, CancellationToken token, bool logical = false)
        {
            if (axes == null)
                throw new ArgumentNullException(nameof(axes));
            if (timeoutMs <= 0)
                throw new ArgumentOutOfRangeException(nameof(timeoutMs), "timeoutMs must be positive.");

            // 只針對有效軸（遇到 ACSC_NONE 就停止）
            var effectiveAxes = EnumerateAxesUntilNone(axes).ToArray();
            if (effectiveAxes.Length == 0)
                return Task.CompletedTask;

            // 不要把 token 傳入 Task.Run，避免 Task 尚未排程就被取消而無法執行 HaltM。
            return Task.Run(() =>
            {
                CancellationTokenRegistration ctr = default;
                var sw = Stopwatch.StartNew();

                try
                {
                    // 註冊取消時的停止動作（全軸停）
                    ctr = token.Register(() =>
                    {
                        try
                        {
                            _acs.HaltM(axes);
                        }
                        catch
                        {
                            // 不吞取消，僅避免控制器例外覆蓋取消語意
                        }
                    });

                    // 進入阻塞等待前先檢查是否已取消
                    token.ThrowIfCancellationRequested();

                    foreach (var axis in effectiveAxes)
                    {
                        // 計算剩餘超時
                        var elapsed = (int)sw.ElapsedMilliseconds;
                        var remaining = timeoutMs - elapsed;
                        if (remaining <= 0)
                            throw new TimeoutException("WaitAxesStopAsync exceeded total timeout.");

                        // 在每次等待前檢查取消
                        token.ThrowIfCancellationRequested();

                        // 依旗標選擇「邏輯/實體」停止條件
                        if (logical)
                            _acs.WaitLogicalMotionEnd(axis, remaining);
                        else
                            _acs.WaitMotionEnd(axis, remaining);

                        // 等待返回後再檢查一次取消（若外部已經觸發取消並且 HaltM 介入，這裡會拋 OCE）
                        token.ThrowIfCancellationRequested();
                    }
                }
                catch (OperationCanceledException)
                {
                    Debug.WriteLine($"WaitAxesStopAsync OperationCanceledException");
                    throw;
                }
                catch (TimeoutException)
                {
                    Debug.WriteLine($"WaitAxesStopAsync TimeoutException Take {sw.ElapsedMilliseconds} ");
                    //throw;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"WaitAxesStopAsync Exception Take {sw.ElapsedMilliseconds} : {ex.Message}");
                    //throw;
                }
                finally
                {
                    sw.Stop();
                    ctr.Dispose();
                }
            });
        }

        public async Task WaitAxesSettledAsync(
            Axis[] axes,
            TimeSpan totalTimeout,
            TimeSpan settleWindow,   // 例如 15ms
            TimeSpan settlePoll,     // 例如 5ms
            double velThreshold,     // 例如 0.01 (工程單位)
            double peThreshold,      // 例如 0.5  (工程單位)
            CancellationToken token)
        {
            // 1) 先用控制器阻塞等待（逐軸 WaitMotionEnd；你已在 WaitAxesStopAsync 實作完成）
            await WaitAxesStopAsync(axes, (int)totalTimeout.TotalMilliseconds, token, logical: false)
                .ConfigureAwait(false); // 建議用 PhysicalMotionEnd 對 step-and-shoot

            // 2) 再做短安定檢查（避免馬達恰好過零速抖動）
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var effectiveAxes = EnumerateAxesUntilNone(axes).ToArray();
            while (sw.Elapsed < settleWindow)
            {
                token.ThrowIfCancellationRequested();

                bool allGood = true;
                foreach (var ax in effectiveAxes)
                {
                    // 直接讀變數（你已經有 GetVariable / 快取也可，但為了這段使用即時性，直接讀 FVEL/PE/MST 最穩）
                    var mst = GetMotorStateSafe(ax);
                    var fvel = GetVariable("FVEL", ProgramBuffer.ACSC_NONE, ax);
                    var pe = GetVariable("PE", ProgramBuffer.ACSC_NONE, ax);

                    bool inpos = (mst & (int)MotorStates.ACSC_MST_INPOS) == (int)MotorStates.ACSC_MST_INPOS;
                    bool notMoving = (mst & (int)MotorStates.ACSC_MST_MOVE) != (int)MotorStates.ACSC_MST_MOVE;

                    if (!(notMoving && inpos && Math.Abs(fvel) <= velThreshold && Math.Abs(pe) <= peThreshold))
                    {
                        allGood = false;
                        break;
                    }
                }

                if (allGood) return; // 連續一輪全部 OK
                await Task.Delay(settlePoll, token).ConfigureAwait(false);
            }

            // 超過 settleWindow 仍未達成，視需求：可視為完成，或擲出提醒
            // throw new TimeoutException("Axes did not settle within settleWindow.");
        }

        private IEnumerable<Axis> EnumerateAxesUntilNone(Axis[] axes)
        {
            if (axes == null) yield break;

            foreach (var axis in axes)
            {
                if (axis.Equals(Axis.ACSC_NONE)) // 假設 enum 名稱為 ACSC_NONE
                    yield break;

                yield return axis;
            }
        }

        public void HaltAxis(Axis axis) 
        {
            if (_isConnected)
            {
                try
                {
                    _acs.Halt(axis);
                }
                catch (Exception ex)
                {
                    Trace.TraceError($"HaltAxis Exception: {ex.Message}");
                }
            }
        }

        public void HaltAxes(Axis[] axes) { if (_isConnected) _acs.HaltM(axes); } // 使用者提供的 Form1.cs 中 HaltAll 是呼叫 HaltM(_allAxesList)

        public void HaltAllSystemAxes() // 實現類似 Form1.cs 中的 HaltAll
        {
            if (_isConnected && _allAxesList != null)
            {
                try
                {
                    _acs.HaltM(_allAxesList);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"HaltAllSystemAxes Exception: {ex.Message}");
                }
            }
        }

        public void JogAxis(Axis axis, double velocityOrDirection, bool useVelocityFlag = false)
        {
            if (!_isConnected || Axis.ACSC_NONE == axis) return;
            try
            {
                if (useVelocityFlag)
                {
                    _acs.Jog(MotionFlags.ACSC_AMF_VELOCITY, axis, velocityOrDirection);
                }
                else
                {
                    _acs.Jog(MotionFlags.ACSC_NONE, axis, velocityOrDirection);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"JogAxis Exception: {ex.Message}");
            }
        }

        public void JogAxes(Axis[] axes, GlobalDirection[] globalDirections, double velocity, bool useVelocityFlag = false)
        {
            if (!_isConnected) return;
            try
            {
                if (useVelocityFlag)
                {
                    _acs.JogM(MotionFlags.ACSC_AMF_VELOCITY, axes, globalDirections, velocity);
                }
                else
                {
                    _acs.JogM(MotionFlags.ACSC_NONE, axes, globalDirections, velocity);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"JogAxis Exception: {ex.Message}");
            }
        }

        // --- Buffer Program Control ---
        public ProgramStates GetBufferProgramState(ProgramBuffer buffer) => _isConnected ? _acs.GetProgramState(buffer) : 0;
        public void RunBufferProgram(ProgramBuffer buffer, string label = null) { if (_isConnected) _acs.RunBuffer(buffer, label); }
        public void StopBufferProgram(ProgramBuffer buffer) { if (_isConnected) _acs.StopBuffer(buffer); }

        // --- Digital I/O Control ---
        public bool ReadDigitalInputPort(int portNumber, out byte data)
        {
            data = 0;
            if (!_isConnected) return false;
            try { data = (byte)_acs.GetInputPort(portNumber); return true; } // GetInputPort 回傳 byte
            catch (Exception ex) { Trace.TraceError($"讀取 DI Port {portNumber} 失敗: {ex.Message}"); return false; }
        }
        public bool ReadDigitalInputPortRange(int startPort, int portCount, byte[] data)
        {
            // ACS SDK 的 GetInputPort 通常一次只讀一個埠。
            // 如果需要讀取一個範圍並放入 byte[]，需要多次呼叫 GetInputPort
            // 或者檢查是否有類似 ReadMultiplePorts 的 API。
            // Form1.cs 中是 _ACS.GetInputPort(0)，暗示一次讀一個。
            // 如果 API 只支援一次一個，則需要迴圈。
            // 假設 data 陣列長度與 portCount 匹配。
            if (!_isConnected || data == null || data.Length < portCount) return false;
            try
            {
                for (int i = 0; i < portCount; i++)
                {
                    data[i] = (byte)_acs.GetInputPort(startPort + i);
                }
                return true;
            }
            catch (Exception ex) { Trace.TraceError($"讀取 DI Port Range 失敗: {ex.Message}"); return false; }
        }

        public bool ReadDigitalInputBit(int portNumber, int bitNumber, out bool bitState)
        {
            bitState = false;
            if (!_isConnected) return false;
            try
            {
                // GetInput 回傳 int，每一位代表一個 bit
                int portValue = _acs.GetInput(portNumber, bitNumber); // GetInput(port, bit) 讀取單個 bit
                bitState = (portValue != 0);
                return true;
            }
            catch (Exception ex) { Trace.TraceError($"讀取 DI Port {portNumber} Bit {bitNumber} 失敗: {ex.Message}"); return false; }
        }

        public bool WriteDigitalOutputPort(int portNumber, byte data)
        {
            if (!_isConnected) return false;
            try { _acs.SetOutputPort(portNumber, data); return true; } // SetOutputPort 接受 byte
            catch (Exception ex) { Trace.TraceError($"寫入 DO Port {portNumber} 失敗: {ex.Message}"); return false; }
        }

        public bool WriteDigitalOutputPortRange(int startPort, int portCount, byte[] data)
        {
            // 類似 ReadDigitalInputPortRange，如果 API 只支援一次一個埠
            if (!_isConnected || data == null || data.Length < portCount) return false;
            try
            {
                for (int i = 0; i < portCount; i++)
                {
                    _acs.SetOutputPort(startPort + i, data[i]);
                }
                return true;
            }
            catch (Exception ex) { Trace.TraceError($"寫入 DO Port Range 失敗: {ex.Message}"); return false; }
        }

        public bool WriteDigitalOutputBit(int portNumber, int bitNumber, bool bitState)
        {
            if (!_isConnected) return false;
            try { _acs.SetOutput(portNumber, bitNumber, bitState ? 1 : 0); return true; }
            catch (Exception ex) { Trace.TraceError($"寫入 DO Port {portNumber} Bit {bitNumber} 失敗: {ex.Message}"); return false; }
        }


        public bool ReadDigitalOutputPort(int portNumber, out byte data)
        {
            data = 0;
            if (!_isConnected) return false;
            try { data = (byte)_acs.GetOutputPort(portNumber); return true; }
            catch (Exception ex) { Trace.TraceError($"讀取 DO Port {portNumber} 失敗: {ex.Message}"); return false; }
        }

        public bool ReadDigitalOutputBit(int portNumber, int bitNumber, out bool bitState)
        {
            bitState = false;
            if (!_isConnected) return false;
            try
            {
                int bitVal = _acs.GetOutput(portNumber, bitNumber); // GetOutput(port, bit) 讀取單個 bit
                bitState = (bitVal != 0);
                return true;
            }
            catch (Exception ex) { Trace.TraceError($"讀取 DO Port {portNumber} Bit {bitNumber} 失敗: {ex.Message}"); return false; }
        }

        public bool StartDigitalInputSnap()
        {
            if (!_isConnected) return false;
            try { _acs.EnableEvent(Interrupts.ACSC_INTR_INPUT); /* Form1.cs 中是 EnableEvent(Interrupts.ACSC_INTR_PHYSICAL_MOTION_END) */ return true; } // 這可能需要更精確的對應
                                                                                                                                                       // _acs.SnapStart() 這樣的 API 可能更直接，如果有的話
                                                                                                                                                       // Form1.cs 使用 _ACS.EnableEvent(Interrupts.ACSC_INTR_PHYSICAL_MOTION_END);
                                                                                                                                                       // 和 _ACS.EnableEvent(Interrupts.ACSC_INTR_PROGRAM_END);
                                                                                                                                                       // 對於 DI 中斷，SDK 可能有不同的啟用方式或事件類型。
                                                                                                                                                       // 如果是指 Form1.cs 中的 btnEventMotionEnd_Click，它啟用的是物理運動結束事件。
                                                                                                                                                       // 如果您指的是DI中斷，可能需要像這樣：
                                                                                                                                                       // _acs.EnableEvent(Interrupts.ACSC_INTR_INPUT); // 假設這是 DI 中斷的枚舉值
                                                                                                                                                       // 並確保已註冊 DI 中斷的回呼 (例如 _acs.INPUT += OnAcsInputChanged;)
            catch (Exception ex) { Trace.TraceError($"啟動 DI Snap 失敗: {ex.Message}"); return false; }
            return true; // 暫時返回 true，具體實現依賴 SDK
        }

        public bool StopDigitalInputSnap()
        {
            if (!_isConnected) return false;
            try { _acs.DisableEvent(Interrupts.ACSC_INTR_INPUT); return true; }
            catch (Exception ex) { Trace.TraceError($"停止 DI Snap 失敗: {ex.Message}"); return false; }
        }


        // --- ACSPL+ Command Transaction ---
        public string ExecuteTransaction(string command)
        {
            if (!_isConnected) return "?Communication Error: Not Connected";
            try
            {
                return _acs.Transaction(command.Trim());
            }
            catch (ACSException acsEx) // 捕捉 ACS 特有的例外
            {
                return $"?{acsEx.ErrorCode}: {acsEx.Message}";
            }
            catch (Exception ex)
            {
                Trace.TraceError($"執行 Transaction '{command}' 失敗: {ex.Message}");
                return $"?Error: {ex.Message}";
            }
        }

        // --- Event Handling from ACS SDK ---
        private void OnAcsPhysicalMotionEnd(AxisMasks axisMask)
        {
            PhysicalMotionEnded?.Invoke(axisMask);
        }

        private void OnAcsProgramEnd(BufferMasks bufferMask)
        {
            BufferProgramEnded?.Invoke(bufferMask);
        }

        public void EnableControllerEvent(Interrupts interruptMask)
        {
            if (!_isConnected) return;
            try
            {
                _acs.EnableEvent(interruptMask);
            }
            catch (Exception ex)
            {
                Trace.TraceError($"啟用控制器事件 {interruptMask} 失敗: {ex.Message}");
            }
        }

        public double GetDBufferIndex()
        {
            return _isConnected ? _acs.GetDBufferIndex() : -1;
        }

        public void WriteVariable(string varName, object varObject, int NBuf)
        {
            if (!_isConnected) return;
            try
            {
                _acs.WriteVariable(varObject, varName, (ProgramBuffer)NBuf);
            }
            catch (Exception ex)
            {
                Trace.TraceError($"寫入變數 {varName} 失敗: {ex.Message}");
            }
        }

        public void WriteRunBuffer(string BufferText, int NBuf)
        {
            if (!_isConnected) return;
            try
            {
                ProgramBuffer buffer = (ProgramBuffer)NBuf;

                _acs.ClearBuffer(buffer, 0, 200);
                Debug.WriteLine("Clear Buffer: Done");

                _acs.AppendBuffer(buffer, BufferText);
                Debug.WriteLine("Append Buffer: Done");

                _acs.CompileBuffer(buffer);
                Debug.WriteLine("Compile Buffer: Done");

                _acs.RunBuffer(buffer, null);
                Debug.WriteLine("Run Buffer: Done");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("WriteRunBuffer Exception: " + ex.Message);
            }
        }

        public void Command(string outBuf)
        {
            if (!_isConnected) return;
            try
            {
                _acs.Command(outBuf);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Command Exception: " + ex.Message);
            }
        }

        public void CommandAsync(string outBuf)
        {
            if (!_isConnected) return;
            try
            {
                _acs.CommandAsync(outBuf);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("CommandAsync Exception: " + ex.Message);
            }
        }

        // IDisposable Implementation
        private bool disposedValue = false;
        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    HaltAllSystemAxes();
                    //UnregisterPegEvents();
                    // 釋放受控資源
                    _acs.PHYSICALMOTIONEND -= OnAcsPhysicalMotionEnd;
                    _acs.PROGRAMEND -= OnAcsProgramEnd;
                    CloseConnection(); // 確保連線被關閉
                    //_acs.Dispose(); // 如果 ACS.Api 實現了 IDisposable
                }
                disposedValue = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        #endregion

    }
}
