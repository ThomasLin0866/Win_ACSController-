using ACS.SPiiPlusNET;
using System.Collections.Generic;

namespace Win_ACSController_472.Helpers
{
    public static class AxisMaskHelper
    {
        /// <summary>
        /// 解析 0..63 軸遮罩為軸清單。
        /// </summary>
        public static IReadOnlyList<Axis> ToAxes(AxisMasks mask, int maxAxes = 8)
        {
            var list = new List<Axis>(maxAxes);
            if (mask == AxisMasks.ACSC_NONE) return list;

            ulong raw = (ulong)mask;
            for (int i = 0; i < maxAxes && i < 64; i++)
            {
                if (((raw >> i) & 1UL) != 0)
                    list.Add((Axis)i);
            }
            return list;
        }

        /// <summary>
        /// 解析 PEG_EXT 的 AxisMasksStruct（僅處理 0..63；必要時延伸）。
        /// </summary>
        public static IReadOnlyList<Axis> ToAxes(AxisMasksStruct extMask, int maxAxes = 8)
            => ToAxes(extMask.AxisMasks0To63, maxAxes);

        /// <summary>
        /// 判斷遮罩是否包含特定軸。
        /// </summary>
        public static bool ContainsAxis(AxisMasks mask, Axis axis)
        {
            int bit = (int)axis;
            if (bit < 0 || bit >= 64) return false;
            return (((ulong)mask) & (1UL << bit)) != 0;
        }
    }
}