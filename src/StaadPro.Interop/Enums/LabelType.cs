using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies a label category on a STAAD.Pro structure diagram.</summary>
    public enum LabelType
    {
        /// <summary>Identifies analytical node numbers.</summary>
        [Description("Node Number")]
        NodeNumber = 0,
        /// <summary>Identifies analytical member numbers.</summary>
        [Description("Member Number")]
        MemberNumber = 1,
        /// <summary>Identifies member property reference labels.</summary>
        [Description("Member Property Reference")]
        MemberPropertyReference = 2,
        /// <summary>Identifies material property reference labels.</summary>
        [Description("Material Property Reference")]
        MaterialPropertyReference = 3,
        /// <summary>Identifies support labels.</summary>
        [Description("Support")]
        Support = 4,
        /// <summary>Identifies member release labels.</summary>
        [Description("Member Release")]
        MemberRelease = 5,
        /// <summary>Identifies member orientation labels.</summary>
        [Description("Member Orientation")]
        MemberOrientation = 6,
        /// <summary>Identifies member section labels.</summary>
        [Description("Member Section")]
        MemberSection = 7,
        /// <summary>Identifies load value labels.</summary>
        [Description("Load Value")]
        LoadValue = 8,
        /// <summary>Identifies axis labels.</summary>
        [Description("Axes")]
        Axes = 9,
        /// <summary>Identifies node position labels.</summary>
        [Description("Node Position")]
        NodePosition = 10,
        /// <summary>Identifies member specification labels.</summary>
        [Description("Member Specification")]
        MemberSpecification = 11,
        /// <summary>Identifies labels for member ends.</summary>
        [Description("Member Ends")]
        MemberEnds = 12,
        /// <summary>Identifies plate element numbers.</summary>
        [Description("Plate Element Number")]
        PlateElementNumber = 13,
        /// <summary>Identifies plate element orientation labels.</summary>
        [Description("Plate Element Orientation")]
        PlateElementOrientation = 14,
        /// <summary>Identifies solid element numbers.</summary>
        [Description("Solid Element Number")]
        SolidElementNumber = 15,
        /// <summary>Identifies dimension labels.</summary>
        [Description("Dimension")]
        Dimension = 16,
        /// <summary>Identifies floor load labels.</summary>
        [Description("Floor Load")]
        FloorLoad = 17,
        /// <summary>Identifies floor load distribution diagram labels.</summary>
        [Description("Floor Load Distribution Diagram")]
        FloorLoadDistributionDiagram = 18,
        /// <summary>Identifies wind load labels.</summary>
        [Description("Wind Load")]
        WindLoad = 19,
        /// <summary>Identifies wind load influence area diagram labels.</summary>
        [Description("Wind Load Influence Area Diagram")]
        WindLoadInfluenceAreaDiagram = 20,
        /// <summary>Identifies diagram information labels.</summary>
        [Description("Diagram Info")]
        DiagramInfo = 21
    }
}
