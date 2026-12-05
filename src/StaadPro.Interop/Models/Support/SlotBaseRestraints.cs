using System;
using System.Collections.Generic;
using StaadPro.Interop.Enums;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Holds the six ordinary global restraints for one analytical node.</summary>
    public sealed class SlotBaseRestraints
    {
        private SlotBaseRestraints(int node, SlotDofRestraint[] degrees)
        {
            Node = node;
            Degrees = Array.AsReadOnly(degrees);
        }

        /// <summary>Gets the positive analytical node ID.</summary>
        public int Node { get; }

        /// <summary>Gets the immutable restraints in FX, FY, FZ, MX, MY and MZ order.</summary>
        public IReadOnlyList<SlotDofRestraint> Degrees { get; }

        /// <summary>Creates a guided pin that can translate along one global axis and rotate about all three axes.</summary>
        /// <param name="node">Positive analytical node number to record in the restraint value.</param>
        /// <param name="axis">Unrestrained global translation. The two perpendicular translations remain fixed.</param>
        /// <returns>A detached six-degree restraint with no springs or contact behavior.</returns>
        /// <remarks>Creating this value does not require a STAAD session or assign a support.</remarks>
        /// <exception cref="ArgumentOutOfRangeException">The node number is nonpositive or the axis is undefined.</exception>
        /// <example><code>
        /// var guided = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, StaadPro.Interop.Enums.GlobalAxis.X);
        /// System.Console.WriteLine(guided.Degrees[0].Kind);
        /// </code></example>
        public static SlotBaseRestraints GuidedPin(int node, GlobalAxis axis)
        {
            if (node <= 0)
                throw new ArgumentOutOfRangeException(nameof(node));
            if (axis != GlobalAxis.X && axis != GlobalAxis.Y && axis != GlobalAxis.Z)
                throw new ArgumentOutOfRangeException(nameof(axis));

            var degrees = new[]
            {
                SlotDofRestraint.Fixed, SlotDofRestraint.Fixed, SlotDofRestraint.Fixed,
                SlotDofRestraint.Released, SlotDofRestraint.Released, SlotDofRestraint.Released
            };
            degrees[(int)axis] = SlotDofRestraint.Released;
            return new SlotBaseRestraints(node, degrees);
        }
    }
}
