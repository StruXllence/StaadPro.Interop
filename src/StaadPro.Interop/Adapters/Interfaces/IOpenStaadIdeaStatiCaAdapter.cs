using System.Collections.Generic;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Adapters.Interfaces
{
    /// <summary>Reads analytical plate connectivity for IDEA StatiCa workflows.</summary>
    /// <remarks>Uses the Geometry binding from the supplied OpenSTAAD wrapper.</remarks>
    public interface IOpenStaadIdeaStatiCaAdapter
    {
        /// <summary>Gets the wrapper captured by this adapter.</summary>
        OpenStaadWrapper Wrapper { get; }

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetPlatesConnectedToMember.ByNumber']/*" />
        IReadOnlyList<Plate> GetPlatesConnectedToMember(int memberNumber);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetPlatesConnectedToMember.ByBeam']/*" />
        IReadOnlyList<Plate> GetPlatesConnectedToMember(Beam member);
    }
}
