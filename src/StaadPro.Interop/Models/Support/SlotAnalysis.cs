using System;
using System.Linq;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Evaluates sliding-support workflows and the admissibility of a supplied contact state.</summary>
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

        /// <summary>Checks whether a solved open or engaged state is consistent with the support clearances and reaction law.</summary>
        /// <param name="slot">The support with a global sliding axis and at least one travel stop.</param>
        /// <param name="state">The open, negative-stop or positive-stop state used for the supplied result.</param>
        /// <param name="displacement">Signed travel along the sliding axis, in the stop clearance units.</param>
        /// <param name="reaction">Signed support reaction on the structure along the same axis, in force units consistent with the stop stiffnesses.</param>
        /// <param name="displacementTolerance">Finite nonnegative tolerance in the displacement units.</param>
        /// <param name="forceTolerance">Finite nonnegative tolerance in the reaction units.</param>
        /// <returns>Whether the result is admissible, a suggested state to check, and an explanation of the criterion.</returns>
        /// <remarks>Open-state checks require travel within the clearances and a near-zero reaction. Engaged-state checks require contact with the stop and an opposing reaction. A rigid stop requires travel at the clearance, within tolerance. An elastic stop requires reaction consistent with stiffness times penetration. The check uses the supplied solved values and performs no COM calls or model changes.</remarks>
        /// <exception cref="ArgumentNullException">The slot is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The state is undefined, a numeric input is nonfinite, or a tolerance is negative.</exception>
        /// <exception cref="ArgumentException">The requested engaged stop is absent.</exception>
        /// <exception cref="InvalidOperationException">The expected elastic reaction is outside the representable range.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var pin = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var stop = new StaadPro.Interop.Models.Support.SlotEnd(0.01, 2500);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(pin, axis, null, stop);
        /// var check = StaadPro.Interop.Models.Support.SlotAnalysis.CheckState(slot,
        ///     StaadPro.Interop.Models.Support.SlotContactState.Positive, 0.012, -5, 1e-6, 1e-6);
        /// System.Console.WriteLine(check.IsAdmissible);
        /// </code></example>
        public static SlotStateCheck CheckState(SlotSupport slot, SlotContactState state, double displacement,
            double reaction, double displacementTolerance, double forceTolerance)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));
            ValidateFinite(displacement, nameof(displacement));
            ValidateFinite(reaction, nameof(reaction));
            ValidateTolerances(displacementTolerance, forceTolerance);

            if (state == SlotContactState.Open)
            {
                if (slot.Negative is SlotEnd negative && -displacement - negative.Clearance > displacementTolerance)
                    return new SlotStateCheck(false, SlotContactState.Negative, "Negative clearance exceeded.");
                if (slot.Positive is SlotEnd positive && displacement - positive.Clearance > displacementTolerance)
                    return new SlotStateCheck(false, SlotContactState.Positive, "Positive clearance exceeded.");
                return new SlotStateCheck(Math.Abs(reaction) <= forceTolerance, state,
                    "The open state requires zero longitudinal reaction within tolerance.");
            }

            SlotEnd stop = slot.GetContactStop(state);
            int sign = state == SlotContactState.Positive ? 1 : -1;
            double penetration = sign * displacement - stop.Clearance;
            if (sign * reaction > forceTolerance || penetration < -displacementTolerance)
                return new SlotStateCheck(false, SlotContactState.Open, "The assumed stop would pull or the clearance remains open.");
            if (!stop.Stiffness.HasValue)
                return new SlotStateCheck(Math.Abs(penetration) <= displacementTolerance, state,
                    "Rigid contact requires the prescribed travel within tolerance.");

            double expected = -sign * stop.Stiffness.Value * Math.Max(0, penetration);
            if (double.IsNaN(expected) || double.IsInfinity(expected))
                throw new InvalidOperationException("The expected elastic reaction is outside the representable range.");
            return new SlotStateCheck(Math.Abs(reaction - expected) <= forceTolerance, state,
                "Elastic contact requires reaction equal to stiffness times penetration.");
        }

        internal static void ValidateTolerances(double displacementTolerance, double forceTolerance)
        {
            ValidateFinite(displacementTolerance, nameof(displacementTolerance));
            ValidateFinite(forceTolerance, nameof(forceTolerance));
            if (displacementTolerance < 0)
                throw new ArgumentOutOfRangeException(nameof(displacementTolerance));
            if (forceTolerance < 0)
                throw new ArgumentOutOfRangeException(nameof(forceTolerance));
        }

        private static void ValidateFinite(double value, string parameter)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(parameter, "The value must be finite.");
        }
    }
}
