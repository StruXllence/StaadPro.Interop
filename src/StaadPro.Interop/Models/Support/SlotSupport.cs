using System;
using StaadPro.Interop.Enums;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Describes a frictionless sliding support along a global axis with at least one travel stop.</summary>
    public sealed class SlotSupport
    {
        /// <summary>Captures the open-state restraints and the specified sliding stops.</summary>
        /// <param name="openSupport">The six global restraints with the sliding translation released.</param>
        /// <param name="axis">The global X, Y or Z sliding translation.</param>
        /// <param name="negative">The stop in the negative axis direction, or null for unrestricted travel in that direction.</param>
        /// <param name="positive">The stop in the positive axis direction, or null for unrestricted travel in that direction.</param>
        /// <exception cref="ArgumentNullException">The open-state restraints are null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The axis is undefined.</exception>
        /// <exception cref="ArgumentException">The translation is restrained or both stops are absent.</exception>
        public SlotSupport(SlotBaseRestraints openSupport, GlobalAxis axis, SlotEnd negative, SlotEnd positive)
        {
            if (openSupport == null)
                throw new ArgumentNullException(nameof(openSupport));
            if (axis != GlobalAxis.X && axis != GlobalAxis.Y && axis != GlobalAxis.Z)
                throw new ArgumentOutOfRangeException(nameof(axis));
            if (openSupport.Degrees[(int)axis].Kind != SlotDofKind.Released)
                throw new ArgumentException("The open support must release the sliding translation.", nameof(openSupport));
            if (negative == null && positive == null)
                throw new ArgumentException("Supply at least one stop for the sliding support.");

            OpenSupport = openSupport;
            Axis = axis;
            Negative = negative;
            Positive = positive;
        }

        /// <summary>Gets the ordinary global restraints for the open state.</summary>
        public SlotBaseRestraints OpenSupport { get; }

        /// <summary>Gets the global sliding translation.</summary>
        public GlobalAxis Axis { get; }

        /// <summary>Gets the negative-direction stop, or null for unrestricted negative travel.</summary>
        public SlotEnd Negative { get; }

        /// <summary>Gets the positive-direction stop, or null for unrestricted positive travel.</summary>
        public SlotEnd Positive { get; }
    }
}
