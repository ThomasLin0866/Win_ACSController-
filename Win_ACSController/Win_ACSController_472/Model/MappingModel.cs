using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using Win_ACSController_472.Interface;

namespace Win_ACSController_472.Model
{
    public class MappingModel
    {
        private readonly IMessenger _messenger;

        public MappingModel(IAcsControllerService acsControllerService, IMessenger messenger)
        {
            _acsControllerService = acsControllerService;
            _messenger = messenger;
        }

        public void InitialRefferencePointArray(double startX, double startY, double pitchX, double pitchY, int countX, int countY)
        {
            _Ref_1D_X_PointArray.Clear();
            _Ref_1D_Y_PointArray.Clear();
            _Delta_X_Array.Clear();
            _Delta_Y_Array.Clear();
            _StartX = startX;
            _StartY = startY;
            _PitchX = pitchX;
            _PitchY = pitchY;
            _CountX = countX;
            _CountY = countY;
            for (int r = 0; r < CountY; r++)
            {
                for (int c = 0; c < CountX; c++)
                {
                    _Ref_1D_X_PointArray.Add(StartX + c * PitchX);
                    _Ref_1D_Y_PointArray.Add(StartY + r * PitchY);
                    _Delta_X_Array.Add(0);
                    _Delta_Y_Array.Add(0);
                }
            }
        }

        public bool SetRefAndRealPointArray(string filePath, bool hasTitle, int countX, int countY, out string errorMessage)
        {
            bool rtn = true;
            errorMessage = string.Empty;
            _Ref_X_PointArray.Clear();
            _Ref_Y_PointArray.Clear();
            _Real_X_PointArray.Clear();
            _Real_Y_PointArray.Clear();
            _CountX = countX;
            _CountY = countY;
            try
            {
                var lines = System.IO.File.ReadAllLines(filePath);
                if (hasTitle && lines.Length > 0)
                {
                    lines = lines.Skip(1).ToArray();
                }
                foreach (var line in lines)
                {
                    var parts = line.Split('\t');
                    if (parts.Length >= 4 &&
                        double.TryParse(parts[0], out double refX) &&
                        double.TryParse(parts[1], out double refY) &&
                        double.TryParse(parts[2], out double realX) &&
                        double.TryParse(parts[3], out double realY))
                    {
                        _Ref_X_PointArray.Add(Math.Round(refX, 6));
                        _Ref_Y_PointArray.Add(Math.Round(refY, 6));
                        _Real_X_PointArray.Add(Math.Round(realX, 6));
                        _Real_Y_PointArray.Add(Math.Round(realY, 6));
                    }
                }

                int total = _CountX * _CountY;
                if (_Real_X_PointArray.Count != total || _Real_Y_PointArray.Count != total ||
                    _Ref_X_PointArray.Count  != total || _Ref_Y_PointArray.Count  != total)
                {
                    errorMessage = $"資料數量不匹配";
                    rtn = false;
                }
            }
            catch (Exception ex)
            {
                errorMessage = $"SetRealPointArray Exception:{ex.Message}";
                rtn = false;
            }
            return rtn;
        }

        public bool CalculateDeltaPointArray(out string errorMessage)
        {
            bool rtn = true;
            errorMessage = string.Empty;
            try
            {
                if (_Real_X_PointArray.Count == _Ref_X_PointArray.Count &&
                    _Real_Y_PointArray.Count == _Ref_Y_PointArray.Count)
                {
                    _Delta_X_Array = _Real_X_PointArray.Zip(_Ref_X_PointArray, (real, reference) => Math.Round(real - reference, 6)).ToList();
                    _Delta_Y_Array = _Real_Y_PointArray.Zip(_Ref_Y_PointArray, (real, reference) => Math.Round(real - reference, 6)).ToList();
                }
                else
                {
                    errorMessage = $"資料數量不匹配";
                    rtn = false;
                }
            }
            catch (Exception ex)
            {
                errorMessage = $"CalculateDeltaPointArray Exception:{ex.Message}";
                rtn = false;
            }
            return rtn;
        }

        public bool WriteMapZoneToACS(out string errorMessage)
        {
            bool rtn = true;
            errorMessage = string.Empty;
            try
            {
                int dBufferIndex = (int)_acsControllerService.GetDBufferIndex();
                if (dBufferIndex >= 0)
                {
                    _acsControllerService.WriteVariable("MAPZONE0_CORRECTIONTABLE_SPC", _Delta_X_Array.ToArray(), dBufferIndex);
                    _acsControllerService.WriteVariable("MAPZONE1_CORRECTIONTABLE_SPC", _Delta_Y_Array.ToArray(), dBufferIndex);
                    _acsControllerService.WriteVariable("MAPZONE0_REFAX0_POSES_SPC", _Ref_1D_X_PointArray.ToArray(), dBufferIndex);
                    _acsControllerService.WriteVariable("MAPZONE0_REFAX1_POSES_SPC", _Ref_1D_Y_PointArray.ToArray(), dBufferIndex);
                    _acsControllerService.WriteVariable("MAPZONE1_REFAX0_POSES_SPC", _Ref_1D_X_PointArray.ToArray(), dBufferIndex);
                    _acsControllerService.WriteVariable("MAPZONE1_REFAX1_POSES_SPC", _Ref_1D_Y_PointArray.ToArray(), dBufferIndex);
                }
            }
            catch (Exception ex)
            {
                errorMessage = $"WriteMapZoneToACS Exception:{ex.Message}";
                rtn = false;
            }
            return rtn;
        }

        #region Fields

        private readonly IAcsControllerService _acsControllerService = null;

        private List<double> _Ref_1D_X_PointArray = new List<double>();
        private List<double> _Ref_1D_Y_PointArray = new List<double>();
        private List<double> _Ref_X_PointArray = new List<double>();
        private List<double> _Ref_Y_PointArray = new List<double>();
        private List<double> _Real_X_PointArray = new List<double>();
        private List<double> _Real_Y_PointArray = new List<double>();
        private List<double> _Delta_X_Array = new List<double>();
        private List<double> _Delta_Y_Array = new List<double>();

        private double _StartX = 0;
        private double _StartY = 0;
        private double _PitchX = 0;
        private double _PitchY = 0;
        private int _CountX = 0;
        private int _CountY = 0;

        #endregion

        #region Properties

        public List<double> Ref_1D_X_PointArray { get => _Ref_1D_X_PointArray; }
        public List<double> Ref_1D_Y_PointArray { get => _Ref_1D_Y_PointArray; }
        public List<double> Ref_X_PointArray { get => _Ref_X_PointArray; }
        public List<double> Ref_Y_PointArray { get => _Ref_Y_PointArray; }
        public List<double> Real_X_PointArray { get => _Real_X_PointArray; }
        public List<double> Real_Y_PointArray { get => _Real_Y_PointArray; }
        public List<double> Delta_X_Array { get => _Delta_X_Array; }
        public List<double> Delta_Y_Array { get => _Delta_Y_Array; }
        public double StartX { get => _StartX; }
        public double StartY { get => _StartY; }
        public double PitchX { get => _PitchX; }
        public double PitchY { get => _PitchY; }
        public int CountX { get => _CountX; }
        public int CountY { get => _CountY; }

        #endregion
    }
}
