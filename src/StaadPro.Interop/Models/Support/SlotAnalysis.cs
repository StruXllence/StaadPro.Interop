using System;
using System.Linq;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Checks whether a sliding support can be represented by a single multilinear spring.</summary>
    public static class SlotAnalysis
    {
        /// <summary>Selects a modeling workflow for the supplied slot and analysis kind.</summary>
        /// <param name="slot">The sliding restraint and travel stops to classify.</param>
        /// <param name="analysis">The analysis kind being prepared.</param>
        /// <param name="preferMultilinear">Use an eligible multilinear spring for first-order static analysis when true.</param>
        /// <param name="requiresFriction">True when the model must represent friction at the slot.</param>
        /// <param name="movingOrObliqueReference">True when its reference moves or the sliding direction is oblique.</param>
        /// <param name="contactStateCanChange">True when the contact state can change during a linear dynamic or buckling case.</param>
        /// <returns>The selected workflow. First-order static can use an eligible multilinear spring. P-Delta static and explicit moving-load positions use separate static contact states. Fixed-state linear dynamic and buckling cases can be screened under a known contact state. Other cases require a contact solver.</returns>
        /// <remarks>Friction and moving or oblique references take precedence and require a contact solver. An assumed fixed state is a screening case. This method makes no model edits and performs no analysis.</remarks>
        /// <exception cref="ArgumentNullException">The slot is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The analysis kind is undefined.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.Y;
        /// var pin = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(pin, axis, null, new StaadPro.Interop.Models.Support.SlotEnd(0.01, 2500));
        /// var route = StaadPro.Interop.Models.Support.SlotAnalysis.SelectRoute(slot, StaadPro.Interop.Models.Support.SlotAnalysisKind.FirstOrderStatic);
        /// System.Console.WriteLine(route);
        /// </code></example>
        public static SupportRoute SelectRoute(SlotSupport slot, SlotAnalysisKind analysis, bool preferMultilinear = true,
            bool requiresFriction = false, bool movingOrObliqueReference = false, bool contactStateCanChange = true)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));
            if (!Enum.IsDefined(typeof(SlotAnalysisKind), analysis))
                throw new ArgumentOutOfRangeException(nameof(analysis));
            if (requiresFriction || movingOrObliqueReference)
                return SupportRoute.ContactSolver;

            return analysis switch
            {
                SlotAnalysisKind.FirstOrderStatic => preferMultilinear && CanUseMultilinear(slot)
                    ? SupportRoute.MultilinearStatic : SupportRoute.StaticContactStates,
                SlotAnalysisKind.PDeltaStatic or SlotAnalysisKind.MovingLoadStatic => SupportRoute.StaticContactStates,
                SlotAnalysisKind.LinearDynamic or SlotAnalysisKind.Buckling => contactStateCanChange
                    ? SupportRoute.ContactSolver : SupportRoute.FixedStateScreening,
                _ => SupportRoute.ContactSolver
            };
        }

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
