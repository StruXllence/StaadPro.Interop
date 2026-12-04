using System;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Classifies an ordinary global degree-of-freedom restraint.</summary>
    /// <remarks>These are managed categories. Their integral values do not represent OpenSTAAD status codes.</remarks>
    public enum SlotDofKind
    {
        /// <summary>The degree is fully restrained.</summary>
        Fixed = 0,

        /// <summary>The degree is free to move.</summary>
        Released = 1,

        /// <summary>The degree is elastically restrained with the supplied stiffness.</summary>
        Spring = 2
    }

    /// <summary>Represents one ordinary global degree of freedom in the open state of a slotted support.</summary>
    /// <remarks>The default value is fixed. This value does not select an axis, add a support to a model, or model contact or clearance.</remarks>
    public readonly struct SlotDofRestraint
    {
        private SlotDofRestraint(SlotDofKind kind, double stiffness)
        {
            Kind = kind;
            Stiffness = stiffness;
        }

        /// <summary>Gets the managed restraint category.</summary>
        public SlotDofKind Kind { get; }

        /// <summary>Gets the caller-supplied spring stiffness, or zero for an ordinary fixed or released degree.</summary>
        public double Stiffness { get; }

        /// <summary>Gets an ordinary fixed restraint.</summary>
        public static SlotDofRestraint Fixed => default;

        /// <summary>Gets an ordinary released restraint.</summary>
        public static SlotDofRestraint Released => new SlotDofRestraint(SlotDofKind.Released, 0);

        /// <summary>Creates an elastic restraint with the specified stiffness.</summary>
        /// <param name="stiffness">Finite positive stiffness in the units required by the model and the selected translational or rotational degree.</param>
        /// <returns>An immutable spring restraint with the original stiffness.</returns>
        /// <remarks>The number is stored as supplied. The caller chooses the axis and units when using the value in a support definition.</remarks>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="stiffness"/> is zero, negative, NaN or infinite.</exception>
        /// <example><code>
        /// var spring = StaadPro.Interop.Models.Support.SlotDofRestraint.Spring(2500.0);
        /// System.Console.WriteLine(spring.Stiffness);
        /// </code></example>
        public static SlotDofRestraint Spring(double stiffness)
        {
            if (double.IsNaN(stiffness) || double.IsInfinity(stiffness) || stiffness <= 0)
                throw new ArgumentOutOfRangeException(nameof(stiffness), "Spring stiffness must be finite and positive.");

            return new SlotDofRestraint(SlotDofKind.Spring, stiffness);
        }
    }
}
