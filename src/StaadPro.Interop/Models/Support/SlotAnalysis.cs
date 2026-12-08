using System;
using System.Linq;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Checks whether a sliding support can be represented by a single multilinear spring.</summary>
    public static class SlotAnalysis
    {
        /// <summary>Checks the restraint and stop configuration for a single-axis multilinear spring.</summary>
        /// <param name="slot">The sliding support with a released translation and at least one travel stop.</param>
        /// <returns>True when every present stop is elastic and the six open-state degrees contain no springs. An absent stop permits free travel in its direction.</returns>
        /// <remarks>Use this check when choosing how to model the support. It examines the supplied values only. Confirm model stability and analysis-type compatibility separately.</remarks>
        /// <exception cref="ArgumentNullException">The slot is null.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var stop = new StaadPro.Interop.Models.Support.SlotEnd(0.01, 2500);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, null, stop);
        /// System.Console.WriteLine(StaadPro.Interop.Models.Support.SlotAnalysis.CanUseMultilinear(slot));
        /// </code></example>
        public static bool CanUseMultilinear(SlotSupport slot)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));

            return (slot.Negative == null || slot.Negative.Stiffness.HasValue)
                && (slot.Positive == null || slot.Positive.Stiffness.HasValue)
                && !slot.OpenSupport.Degrees.Any(degree => degree.Kind == SlotDofKind.Spring);
        }
    }
}
