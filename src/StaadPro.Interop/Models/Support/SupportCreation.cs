using System;
using System.Threading;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Interfaces;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Describes a support definition to create and retains its native reference after acknowledgement.</summary>
    /// <remarks>Use one request per definition in the current model. Creation and assignment are separate operations.</remarks>
    public sealed class SupportCreation : ISupport
    {
        private int identity;

        /// <summary>Creates a request for an ordinary pinned or fixed support.</summary>
        /// <param name="supportType">The pinned or fixed definition type.</param>
        /// <exception cref="ArgumentOutOfRangeException">The type is neither pinned nor fixed.</exception>
        public SupportCreation(SupportType supportType)
        {
            if (supportType != SupportType.Fixed && supportType != SupportType.Pinned)
                throw new ArgumentOutOfRangeException(nameof(supportType));
            SupportType = supportType;
        }

        /// <summary>Creates a request for a fixed-but support.</summary>
        /// <param name="definition">The immutable release and spring definition.</param>
        /// <exception cref="ArgumentNullException">The packet is null.</exception>
        public SupportCreation(FixedButSupportDefinition definition)
        {
            FixedBut = definition ?? throw new ArgumentNullException(nameof(definition));
            SupportType = SupportType.FixedBut;
        }

        /// <summary>Creates a request for an elastic mat support.</summary>
        /// <param name="direction">Native foundation direction.</param>
        /// <param name="subgradeModulus">Finite nonnegative modulus in the native model units.</param>
        /// <param name="printInfluenceAreas">Whether to request influence-area output.</param>
        /// <param name="springType">Native spring classification.</param>
        /// <remarks>Inputs are validated by the adapter before native creation.</remarks>
        public SupportCreation(FoundationSupportDirection direction, double subgradeModulus,
            bool printInfluenceAreas = false, FoundationSpringType springType = FoundationSpringType.None)
        {
            SupportType = SupportType.ElasticMat;
            Direction = direction;
            SubgradeModulus = subgradeModulus;
            PrintInfluenceAreas = printInfluenceAreas;
            SpringType = springType;
        }

        /// <summary>Creates a request for an elastic footing support.</summary>
        /// <param name="length">Finite positive footing length in native model units.</param>
        /// <param name="width">Finite positive footing width in native model units.</param>
        /// <param name="direction">Native foundation direction.</param>
        /// <param name="subgradeModulus">Finite nonnegative modulus in native model units.</param>
        /// <remarks>Inputs are validated by the adapter before native creation.</remarks>
        public SupportCreation(double length, double width, FoundationSupportDirection direction, double subgradeModulus)
        {
            SupportType = SupportType.ElasticFooting;
            Length = length;
            Width = width;
            Direction = direction;
            SubgradeModulus = subgradeModulus;
        }

        /// <summary>Creates a request for a directional or all-direction plate mat support.</summary>
        /// <param name="subgradeModuli">One finite nonnegative modulus for a specified direction, or three ordered native moduli for all directions. The values are copied.</param>
        /// <param name="direction">Specified direction, or null to select all directions.</param>
        /// <param name="printInfluenceAreas">Whether to request influence-area output.</param>
        /// <param name="springType">Native spring classification.</param>
        /// <exception cref="ArgumentNullException">The moduli packet is null.</exception>
        /// <exception cref="ArgumentException">The number of moduli does not match the requested direction mode.</exception>
        public SupportCreation(double[] subgradeModuli, FoundationSupportDirection? direction = null,
            bool printInfluenceAreas = false, FoundationSpringType springType = FoundationSpringType.None)
        {
            if (subgradeModuli == null)
                throw new ArgumentNullException(nameof(subgradeModuli));
            if (subgradeModuli.Length != (direction.HasValue ? 1 : 3))
                throw new ArgumentException("Supply one modulus for one direction or three for all directions.", nameof(subgradeModuli));

            SupportType = SupportType.PlateMat;
            Direction = direction;
            PlateModuli = (double[])subgradeModuli.Clone();
            PrintInfluenceAreas = printInfluenceAreas;
            SpringType = springType;
        }

        /// <summary>Gets the positive native support reference, or zero until creation is acknowledged.</summary>
        public int Id => Math.Max(0, Volatile.Read(ref identity));

        /// <summary>Gets the requested native support family.</summary>
        public SupportType SupportType { get; }

        internal FixedButSupportDefinition FixedBut { get; }
        internal FoundationSupportDirection? Direction { get; }
        internal double SubgradeModulus { get; }
        internal double Length { get; }
        internal double Width { get; }
        internal bool PrintInfluenceAreas { get; }
        internal FoundationSpringType SpringType { get; }
        internal double[] PlateModuli { get; }

        internal void BeginCreation()
        {
            if (Interlocked.CompareExchange(ref identity, -1, 0) != 0)
                throw new InvalidOperationException("The support request is already in use or has created a definition.");
        }

        internal void CompleteCreation(int result) => Volatile.Write(ref identity, result);
    }
}
