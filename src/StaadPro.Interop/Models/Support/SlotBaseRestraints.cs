using System;
using System.Collections.Generic;
using StaadPro.Interop.Enums;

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
