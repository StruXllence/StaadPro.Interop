using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Selects the annotation shown for support reactions.</summary>
    public enum ReactionAnnotationType
    {
        /// <summary>Displays the X reaction component.</summary>
        [Description("X Reaction")]
        XReaction = 1,
        /// <summary>Displays the Y reaction component.</summary>
        [Description("Y Reaction")]
        YReaction = 2,
        /// <summary>Displays the Z reaction component.</summary>
        [Description("Z Reaction")]
        ZReaction = 3,
        /// <summary>Selects the X Rotation annotation in the reaction view.</summary>
        [Description("X Rotation")]
        XRotation = 4,
        /// <summary>Selects the Y Rotation annotation in the reaction view.</summary>
        [Description("Y Rotation")]
        YRotation = 5,
        /// <summary>Selects the Z Rotation annotation in the reaction view.</summary>
        [Description("Z Rotation")]
        ZRotation = 6,
        /// <summary>Selects the reaction value-only annotation.</summary>
        [Description("Reaction Value Only")]
        ReactionValueOnly = 7,
    }
}
