using System;
using System.Collections.Generic;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Interfaces;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Contains one elastic mat definition and its assignment observation.</summary>
    public sealed class ElasticMatSupportSnapshot : ISupport
    {
        internal ElasticMatSupportSnapshot(ElasticMatObservation definition, IReadOnlyList<int> nodeIds, Node[] nodes)
        {
            Definition = definition;
            AssignedNodeIds = nodeIds;
            AssignedNodes = Array.AsReadOnly(nodes);
        }

        /// <summary>Gets the positive native definition ID.</summary>
        public int Id => Definition.SupportId;

        /// <summary>Gets the qualified native direction, modulus, flags and assigned node count.</summary>
        public ElasticMatObservation Definition { get; }

        /// <summary>Gets every reported assigned node number in native order, including numbers absent from the supplied node sequence.</summary>
        public IReadOnlyList<int> AssignedNodeIds { get; }

        /// <summary>Gets resolved nodes in native assignment order.</summary>
        /// <remarks>The list is read-only. The supplied-node overload keeps the caller's references. The Geometry overload returns detached nodes and may share the same node across results in one call.</remarks>
        public IReadOnlyList<Node> AssignedNodes { get; }
    }
}
