using System;
using System.Collections.Generic;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Interfaces;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Groups qualified observations for nodes assigned to one ordinary nodal support definition.</summary>
    public sealed class NodalSupportSnapshot : ISupport
    {
        internal NodalSupportSnapshot(int id, Node[] nodes, SupportInformation[] information)
        {
            Id = id;
            AssignedNodes = Array.AsReadOnly(nodes);
            NodeInformation = Array.AsReadOnly(information);
        }

        /// <summary>Gets the positive native support definition reference.</summary>
        public int Id { get; }

        /// <summary>Gets the ordinary support type shared by the matched assignments.</summary>
        public SupportType Type => NodeInformation[0].Type;

        /// <summary>Gets the resolved nodes in native assignment order.</summary>
        /// <remarks>The collection is read-only. The supplied-node overload retains the caller's node references. The Geometry overload creates detached nodes with global coordinates.</remarks>
        public IReadOnlyList<Node> AssignedNodes { get; }

        /// <summary>Gets the qualified support information for each assigned node in the same order as <see cref="AssignedNodes"/>.</summary>
        /// <remarks>Each item retains the captured node ID and all six reported restraint states and spring constants in native support axes.</remarks>
        public IReadOnlyList<SupportInformation> NodeInformation { get; }
    }
}
