using System.Collections.Generic;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Adapters.Interfaces
{
    /// <summary>Reads plate connectivity and existing analytical member results for IDEA StatiCa workflows.</summary>
    /// <remarks>Uses the captured OpenSTAAD bindings for the current model.</remarks>
    public interface IOpenStaadIdeaStatiCaAdapter
    {
        /// <summary>Gets the wrapper captured by this adapter.</summary>
        OpenStaadWrapper Wrapper { get; }

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetPlatesConnectedToMember.ByNumber']/*" />
        IReadOnlyList<Plate> GetPlatesConnectedToMember(int memberNumber);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetPlatesConnectedToMember.ByBeam']/*" />
        IReadOnlyList<Plate> GetPlatesConnectedToMember(Beam member);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetMemberEndForces.ByNumber']/*" />
        IReadOnlyList<IdeaStatiCaMemberForcesResult> GetMemberEndForces(
            int memberNumber, int targetJointNumber, IEnumerable<int> loadCaseIds);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetMemberEndForces.ByMember']/*" />
        IReadOnlyList<IdeaStatiCaMemberForcesResult> GetMemberEndForces(
            Beam member, Node targetJoint, IEnumerable<ILoadCase> loadCases);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetMemberEndForcesWithConnectedPlateForces.ByNumber']/*" />
        IReadOnlyList<IdeaStatiCaMemberForcesResult> GetMemberEndForcesWithConnectedPlateForces(
            int memberNumber, int targetJointNumber, IEnumerable<int> loadCaseIds);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetMemberEndForcesWithConnectedPlateForces.ByMember']/*" />
        IReadOnlyList<IdeaStatiCaMemberForcesResult> GetMemberEndForcesWithConnectedPlateForces(
            Beam member, Node targetJoint, IEnumerable<ILoadCase> loadCases);
    }
}
