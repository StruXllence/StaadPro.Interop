using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies a native unit category for the active STAAD.Pro view.</summary>
    public enum QuantityType
    {
        /// <summary>The native no-unit quantity code.</summary>
        [Description("No Unit")]
        NoUnit = -1,

        /// <summary>Model dimensions.</summary>
        [Description("Dimension")]
        Dimension = 0,

        /// <summary>Translational displacement.</summary>
        [Description("Displacement")]
        Displacement = 1,

        /// <summary>Cross-section dimensions.</summary>
        [Description("Section Dimension")]
        SectionDimension = 2,

        /// <summary>Cross-section area.</summary>
        [Description("Section Area")]
        SectionArea = 3,

        /// <summary>Section moment of inertia.</summary>
        [Description("Inertia")]
        Inertia = 4,

        /// <summary>Force.</summary>
        [Description("Force")]
        Force = 5,

        /// <summary>Moment.</summary>
        [Description("Moment")]
        Moment = 6,

        /// <summary>Force per unit length.</summary>
        [Description("Distributed Force")]
        DistributedForce = 7,

        /// <summary>Moment per unit length.</summary>
        [Description("Distributed Moment")]
        DistributedMoment = 8,

        /// <summary>Density.</summary>
        [Description("Density")]
        Density = 9,

        /// <summary>Acceleration.</summary>
        [Description("Acceleration")]
        Acceleration = 10,

        /// <summary>Translational spring stiffness.</summary>
        [Description("Spring")]
        Spring = 11,

        /// <summary>Rotational spring stiffness.</summary>
        [Description("Rotational Spring")]
        RotationalSpring = 12,

        /// <summary>Material modulus.</summary>
        [Description("Material Modulus")]
        MaterialModulus = 13,

        /// <summary>Stress.</summary>
        [Description("Stress")]
        Stress = 14,

        /// <summary>Coefficient of thermal expansion.</summary>
        [Description("Alpha (Thermal Expansion)")]
        Alpha = 15,

        /// <summary>Temperature.</summary>
        [Description("Temperature")]
        Temperature = 16,

        /// <summary>Mass.</summary>
        [Description("Mass")]
        Mass = 17,

        /// <summary>Cross-section modulus.</summary>
        [Description("Section Modulus")]
        SectionModulus = 18,

        /// <summary>Angular displacement.</summary>
        [Description("Rotational Displacement")]
        RotationalDisplacement = 19,

        /// <summary>Subgrade reaction modulus.</summary>
        [Description("Subgrade Modulus")]
        SubgradeModulus = 20,
    }
}
