using System;
using System.Collections.Generic;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Interfaces;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Entities
{
    /// <summary>Identifies an existing plate mat and holds its latest verified definition and assigned plates.</summary>
    /// <remarks>
    /// Create one instance for a known native definition ID in the active model. Call
    /// <see cref="Adapters.Interfaces.IOSSupport.PopulatePlateMatSupport(PlateMatSupport, Func{int, Plate})"/>
    /// to refresh the object. Before the first successful refresh, the holder exposes the default Y direction,
    /// zero moduli, influence printing enabled, compression-only generation and empty assignments.
    /// Capture <see cref="Snapshot"/> to use one consistent observation.
    /// </remarks>
    public sealed class PlateMatSupport : ISupport
    {
        private volatile PlateMatSupportSnapshot snapshot;

        /// <summary>Creates a managed refresh target for an existing plate mat definition.</summary>
        /// <param name="id">Positive native definition ID from the active model.</param>
        /// <exception cref="ArgumentOutOfRangeException">The ID is nonpositive.</exception>
        public PlateMatSupport(int id)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            Id = id;
        }

        /// <summary>Gets the fixed native definition ID used to refresh this object.</summary>
        public int Id { get; }

        /// <summary>Gets the most recent verified observation, or null before a successful refresh.</summary>
        public PlateMatSupportSnapshot Snapshot => snapshot;

        /// <summary>Gets the observed native foundation direction, including the all-directions value.</summary>
        public FoundationSupportDirection Direction => snapshot?.Direction ?? FoundationSupportDirection.Y;

        /// <summary>Gets the first subgrade modulus reported by the native definition.</summary>
        public double SubgradeModulus => snapshot?.SubgradeModulus ?? 0;

        /// <summary>Gets the second subgrade modulus reported by the native definition.</summary>
        public double SubgradeModulus2 => snapshot?.SubgradeModulus2 ?? 0;

        /// <summary>Gets the third subgrade modulus reported by the native definition.</summary>
        public double SubgradeModulus3 => snapshot?.SubgradeModulus3 ?? 0;

        /// <summary>Gets whether the observed definition prints influence areas.</summary>
        public bool PrintInfluence => snapshot?.PrintInfluence ?? true;

        /// <summary>Gets the observed behavior of generated foundation springs.</summary>
        public FoundationSpringType SpringType => snapshot?.SpringType ?? FoundationSpringType.CompressionOnly;

        /// <summary>Gets all assigned plate numbers from the latest observation in native order.</summary>
        public IReadOnlyList<int> AssignedPlateIds => snapshot?.AssignedPlateIds ?? Array.Empty<int>();

        /// <summary>Gets the resolved caller-owned plate objects from the latest observation in native order.</summary>
        public IReadOnlyList<Plate> AssignedPlates => snapshot?.AssignedPlates ?? Array.Empty<Plate>();

        internal void SetSnapshot(PlateMatSupportSnapshot value) => snapshot = value;
    }
}
