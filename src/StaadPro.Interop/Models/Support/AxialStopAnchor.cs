using System;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Supplies the position, IDs and stiffness inputs for a contact stop's auxiliary axial member.</summary>
    public sealed class AxialStopAnchor
    {
        /// <summary>Creates the auxiliary node and member specification used by the contact formatter.</summary>
        /// <param name="node">An unused positive auxiliary node number, distinct from the sliding support node.</param>
        /// <param name="member">An unused positive auxiliary member number.</param>
        /// <param name="slotX">The sliding node's global X coordinate in current model length units.</param>
        /// <param name="slotY">The sliding node's global Y coordinate in current model length units.</param>
        /// <param name="slotZ">The sliding node's global Z coordinate in current model length units.</param>
        /// <param name="length">Positive distance from the sliding node to the auxiliary node along the sliding axis.</param>
        /// <param name="elasticModulus">Positive elastic modulus in the model's force per area units.</param>
        /// <exception cref="ArgumentOutOfRangeException">An ID, length or modulus is nonpositive, or a numeric input is nonfinite.</exception>
        public AxialStopAnchor(int node, int member, double slotX, double slotY, double slotZ, double length, double elasticModulus)
        {
            if (node <= 0) throw new ArgumentOutOfRangeException(nameof(node));
            if (member <= 0) throw new ArgumentOutOfRangeException(nameof(member));
            if (double.IsNaN(slotX) || double.IsInfinity(slotX)) throw new ArgumentOutOfRangeException(nameof(slotX));
            if (double.IsNaN(slotY) || double.IsInfinity(slotY)) throw new ArgumentOutOfRangeException(nameof(slotY));
            if (double.IsNaN(slotZ) || double.IsInfinity(slotZ)) throw new ArgumentOutOfRangeException(nameof(slotZ));
            if (length <= 0 || double.IsNaN(length) || double.IsInfinity(length)) throw new ArgumentOutOfRangeException(nameof(length));
            if (elasticModulus <= 0 || double.IsNaN(elasticModulus) || double.IsInfinity(elasticModulus))
                throw new ArgumentOutOfRangeException(nameof(elasticModulus));

            Node = node;
            Member = member;
            SlotX = slotX;
            SlotY = slotY;
            SlotZ = slotZ;
            Length = length;
            ElasticModulus = elasticModulus;
        }

        /// <summary>Gets the auxiliary node number.</summary>
        public int Node { get; }
        /// <summary>Gets the auxiliary member number.</summary>
        public int Member { get; }
        /// <summary>Gets the sliding node's global X coordinate.</summary>
        public double SlotX { get; }
        /// <summary>Gets the sliding node's global Y coordinate.</summary>
        public double SlotY { get; }
        /// <summary>Gets the sliding node's global Z coordinate.</summary>
        public double SlotZ { get; }
        /// <summary>Gets the requested auxiliary member length.</summary>
        public double Length { get; }
        /// <summary>Gets the auxiliary member's elastic modulus.</summary>
        public double ElasticModulus { get; }
    }
}
