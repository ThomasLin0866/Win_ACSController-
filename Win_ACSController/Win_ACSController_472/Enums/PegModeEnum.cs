namespace Win_ACSController_472.Enums
{
    /// <summary>
    /// PEG 的基本模式（挑兩個最常用、對應 ACS 的 PegIncNT / PegRandomNT）
    /// </summary>
    public enum PegMode
    {
        /// <summary>
        /// 增量式：firstPoint、interval、lastPoint（對應 PegIncNT）
        /// </summary>
        Incremental,

        /// <summary>
        /// 點陣列式：使用一個點位陣列（對應 PegRandomNT，模式=索引）
        /// </summary>
        PointArray
    }
}
