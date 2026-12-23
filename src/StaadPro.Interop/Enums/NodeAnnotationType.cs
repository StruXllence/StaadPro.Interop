using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Selects the displacement value shown on analytical node annotations.</summary>
    public enum NodeAnnotationType
    {
        /// <summary>Displays the X displacement component.</summary>
        [Description("X Displacement")]
        XDisplacement = 1,
        /// <summary>Displays the Y displacement component.</summary>
        [Description("Y Displacement")]
        YDisplacement = 2,
        /// <summary>Displays the Z displacement component.</summary>
        [Description("Z Displacement")]
        ZDisplacement = 3,
        /// <summary>Displays the resultant displacement magnitude.</summary>
        [Description("Resultant Displacement")]
        ResultantDisplacement = 4,
    }
}
