using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies the beam result diagram to annotate.</summary>
    public enum AnnotationType
    {
        /// <summary>Annotates axial force diagrams.</summary>
        [Description("Axial Forces")]
        AxialDiagram = 0,
        /// <summary>Annotates torsional moment diagrams.</summary>
        [Description("Torsional Moment")]
        TorsionDiagram = 1,
        /// <summary>Annotates bending moment diagrams.</summary>
        [Description("Bending Moment")]
        MomentDiagram = 2,
        /// <summary>Annotates shear force diagrams.</summary>
        [Description("Shear Force")]
        ShearDiagram = 3,
        /// <summary>Annotates beam stress diagrams.</summary>
        [Description("Beam Stresses")]
        StressDiagram = 4,
        /// <summary>Annotates displacement diagrams.</summary>
        [Description("Displacement")]
        DisplacementDiagram = 5
    }
}
