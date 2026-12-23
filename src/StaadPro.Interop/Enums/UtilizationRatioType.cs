using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies the utilization ratio display used for design results.</summary>
    public enum UtilizationRatioType
    {
        /// <summary>Suppresses utilization ratios in the design results display.</summary>
        [Description("None")]
        None = 0,
        /// <summary>Shows the calculated utilization ratio.</summary>
        [Description("Actual Ratio")]
        ActualRatio = 1,
        /// <summary>Shows STAAD.Pro’s normalized utilization ratio.</summary>
        [Description("Normalized Ratio")]
        NormalizedRatio = 2
    }
}
