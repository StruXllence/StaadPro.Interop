using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies the visual mode returned by the OpenSTAAD interface mode query.</summary>
    public enum InterfaceMode
    {
        /// <summary>Pre-processor or analytical modeling mode.</summary>
        [Description("Pre-processor or Modeling")]
        Modeling = 0,

        /// <summary>Post-processing mode for reviewing analysis results.</summary>
        [Description("Post-processing")]
        PostProcessing = 1,

        /// <summary>Interactive design mode for STAAD.etc interoperability.</summary>
        [Description("Interactive Design for STAAD.etc Interoperability")]
        InteractiveDesign = 2,

        /// <summary>Piping mode.</summary>
        [Description("Piping")]
        Piping = 4,

        /// <summary>Bridge deck mode.</summary>
        [Description("BEAVA")]
        BEAVA = 5
    }
}
