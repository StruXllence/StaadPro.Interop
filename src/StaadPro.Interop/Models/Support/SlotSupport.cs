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

        /// <summary>Gets the configured stop for a negative or positive contact state.</summary>
        /// <param name="state">The engaged contact state corresponding to the required stop.</param>
        /// <returns>The configured stop with its original clearance and optional stiffness.</returns>
        /// <remarks>Use this method when the caller expects a stop to exist. The <see cref="Negative"/> and <see cref="Positive"/> properties allow direct inspection of optional stops. This is a managed lookup and performs no model or results queries.</remarks>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="state"/> is open or undefined.</exception>
        /// <exception cref="ArgumentException">The configured support has no stop in the requested direction.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(21, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, null, new StaadPro.Interop.Models.Support.SlotEnd(0.1));
        /// System.Console.WriteLine(slot.GetContactStop(StaadPro.Interop.Models.Support.SlotContactState.Positive).Clearance);
        /// </code></example>
        public SlotEnd GetContactStop(SlotContactState state)
        {
            var stop = state switch
            {
                SlotContactState.Negative => Negative,
                SlotContactState.Positive => Positive,
                _ => throw new ArgumentOutOfRangeException(nameof(state))
            };
            return stop ?? throw new ArgumentException("The requested engaged stop is absent.", nameof(state));
        }
    }
}
