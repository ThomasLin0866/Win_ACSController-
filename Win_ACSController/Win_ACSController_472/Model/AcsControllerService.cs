using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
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
            //_acs.PHYSICALMOTIONEND += OnAcsPhysicalMotionEnd;
            _acs.PROGRAMEND += OnAcsProgramEnd;
            //_acs.PROGRAMEND_EXT += OnAcsProgramEnd_EXT;
            _acs.PEG += OnAcsPeg;
            _acs.SYSTEMERROR += OnAcsSystemError;
            _acs.INPUT += OnAcsInputChanged;
            _acs.ACSPLPROGRAM += OnACSPLPROGRAM; ;
            //_acs.ACSPLPROGRAMEX += OnACSPLPROGRAMEX;
            //_acs.ACSPLPROGRAMEX_EXT += OnACSPLPROGRAMEX_EXT;
            //_acs.ACSPLPROGRAM_EXT += OnACSPLPROGRAM_EXT;
            //_acs.MOTIONSTART += OnAcsMotionStart;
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

        private int MaxAxes = 8;
        private bool[] _IsMovingList = null;
        private bool[] _IsInPosList = null;
        private bool[] _IsAccList = null;
        private bool[] _IsEnableList = null;

        private int _AxisNoMinIndex = 0;
        private int _AxisNoMaxIndex = 64;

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
                        _messenger?.Send($"ACS錯誤({errorCode}): {errorMsg}");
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

        private CancellationTokenSource _scannerCts;

        private void InitializeScanner()
        {
            _scannerCts?.Cancel();
            _scannerCts = new CancellationTokenSource();
            var token = _scannerCts.Token;

            Task.Run(async () =>
            {
                while (_isConnected && !token.IsCancellationRequested)
                {
                    try
                    {
                        await ScanStatusAsync();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"掃描失敗: {ex.Message}");
                    }
                    await Task.Delay(12, token);
                }
            }, token);
        }

        private async Task ScanStatusAsync()
        {
            if (!_isConnected) return;

            try
            {
                // 定義要監控的軸範圍 (例如 0 到 5)
                int start = _AxisNoMinIndex;
                int end = _AxisNoMaxIndex;

                // --- 核心優化：批量抓取所有必要的變數 ---
                // 一次通訊拿回 MST, FPOS, RPOS, PE, FVEL, FAULT
                var result = await Task.Run(() =>
                {
                    if (!_isConnected) return null;
                    var mstArray = (int[])_acs.ReadVariableAsVector("MST", ProgramBuffer.ACSC_NONE, start, end);
                    var fposArray = (double[])_acs.ReadVariableAsVector("FPOS", ProgramBuffer.ACSC_NONE, start, end);
                    var rposArray = (double[])_acs.ReadVariableAsVector("RPOS", ProgramBuffer.ACSC_NONE, start, end);
                    var peArray = (double[])_acs.ReadVariableAsVector("PE", ProgramBuffer.ACSC_NONE, start, end);
                    var fvelArray = (double[])_acs.ReadVariableAsVector("FVEL", ProgramBuffer.ACSC_NONE, start, end);
                    var faultArray = (int[])_acs.ReadVariableAsVector("FAULT", ProgramBuffer.ACSC_NONE, start, end);
                    var flagArray = (int[])_acs.ReadVariableAsVector("MFLAGS", ProgramBuffer.ACSC_NONE, start, end);
                    var accArray = (double[])_acs.ReadVariableAsVector("ACC", ProgramBuffer.ACSC_NONE, start, end);
                    var decArray = (double[])_acs.ReadVariableAsVector("DEC", ProgramBuffer.ACSC_NONE, start, end);
                    var kdecArray = (double[])_acs.ReadVariableAsVector("KDEC", ProgramBuffer.ACSC_NONE, start, end);
                    var jerkArray = (double[])_acs.ReadVariableAsVector("JERK", ProgramBuffer.ACSC_NONE, start, end);

                    return new { mstArray, fposArray, rposArray, peArray, fvelArray, faultArray, flagArray, accArray, decArray, kdecArray, jerkArray };
                });

                if (result == null) return;
                // --- 將數據塞入快取 (根據您提供的 bit 邏輯) ---
                for (int i = start; i <= end; i++)
                {
                    Axis axis = (Axis)i;
                    int mst = result.mstArray[i];
                    int fault = result.faultArray[i];
                    int flag = result.flagArray[i];

                    var data = new AxisData
                    {
                        AxisNo = axis,
                        // 參考您提供的 bit 定義
                        MotorStatus = mst,
                        IsEnable = IsBitSet(mst, 0),
                        IsInPosition = IsBitSet(mst, 4),
                        IsMoving = IsBitSet(mst, 5),
                        IsAccelerating = IsBitSet(mst, 6),

                        ReferencePosition = result.rposArray[i],
                        FeedbackPosition = result.fposArray[i],
                        PositionError = result.peArray[i],
                        ActualVelocity = result.fvelArray[i],
                        Acceleration = result.accArray[i],
                        Deceleration = result.decArray[i],
                        Kill_Deceleration = result.kdecArray[i],
                        Jerk = result.jerkArray[i],

                        // 參考您提供的 FAULT bit 定義
                        FaultStatus = fault,
                        RightLimit = IsBitSet(fault, 0),
                        LeftLimit = IsBitSet(fault, 1),
                        SoftwareRightLimit = IsBitSet(fault, 5),
                        SoftwareLeftLimit = IsBitSet(fault, 6),

                        FlagStatus = flag,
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
                    var tryGetValue = _axisStatusCache.TryGetValue(axis, out var oldData);
                    var axisDataEuals = AxisDataEquals(oldData, data);

                    if (!tryGetValue || !axisDataEuals)
                    {
                        _messenger?.Send($"Axis [{axis}] Data Changed");
                        _axisStatusCache[axis] = data;
                        AxisStatusChanged?.Invoke(axis, data);
                    }

                    // 同時更新您之前的 bool[] 陣列 (如果其他地方有用到)
                    if (_IsMovingList != null) _IsMovingList[i] = data.IsMoving;
                    if (_IsInPosList != null) _IsInPosList[i] = data.IsInPosition;
                    if (_IsAccList != null) _IsAccList[i] = data.IsAccelerating;
                    if (_IsEnableList != null) _IsEnableList[i] = data.IsEnable;
                }
            }
            catch
            {
                _messenger?.Send("ScanStatusAsync 通訊失敗，請檢查連線狀態。");
            }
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

        public void EnsureEventsEnabled()
        {
            if (!_isConnected || _acs == null) return;

            try
            {
                // ----------------------------
                // 一般版（非 EXT）事件：設遮罩 + 啟用
                // ----------------------------
                //_acs.SetCallbackMask(Interrupts.ACSC_INTR_LOGICAL_MOTION_END, (ulong)AxisMasks.ACSC_ALL);
                //_acs.SetCallbackMask(Interrupts.ACSC_INTR_PHYSICAL_MOTION_END, (ulong)AxisMasks.ACSC_ALL);
                //_acs.SetCallbackMask(Interrupts.ACSC_INTR_MOTION_START, (ulong)AxisMasks.ACSC_ALL);

                // 依需求開啟 PROGRAM_END / INPUT
                _acs.SetCallbackMask(Interrupts.ACSC_INTR_PROGRAM_END, (ulong)BufferMasks.ACSC_ALL);
                _acs.SetCallbackMask(Interrupts.ACSC_INTR_INPUT, 0xFFFFFFFF); // 覆蓋全部可用 DI 位（視你的 I/O 數量可調整）

                //_acs.EnableEvent(Interrupts.ACSC_INTR_LOGICAL_MOTION_END);
                //_acs.EnableEvent(Interrupts.ACSC_INTR_PHYSICAL_MOTION_END);
                //_acs.EnableEvent(Interrupts.ACSC_INTR_MOTION_START);
                _acs.EnableEvent(Interrupts.ACSC_INTR_PROGRAM_END);
                _acs.EnableEvent(Interrupts.ACSC_INTR_INPUT);

                // ----------------------------
                // 除錯輸出（讀回一般版遮罩）
                // ----------------------------
                //var logMask = _acs.GetCallbackMask(Interrupts.ACSC_INTR_LOGICAL_MOTION_END);
                //var phyMask = _acs.GetCallbackMask(Interrupts.ACSC_INTR_PHYSICAL_MOTION_END);
                //var stMask = _acs.GetCallbackMask(Interrupts.ACSC_INTR_MOTION_START);
                var prgMask = _acs.GetCallbackMask(Interrupts.ACSC_INTR_PROGRAM_END);
                var inMask = _acs.GetCallbackMask(Interrupts.ACSC_INTR_INPUT);

                Debug.WriteLine($"[EnsureEventsEnabled] PROGRAM=0x{prgMask:X} INPUT=0x{inMask:X}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"EnsureEventsEnabled Exception: {ex.Message}\r\n{ex.StackTrace}");
                _messenger?.Send($"EnsureEventsEnabled Exception: {ex.Message}");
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
            get => _IsTCP;
            set => _IsTCP = value;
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
            EnsureEventsEnabled();
            // 獲取軸總數並準備 _allAxesList
            //int totalAxes = GetTotalAxes();
            InitializeAcsController(_AxisNoMinIndex, _AxisNoMaxIndex);
            _allAxesList = new Axis[MaxAxes + 1];
            for (int i = 0; i < MaxAxes; i++)
            {
                _allAxesList[i] = (Axis)i;
            }
            _allAxesList[MaxAxes] = Axis.ACSC_NONE;
            StartErrorPolling();
            InitializeScanner();

            //RegisterPegEvents();
            //EnsurePegEventsEnabled();
            //StartStatusBackgroundLoop();
        }

        public void InitializeAcsController(int axisNoMin = 0, int axisNoMax = 63)
        {
            _AxisNoMinIndex = axisNoMin;
            _AxisNoMaxIndex = axisNoMax;
            MaxAxes = _AxisNoMaxIndex - _AxisNoMinIndex + 1;
            _IsMovingList = new bool[MaxAxes];
            _IsInPosList = new bool[MaxAxes];
            _IsAccList = new bool[MaxAxes];
            _IsEnableList = new bool[MaxAxes];
        }

        public void CloseConnection()
        {
            _scannerCts?.Cancel();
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

                foreach (var conn in connectionList)
                {
                    if (!string.Equals(currentAppName, (string)conn.Application, StringComparison.OrdinalIgnoreCase))
                    {
                        _acs.TerminateConnection(conn);
                        Trace.TraceInformation($"已終止 UMD 連線: {conn.Application}");
                    }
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
                return MaxAxes;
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
                return 10;
                string strTemp = _acs.Transaction("?SYSINFO(10)");
                return Convert.ToInt32(strTemp.Trim());
            }
            catch (Exception ex)
            {
                Trace.TraceError($"獲取總緩衝區數失敗: {ex.Message}");
                return -1;
            }
        }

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

        public void SetAxisAcceleration(Axis axis, double acceleration, bool immediate = true)
        {
            if (!_isConnected) return;
            if (immediate) _acs.SetAccelerationImm(axis, acceleration); else _acs.SetAcceleration(axis, acceleration);
        }

        public void SetAxisDeceleration(Axis axis, double deceleration, bool immediate = true)
        {
            if (!_isConnected) return;
            if (immediate) _acs.SetDecelerationImm(axis, deceleration); else _acs.SetDeceleration(axis, deceleration);
        }

        public void SetAxisKillDeceleration(Axis axis, double killDeceleration, bool immediate = true)
        {
            if (!_isConnected) return;
            if (immediate) _acs.SetKillDecelerationImm(axis, killDeceleration); else _acs.SetKillDeceleration(axis, killDeceleration);
        }

        public void SetAxisJerk(Axis axis, double jerk, bool immediate = true)
        {
            if (!_isConnected) return;
            if (immediate) _acs.SetJerkImm(axis, jerk); else _acs.SetJerk(axis, jerk);
        }

        public AxisData GetAxisStatus(Axis axis)
        {
            if (!_isConnected) return null;
            try
            {
                return _axisStatusCache[axis];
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
            return _isConnected && axis != Axis.ACSC_NONE && _axisStatusCache[axis].IsMoving;
        }

        public bool IsAccelerating(Axis axis)
        {
            return _isConnected && axis != Axis.ACSC_NONE && _axisStatusCache[axis].IsAccelerating;
        }

        public bool IsInPosition(Axis axis)
        {
            return _isConnected && axis != Axis.ACSC_NONE && _axisStatusCache[axis].IsInPosition;
        }

        public bool IsEnabled(Axis axis)
        {
            return _isConnected && axis != Axis.ACSC_NONE && _axisStatusCache[axis].IsEnable;
        }

        public double ActualVelocity(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return 0.0;
            return _axisStatusCache[axis].ActualVelocity;
        }

        public double Acceleration(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return 0.0;
            return _axisStatusCache[axis].Acceleration;
        }

        public double Deceleration(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return 0.0;
            return _axisStatusCache[axis].Deceleration;
        }

        public double KillDeceleration(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return 0.0;
            return _axisStatusCache[axis].Kill_Deceleration;
        }

        public double Jerk(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return 0.0;
            return _axisStatusCache[axis].Jerk;
        }

        public double ReferencePosition(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return 0.0;
            return _axisStatusCache[axis].ReferencePosition;
        }

        public double FeedbackPosition(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return 0.0;
            return _axisStatusCache[axis].FeedbackPosition;
        }

        public double PositionError(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return 0.0;
            return _axisStatusCache[axis].PositionError;
        }

        public int FaultStatus(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return -1;
            return _axisStatusCache[axis].FaultStatus;
        }

        public int MotorStatus(Axis axis)
        {
            if (!_isConnected || axis == Axis.ACSC_NONE) return -1;
            return _axisStatusCache[axis].MotorStatus;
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
        public void EnableAxis(Axis axis)
        {
            try
            {
                if (_isConnected && null != _acs && axis != Axis.ACSC_NONE)
                    _acs.Enable(axis); _messenger?.Send(new AxisEventData(axis, "EnableAxis"));
            }
            catch (Exception ex)
            {
                _messenger?.Send(new AxisEventData(axis, $"Enable Axis {axis} 失敗: {ex.Message}"));
            }
        }
        public void EnableAxes(Axis[] axes)
        {
            try
            {
                if (_isConnected && null != _acs)
                    _acs.EnableM(axes);
            }
            catch (Exception ex)
            {
                _messenger?.Send(new AxisEventData(null, $"EnableAxes 失敗: {ex.Message}"));
            }
        }
        public void DisableAxis(Axis axis)
        {
            try
            {
                if (_isConnected && null != _acs && axis != Axis.ACSC_NONE)
                    _acs.Disable(axis); _messenger?.Send(new AxisEventData(axis, "DisableAxis"));
            }
            catch (Exception ex)
            {
                _messenger?.Send(new AxisEventData(axis, $"DisableAxis Axis {axis} 失敗: {ex.Message}"));
            }
        }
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
                Debug.WriteLine($"MoveToPointAndWaitAsync OperationCanceledException");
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
                if (axes.Length >= 3 && targetPositions.Length >= 2)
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
                Debug.WriteLine($"MoveAxesToPointAndWaitAsync OperationCanceledException");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"MoveAxesToPointAndWaitAsync Exception: {ex.Message}");
                throw;
            }
        }

        public Task WaitAxesStopAsync(Axis[] axes, int timeoutMs, CancellationToken token, bool logical = false)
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
                            _acs.WaitLogicalMotionEnd(axis, remaining * 10);
                        else
                            _acs.WaitMotionEnd(axis, remaining * 10);

                        // 等待返回後再檢查一次取消（若外部已經觸發取消並且 HaltM 介入，這裡會拋 OCE）
                        token.ThrowIfCancellationRequested();
                    }
                }
                catch (OperationCanceledException)
                {
                    Debug.WriteLine($"WaitAxesStopAsync OperationCanceledException");
                }
                catch (TimeoutException)
                {
                    Debug.WriteLine($"WaitAxesStopAsync TimeoutException Take {sw.ElapsedMilliseconds} ");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"WaitAxesStopAsync Exception Take {sw.ElapsedMilliseconds} : {ex.Message}");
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
                    var fvel = ActualVelocity(ax);
                    var pe = PositionError(ax);

                    bool inpos = IsInPosition(ax);
                    bool notMoving = !IsMoving(ax);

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
            if (_isConnected && axis != Axis.ACSC_NONE)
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
        public void RunBufferProgram(ProgramBuffer buffer, string label = null)
        {
            if (_isConnected)
            {
                int errorCode;
                try
                {
                    _acs.RunBuffer(buffer, label);
                    errorCode = _acs.GetLastError();
                    Debug.WriteLine($"{errorCode}");
                    if (errorCode != 0)
                    {
                        Debug.WriteLine($"{_acs.GetErrorString(errorCode)}");
                    }
                }
                catch (Exception ex)
                {
                    Trace.TraceError($"執行 Buffer Program 失敗: {ex.Message}");
                    errorCode = _acs.GetLastError();
                    Debug.WriteLine($"{errorCode}");
                    if (errorCode != 0)
                    {
                        Debug.WriteLine($"{_acs.GetErrorString(errorCode)}");
                    }
                    _lastErrorMessage = ex.Message;
                }
            }
        }

        public void StopBufferProgram(ProgramBuffer buffer)
        {
            if (_isConnected)
            {
                try
                {
                    _acs.StopBuffer(buffer);
                }
                catch (Exception ex)
                {
                    Trace.TraceError($"停止 Buffer Program 失敗: {ex.Message}");
                    _lastErrorMessage = ex.Message;
                }
            }
        }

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
            Debug.WriteLine($"OnAcsPhysicalMotionEnd : {axisMask.ToString()}");
        }

        private void OnAcsProgramEnd(BufferMasks bufferMask)
        {
            BufferProgramEnded?.Invoke(bufferMask);
            var state = GetBufferProgramState((ProgramBuffer)bufferMask);
            //ProgramStates.ACSC_PST_COMPILED | ProgramStates.ACSC_PST_RUN
            Debug.WriteLine($"OnAcsProgramEnd : {bufferMask.ToString()} state:{state}");
        }

        private void OnAcsProgramEnd_EXT(BufferMasksStruct bufferData)
        {
            Debug.WriteLine($"OnAcsProgramEnd_EXT : {bufferData.ToString()}");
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

        private void OnAcsSystemError(ulong param)
        {
            Debug.WriteLine($"OnAcsSystemError Param: {param}");
        }

        private void OnAcsInputChanged(InputMasks axis)
        {
            Debug.WriteLine($"OnAcsInputChanged InputMasks: {axis}");
        }

        private void OnACSPLPROGRAM(BufferMasks bufferMasks)
        {
            Debug.WriteLine($"OnACSPLPROGRAM : {bufferMasks}");
        }

        private void OnACSPLPROGRAMEX(ulong value)
        {
            Debug.WriteLine($"OnACSPLPROGRAMEX : {value}");
        }

        private void OnACSPLPROGRAMEX_EXT(DefaultAxisMasksStruct defaultAxisMasksStruct)
        {
            Debug.WriteLine($"OnACSPLPROGRAMEX_EXT : {defaultAxisMasksStruct}");
        }

        private void OnACSPLPROGRAM_EXT(BufferMasksStruct bufferMasksStruct)
        {
            Debug.WriteLine($"OnACSPLPROGRAM_EXT : {bufferMasksStruct}");
        }

        private void OnAcsMotionStart(AxisMasks axisMasks)
        {
            Debug.WriteLine($"OnAcsMotionStart : {axisMasks}");
        }

        /*
            _acs.ACSPLPROGRAM += _acs_ACSPLPROGRAM;
            _acs.ACSPLPROGRAMEX += _acs_ACSPLPROGRAMEX;
            _acs.ACSPLPROGRAMEX_EXT += _acs_ACSPLPROGRAMEX_EXT;
            _acs.ACSPLPROGRAM_EXT += _acs_ACSPLPROGRAM_EXT;
            _acs.MOTIONSTART += OnAcsMotionStart;
         */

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

        private bool _disposed = false;
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    HaltAllSystemAxes();

                    #region Release Timer

                    if (_errorPollingTimer != null)
                    {
                        _errorPollingTimer.Stop();
                        _errorPollingTimer.Dispose();
                        _errorPollingTimer = null;
                    }

                    if (_scannerCts != null)
                    {
                        _scannerCts.Cancel();
                        _scannerCts.Dispose();
                        _scannerCts = null;
                    }

                    #endregion

                    #region Release Events

                    // 釋放事件
                    //UnregisterPegEvents();
                    // 釋放受控資源
                    //_acs.PHYSICALMOTIONEND -= OnAcsPhysicalMotionEnd;
                    _acs.PROGRAMEND -= OnAcsProgramEnd;
                    //_acs.PROGRAMEND_EXT += OnAcsProgramEnd_EXT;
                    _acs.PEG -= OnAcsPeg;
                    _acs.SYSTEMERROR -= OnAcsSystemError;
                    _acs.INPUT -= OnAcsInputChanged;
                    _acs.ACSPLPROGRAM -= OnACSPLPROGRAM; ;
                    //_acs.ACSPLPROGRAMEX += OnACSPLPROGRAMEX;
                    //_acs.ACSPLPROGRAMEX_EXT += OnACSPLPROGRAMEX_EXT;
                    //_acs.ACSPLPROGRAM_EXT += OnACSPLPROGRAM_EXT;
                    //_acs.MOTIONSTART += OnAcsMotionStart;

                    #endregion

                    CloseConnection(); // 確保連線被關閉
                    //_acs.Dispose(); // 如果 ACS.Api 實現了 IDisposable
                }
                _disposed = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        #endregion

        public event Action<Axis, AxisData> AxisStatusChanged;

        private void UpdateAxisStatus(Axis axis, AxisData newData)
        {
            if (!_axisStatusCache.TryGetValue(axis, out var oldData) || !AxisDataEquals(oldData, newData))
            {
                _axisStatusCache[axis] = newData;
                AxisStatusChanged?.Invoke(axis, newData);
            }
        }

        private bool AxisDataEquals(AxisData a, AxisData b)
        {
            return a.MotorStates == b.MotorStates &&
                   a.IsMoving == b.IsMoving &&
                   a.IsInPosition == b.IsInPosition &&
                   a.IsAccelerating == b.IsAccelerating &&
                   a.IsEnable == b.IsEnable &&
                   Math.Abs(a.ReferencePosition - b.ReferencePosition) < 0.0001 &&
                   Math.Abs(a.FeedbackPosition - b.FeedbackPosition) < 0.0001 &&
                   Math.Abs(a.ActualVelocity - b.ActualVelocity) < 0.0001 &&
                   Math.Abs(a.PositionError - b.PositionError) < 0.0001 &&
                   a.FaultStatus == b.FaultStatus;
        }
    }
}
