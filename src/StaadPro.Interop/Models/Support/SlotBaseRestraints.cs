using System;
using System.Collections.Generic;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Enums.Support;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Holds the six ordinary global restraints for one analytical node.</summary>
    public sealed class SlotBaseRestraints
    {
        /// <summary>Creates an ordinary global restraint from the six supplied degree-of-freedom values.</summary>
        /// <param name="node">Positive analytical node number.</param>
        /// <param name="fx">Global X translation restraint.</param>
        /// <param name="fy">Global Y translation restraint.</param>
        /// <param name="fz">Global Z translation restraint.</param>
        /// <param name="mx">Global X rotation restraint.</param>
        /// <param name="my">Global Y rotation restraint.</param>
        /// <param name="mz">Global Z rotation restraint.</param>
        /// <exception cref="ArgumentOutOfRangeException">The node number is nonpositive.</exception>
        public SlotBaseRestraints(int node, SlotDofRestraint fx, SlotDofRestraint fy, SlotDofRestraint fz,
            SlotDofRestraint mx, SlotDofRestraint my, SlotDofRestraint mz)
            : this(node, new[] { fx, fy, fz, mx, my, mz })
        {
        }

        private SlotBaseRestraints(int node, SlotDofRestraint[] degrees)
        {
            if (node <= 0)
                throw new ArgumentOutOfRangeException(nameof(node));
            Node = node;
            Degrees = Array.AsReadOnly(degrees);
        }

        /// <summary>Gets the positive analytical node ID.</summary>
        public int Node { get; }

        /// <summary>Gets the immutable restraints in FX, FY, FZ, MX, MY and MZ order.</summary>
        public IReadOnlyList<SlotDofRestraint> Degrees { get; }

        /// <summary>Exports a global restraint value as a fixed-but creation definition.</summary>
        /// <param name="restraints">The six ordinary global restraints to export.</param>
        /// <returns>A detached <see cref="FixedButSupportDefinition"/> with release flags and stiffnesses in FX, FY, FZ, MX, MY and MZ order.</returns>
        /// <remarks>Released degrees have true release flags and no spring. Fixed degrees have false flags and zero stiffness. Elastic degrees keep their stiffness and use false release flags. Specify a node separately when importing or assigning the definition. The conversion performs no native access or unit conversion.</remarks>
        /// <exception cref="ArgumentNullException"><paramref name="restraints"/> is null.</exception>
        /// <example><code>
        /// var restraint = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, StaadPro.Interop.Enums.GlobalAxis.X);
        /// var definition = StaadPro.Interop.Models.Support.SlotBaseRestraints.ToFixedBut(restraint);
        /// System.Console.WriteLine(definition.ToReleaseFlags().Fx);
        /// </code></example>
        public static FixedButSupportDefinition ToFixedBut(SlotBaseRestraints restraints) =>
            FixedButSupportDefinition.FromSlotRestraints(restraints);

        /// <summary>Returns a copy with one global translation released.</summary>
        /// <param name="axis">Global translation to release.</param>
        /// <returns>A detached restraint for the same node. The five other restraints and their stiffnesses are preserved.</returns>
        /// <remarks>The selected translation becomes free, clearing any previous spring on that degree. This is an ordinary managed restraint and leaves the original value untouched.</remarks>
        /// <exception cref="ArgumentOutOfRangeException">The supplied axis is undefined.</exception>
        /// <example><code>
        /// var original = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, StaadPro.Interop.Enums.GlobalAxis.X);
        /// var revised = original.WithReleasedAxis(StaadPro.Interop.Enums.GlobalAxis.Y);
        /// System.Console.WriteLine(revised.Degrees[1].Kind);
        /// </code></example>
        public SlotBaseRestraints WithReleasedAxis(GlobalAxis axis)
        {
            int index = TranslationIndex(axis);
            var degrees = new SlotDofRestraint[Degrees.Count];
            for (int i = 0; i < degrees.Length; i++)
                degrees[i] = Degrees[i];
            degrees[index] = SlotDofRestraint.Released;
            return new SlotBaseRestraints(Node, degrees);
        }

        /// <summary>Imports one ordinary global fixed-but definition as six detached sliding-support restraints.</summary>
        /// <param name="nodeId">The positive analytical node ID to associate with the separate restraint value.</param>
        /// <param name="definition">The ordinary fixed-but definition in global axes and native model units.</param>
        /// <returns>Six fixed, released or elastic degrees in FX, FY, FZ, MX, MY and MZ order, with spring stiffness values preserved.</returns>
        /// <remarks>Use this to prepare an existing definition for a sliding-support workflow. This conversion retains every supplied degree. Use WithReleasedAxis to leave the desired translation free and FromSlotRestraints for the inverse conversion. This operation performs no unit conversion, changes to the source definition, or native calls.</remarks>
        /// <exception cref="ArgumentNullException">The definition is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The node number is nonpositive.</exception>
        /// <exception cref="ArgumentException">A degree has both a release flag and a positive spring stiffness. Resolve that ambiguity before conversion.</exception>
        /// <example><code>
        /// var definition = new StaadPro.Interop.Models.Support.FixedButSupportDefinition(
        ///     new StaadPro.Interop.Entities.Releases { Fx = true }, new StaadPro.Interop.Entities.Springs { KFy = 250 });
        /// var restraints = StaadPro.Interop.Models.Support.SlotBaseRestraints.FromFixedBut(17, definition);
        /// System.Console.WriteLine(restraints.Degrees[1].Stiffness);
        /// </code></example>
        public static SlotBaseRestraints FromFixedBut(int nodeId, FixedButSupportDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            if (nodeId <= 0)
                throw new ArgumentOutOfRangeException(nameof(nodeId));

            double[] releases = definition.NativeReleases();
            double[] springs = definition.NativeSprings();
            var degrees = new SlotDofRestraint[6];
            for (int index = 0; index < degrees.Length; index++)
            {
                if (releases[index] == 1)
                {
                    if (springs[index] > 0)
                        throw new ArgumentException("A released degree also has a positive spring stiffness.", nameof(definition));

                    degrees[index] = SlotDofRestraint.Released;
                }
                else if (springs[index] > 0)
                {
                    degrees[index] = SlotDofRestraint.Spring(springs[index]);
                }
            }

            return new SlotBaseRestraints(nodeId, degrees);
        }


        /// <summary>Imports a support observation already verified to represent ordinary global restraints.</summary>
        /// <param name="support">A successful fixed, pinned or fixed-but observation. Verify that its axes are global and that it has no directional spring overlays. Use consistent model units.</param>
        /// <returns>A detached six-degree restraint with its node ID, releases and positive spring stiffnesses preserved.</returns>
        /// <remarks>Use this to prepare an observed support for a sliding-support workflow. The observation's type and every degree are validated. Axes and spring overlays must be verified by the caller, since the observation alone cannot establish them. Use WithReleasedAxis to free the sliding direction. The conversion performs no native calls, unit conversion or model edits.</remarks>
        /// <exception cref="ArgumentNullException">The observation is null.</exception>
        /// <exception cref="ArgumentException">The support type or a degree's state and stiffness cannot describe an ordinary global restraint, or the node ID is invalid.</exception>
        /// <example><code>
        /// // Use a support whose axes and spring behavior you have verified.
        /// var observation = wrapper.Support.GetSupportInformation(11);
        /// if (observation.IsSuccessful)
        /// {
        ///     var restraints = StaadPro.Interop.Models.Support.SlotBaseRestraints.FromVerifiedPlainGlobalObservation(observation.Data);
        ///     System.Console.WriteLine(restraints.Node);
        /// }
        /// </code></example>
        public static SlotBaseRestraints FromVerifiedPlainGlobalObservation(SupportInformation support)
        {
            if (support == null)
                throw new ArgumentNullException(nameof(support));
            if (support.NodeId <= 0 ||
                (support.Type != SupportType.Fixed && support.Type != SupportType.Pinned && support.Type != SupportType.FixedBut))
                throw new ArgumentException("Supply an ordinary fixed, pinned or fixed-but support at a positive node ID.", nameof(support));

            return new SlotBaseRestraints(support.NodeId,
                Import(support.Fx), Import(support.Fy), Import(support.Fz),
                Import(support.Mx), Import(support.My), Import(support.Mz));

            SlotDofRestraint Import(SupportDof degree)
            {
                if (degree != null)
                {
                    double stiffness = degree.SpringStiffness;
                    switch (degree.State)
                    {
                        case SupportDofState.Fixed when stiffness == 0: return SlotDofRestraint.Fixed;
                        case SupportDofState.Released when stiffness == 0: return SlotDofRestraint.Released;
                        case SupportDofState.Spring when stiffness > 0 && !double.IsInfinity(stiffness):
                            return SlotDofRestraint.Spring(stiffness);
                    }
                }

                throw new ArgumentException("An observed degree has an incompatible state or spring stiffness.", nameof(support));
            }
        }


        private static int TranslationIndex(GlobalAxis axis)
        {
            if (axis != GlobalAxis.X && axis != GlobalAxis.Y && axis != GlobalAxis.Z)
                throw new ArgumentOutOfRangeException(nameof(axis));
            return (int)axis;
        }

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
            int index = TranslationIndex(axis);
            var degrees = new[]
            {
                SlotDofRestraint.Fixed, SlotDofRestraint.Fixed, SlotDofRestraint.Fixed,
                SlotDofRestraint.Released, SlotDofRestraint.Released, SlotDofRestraint.Released
            };
            degrees[index] = SlotDofRestraint.Released;
            return new SlotBaseRestraints(node, degrees);
        }
    }
}
