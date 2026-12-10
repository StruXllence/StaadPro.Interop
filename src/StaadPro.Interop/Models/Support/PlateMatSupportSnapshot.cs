using System;
using System.Collections.Generic;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Interfaces;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Represents one native plate mat definition and its plate assignment snapshot.</summary>
    public sealed class PlateMatSupportSnapshot : ISupport
    {
        internal PlateMatSupportSnapshot(int id, FoundationSupportDirection direction, double subgradeModulus,
            double subgradeModulus2, double subgradeModulus3, bool printInfluence, FoundationSpringType springType,
            int[] plateIds, Plate[] plates)
            : this(id, direction, subgradeModulus, subgradeModulus2, subgradeModulus3, printInfluence,
                springType, Array.AsReadOnly(plateIds), plates)
        {
        }

        private PlateMatSupportSnapshot(int id, FoundationSupportDirection direction, double subgradeModulus,
            double subgradeModulus2, double subgradeModulus3, bool printInfluence, FoundationSpringType springType,
            IReadOnlyList<int> plateIds, Plate[] plates)
        {
            Id = id;
            Direction = direction;
            SubgradeModulus = subgradeModulus;
            SubgradeModulus2 = subgradeModulus2;
            SubgradeModulus3 = subgradeModulus3;
            PrintInfluence = printInfluence;
            SpringType = springType;
            AssignedPlateIds = plateIds;
            AssignedPlates = Array.AsReadOnly(plates);
        }

        /// <summary>Gets the positive native support definition ID.</summary>
        public int Id { get; }

        /// <summary>Gets the reported foundation direction, including all directions for a three-modulus definition.</summary>
        public FoundationSupportDirection Direction { get; }

        /// <summary>Gets the first reported subgrade modulus in the installed build's native units.</summary>
        public double SubgradeModulus { get; }

        /// <summary>Gets the second reported subgrade modulus in the installed build's native units.</summary>
        public double SubgradeModulus2 { get; }

        /// <summary>Gets the third reported subgrade modulus in the installed build's native units.</summary>
        public double SubgradeModulus3 { get; }

        /// <summary>Gets whether the native definition requests printing of influence areas.</summary>
        public bool PrintInfluence { get; }

        /// <summary>Gets the reported generated spring behavior.</summary>
        public FoundationSpringType SpringType { get; }

        /// <summary>Gets all assigned plate IDs in native order, including IDs without a supplied plate object.</summary>
        public IReadOnlyList<int> AssignedPlateIds { get; }

        /// <summary>Gets the resolved plate objects in native assignment order.</summary>
        /// <remarks>The list is read-only. The supplied-plate overload retains caller-owned references. The Geometry overload returns detached plates.</remarks>
        public IReadOnlyList<Plate> AssignedPlates { get; }

        internal PlateMatSupportSnapshot WithResolvedPlates(Plate[] plates) =>
            new PlateMatSupportSnapshot(Id, Direction, SubgradeModulus, SubgradeModulus2, SubgradeModulus3,
                PrintInfluence, SpringType, AssignedPlateIds, plates);

    }
}
