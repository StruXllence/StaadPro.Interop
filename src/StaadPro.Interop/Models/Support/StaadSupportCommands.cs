using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Contains a support's STAAD input fragments and their node identities.</summary>
    public sealed class StaadSupportCommands
    {
        internal StaadSupportCommands(Dictionary<string, string> sections, int node,
            int? auxiliaryNode = null, int? auxiliaryMember = null)
        {
            Sections = new ReadOnlyDictionary<string, string>(sections);
            SupportNode = node;
            AuxiliaryNode = auxiliaryNode;
            AuxiliaryMember = auxiliaryMember;
        }

        /// <summary>Gets the read-only command lines for each placement key, without their STAAD section headers.</summary>
        public IReadOnlyDictionary<string, string> Sections { get; }

        /// <summary>Gets the analytical node number of the main support.</summary>
        public int SupportNode { get; }

        /// <summary>Gets the auxiliary node if the command set creates one. The zero-clearance spring has no auxiliary node.</summary>
        public int? AuxiliaryNode { get; }

        /// <summary>Gets the auxiliary member if the command set creates one. The zero-clearance spring has no auxiliary member.</summary>
        public int? AuxiliaryMember { get; }

        /// <summary>Gets the analytical node used for the reaction result.</summary>
        public int ReactionNode => AuxiliaryNode ?? SupportNode;
    }
}
