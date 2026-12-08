using System;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Describes the clearance and optional contact stiffness of one stop of a sliding support.</summary>
    public sealed class SlotEnd
    {
        /// <summary>Creates a rigid or elastic stop at the given clearance.</summary>
        /// <param name="clearance">Finite nonnegative travel to the stop in the model length unit.</param>
        /// <param name="stiffness">Positive finite translational stiffness in the model units, or null for a rigid stop.</param>
        /// <exception cref="ArgumentOutOfRangeException">The clearance or stiffness is outside its supported range.</exception>
        public SlotEnd(double clearance, double? stiffness = null)
        {
            if (double.IsNaN(clearance) || double.IsInfinity(clearance) || clearance < 0)
                throw new ArgumentOutOfRangeException(nameof(clearance));
            if (stiffness.HasValue && (double.IsNaN(stiffness.Value) || double.IsInfinity(stiffness.Value) || stiffness.Value <= 0))
                throw new ArgumentOutOfRangeException(nameof(stiffness));

            Clearance = clearance;
            Stiffness = stiffness;
        }

        /// <summary>Gets the free travel to the stop in the model length unit.</summary>
        public double Clearance { get; }

        /// <summary>Gets the elastic stiffness, or null for a rigid stop.</summary>
        public double? Stiffness { get; }
    }
}
