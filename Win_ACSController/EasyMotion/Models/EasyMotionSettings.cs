using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Win_ACSController_472.Model;

namespace EasyMotion.Models
{
    public class EasyMotionSettings
    {
        public string IP { get; set; } = "10.0.0.100";
        public int Port { get; set; } = 701;

        [JsonConverter(typeof(StringEnumConverter))]
        public MotionTypeEnum SelectedMotionType { get; set; } = MotionTypeEnum.Step;

        public double Step01 { get; set; } = 10.0;
        public double Step23 { get; set; } = 1.0;
        public double Vel01 { get; set; } = 10.0;
        public double Vel23 { get; set; } = 1.0;

        public double AbsPos1_0 { get; set; } = 0.0;
        public double AbsPos1_1 { get; set; } = 0.0;
        public double AbsPos1_2 { get; set; } = 0.0;
        public double AbsPos1_3 { get; set; } = 0.0;
        public double AbsPos2_0 { get; set; } = 0.0;
        public double AbsPos2_1 { get; set; } = 0.0;
        public double AbsPos2_2 { get; set; } = 0.0;
        public double AbsPos2_3 { get; set; } = 0.0;

        public double RelatePos1_0 { get; set; } = 0.0;
        public double RelatePos1_1 { get; set; } = 0.0;
        public double RelatePos1_2 { get; set; } = 0.0;
        public double RelatePos1_3 { get; set; } = 0.0;
        public double RelatePos2_0 { get; set; } = 0.0;
        public double RelatePos2_1 { get; set; } = 0.0;
        public double RelatePos2_2 { get; set; } = 0.0;
        public double RelatePos2_3 { get; set; } = 0.0;

        public List<AxisSettingConfig> AxisSettings { get; set; } = new List<AxisSettingConfig>();
    }

    public class AxisSettingConfig
    {
        public int Index { get; set; }
        public int AxisNo { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsReverse { get; set; }
    }
}