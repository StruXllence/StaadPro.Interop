using System;
using System.Collections.Generic;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Interfaces;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Entities
{
    /// <summary>Identifies an existing elastic mat and holds its latest verified definition and assigned nodes.</summary>
    /// <remarks>
    /// Create one instance for a known native definition ID in the active model. Call
    /// <see cref="Adapters.Interfaces.IOSSupport.PopulateElasticMatSupport(ElasticMatSupport, Func{int, Node})"/>
    /// to refresh the object. Before the first successful refresh, the holder exposes the default Y direction,
    /// zero modulus, influence printing enabled, compression-only generation and empty assignments. Read <see cref="Snapshot"/> once to use one consistent observation.
    /// </remarks>
    public sealed class ElasticMatSupport : ISupport
    {
        private volatile ElasticMatSupportSnapshot snapshot;

        /// <summary>Creates a managed refresh target for an existing elastic mat definition.</summary>
        /// <param name="id">Positive native definition ID from the active model.</param>
        /// <exception cref="ArgumentOutOfRangeException">The ID is nonpositive.</exception>
        public ElasticMatSupport(int id)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            Id = id;
        }

        /// <summary>Gets the fixed native definition ID used to refresh this object.</summary>
        public int Id { get; }

        /// <summary>Gets the most recent verified observation, or null before a successful refresh.</summary>
        public ElasticMatSupportSnapshot Snapshot => snapshot;

        /// <summary>Gets the observed native foundation direction, including direction-only variants.</summary>
        public FoundationSupportDirection Direction => snapshot?.Definition.Direction ?? FoundationSupportDirection.Y;

        /// <summary>Gets the observed soil subgrade modulus in native force per length cubed.</summary>
        public double SubgradeModulus => snapshot?.Definition.SubgradeModulus ?? 0;

        /// <summary>Gets whether the observed definition prints influence areas.</summary>
        public bool PrintInfluence => snapshot?.Definition.PrintInfluence ?? true;

        /// <summary>Gets the observed behavior of generated foundation springs.</summary>
        public FoundationSpringType SpringType => snapshot?.Definition.SpringType ?? FoundationSpringType.CompressionOnly;

        /// <summary>Gets all assigned node numbers from the latest observation in native order.</summary>
        public IReadOnlyList<int> AssignedNodeIds => snapshot?.AssignedNodeIds ?? Array.Empty<int>();

        /// <summary>Gets the resolved caller-owned node objects from the latest observation in native order.</summary>
        public IReadOnlyList<Node> AssignedNodes => snapshot?.AssignedNodes ?? Array.Empty<Node>();

        internal void SetSnapshot(ElasticMatSupportSnapshot value) => snapshot = value;
    }
}
