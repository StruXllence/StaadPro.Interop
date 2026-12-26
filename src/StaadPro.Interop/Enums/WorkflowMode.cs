using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies workflows that can be requested from the STAAD.Pro workflow panel.</summary>
    public enum WorkflowMode
    {
        /// <summary>Pre-processor or analytical modeling.</summary>
        [Description("Pre-processor or Modeling")]
        PreProcessorOrModeling = 0,

        /// <summary>Physical modeling.</summary>
        [Description("Physical Modeling")]
        PhysicalModeling = 1,

        /// <summary>Building planner.</summary>
        [Description("Building Planner")]
        BuildingPlanner = 2,

        /// <summary>Piping.</summary>
        [Description("Piping")]
        Piping = 3,

        /// <summary>Post-processing for analysis results.</summary>
        [Description("Post Processing")]
        PostProcessing = 5,

        /// <summary>Foundation design.</summary>
        [Description("Foundation Design")]
        FoundationDesign = 6,

        /// <summary>Connection design.</summary>
        [Description("Connection Design")]
        ConnectionDesign = 7,

        /// <summary>Advanced concrete design.</summary>
        [Description("Advanced Concrete Design")]
        AdvancedConcreteDesign = 9,

        /// <summary>Advanced slab design.</summary>
        [Description("Advanced Slab Design")]
        AdvancedSlabDesign = 10,

        /// <summary>Earthquake workflow.</summary>
        [Description("Earthquake")]
        Earthquake = 11,

        /// <summary>Steel Auto Drafter.</summary>
        [Description("Steel Auto Drafter")]
        SteelAutoDrafter = 12,

        /// <summary>Chinese steel design.</summary>
        [Description("Chinese Steel Design")]
        ChineseSteelDesign = 13
    }
}
