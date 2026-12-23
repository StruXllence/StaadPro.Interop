using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Selects the color representation for design results in the active view.</summary>
    public enum ColorMode
    {
        /// <summary>Uses the basic design result colors.</summary>
        [Description("Basic Colored")]
        BasicColored = 0,
        /// <summary>Uses the detailed design result colors.</summary>
        [Description("Detailed Colored")]
        DetailedColored = 1,
    }
}
