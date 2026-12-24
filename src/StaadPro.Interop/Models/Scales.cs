using System;

namespace StaadPro.Interop.Models
{
    /// <summary>Holds the 14 STAAD.Pro display scales for loads and results.</summary>
    /// <remarks>
    /// Values use STAAD.Pro base units. The model follows the documented native order and includes the Bending Z
    /// scale at index 6. Changing this instance updates the managed values.
    /// </remarks>
    public class Scales
    {
        internal const int ScaleCount = 14;

        /// <summary>Gets or sets the point force display scale (force). Native scale ID 0.</summary>
        public double LoadsPointForce { get; set; }

        /// <summary>Gets or sets the distributed force display scale (force per length). Native scale ID 1.</summary>
        public double LoadsDistributedForce { get; set; }

        /// <summary>Gets or sets the point moment display scale (force times length). Native scale ID 2.</summary>
        public double LoadsPointMoment { get; set; }

        /// <summary>Gets or sets the distributed moment display scale (moment per length). Native scale ID 3.</summary>
        public double LoadsDistributedMoment { get; set; }

        /// <summary>Gets or sets the pressure display scale (force per area). Native scale ID 4.</summary>
        public double LoadsPressure { get; set; }

        /// <summary>Gets or sets the bending moment Y display scale (force times length). Native scale ID 5.</summary>
        public double ResultsBendingY { get; set; }

        /// <summary>Gets or sets the bending moment Z display scale (force times length). Native scale ID 6.</summary>
        public double ResultsBendingZ { get; set; }

        /// <summary>Gets or sets the shear Y display scale (force). Native scale ID 7.</summary>
        public double ResultsShearY { get; set; }

        /// <summary>Gets or sets the shear Z display scale (force). Native scale ID 8.</summary>
        public double ResultsShearZ { get; set; }

        /// <summary>Gets or sets the axial force display scale (force). Native scale ID 9.</summary>
        public double ResultsAxial { get; set; }

        /// <summary>Gets or sets the torsion display scale (force times length). Native scale ID 10.</summary>
        public double ResultsTorsion { get; set; }

        /// <summary>Gets or sets the displacement display scale (length). Native scale ID 11.</summary>
        public double ResultsDisplacement { get; set; }

        /// <summary>Gets or sets the beam stress display scale (force per area). Native scale ID 12.</summary>
        public double ResultsBeamStress { get; set; }

        /// <summary>Gets or sets the dimensionless mode shape display scale. Native scale ID 13.</summary>
        public double ResultsModeShape { get; set; }

        /// <summary>Copies the values into a new array in native scale ID order.</summary>
        /// <returns>A 14-element array, starting with point force and ending with mode shape.</returns>
        public double[] ToArray() =>
            new[]
            {
                LoadsPointForce,
                LoadsDistributedForce,
                LoadsPointMoment,
                LoadsDistributedMoment,
                LoadsPressure,
                ResultsBendingY,
                ResultsBendingZ,
                ResultsShearY,
                ResultsShearZ,
                ResultsAxial,
                ResultsTorsion,
                ResultsDisplacement,
                ResultsBeamStress,
                ResultsModeShape
            };

        /// <summary>Creates an independent scale model from a complete array in native scale ID order.</summary>
        /// <param name="scales">The 14 values in native order. Use index 6 for Bending Z.</param>
        /// <returns>A new scale model holding the supplied values.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="scales"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="scales"/> contains a number of values other than 14.</exception>
        public static Scales FromArray(double[] scales)
        {
            if (scales == null)
                throw new ArgumentNullException(nameof(scales));
            if (scales.Length != ScaleCount)
                throw new ArgumentException($"Supply {ScaleCount} values in native scale ID order.", nameof(scales));

            return new Scales
            {
                LoadsPointForce = scales[0],
                LoadsDistributedForce = scales[1],
                LoadsPointMoment = scales[2],
                LoadsDistributedMoment = scales[3],
                LoadsPressure = scales[4],
                ResultsBendingY = scales[5],
                ResultsBendingZ = scales[6],
                ResultsShearY = scales[7],
                ResultsShearZ = scales[8],
                ResultsAxial = scales[9],
                ResultsTorsion = scales[10],
                ResultsDisplacement = scales[11],
                ResultsBeamStress = scales[12],
                ResultsModeShape = scales[13]
            };
        }
    }
}
