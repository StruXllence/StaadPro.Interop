using System;
using System.Collections.Generic;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Models;
using StaadPro.Interop.Services.Output;

namespace StaadPro.Interop.Adapters.Models
{
    /// <summary>Reads member-to-plate connectivity and analytical member-end actions from STAAD.Pro.</summary>
    public sealed class OpenStaadIdeaStatiCaAdapter : OSBaseAdapter, IOpenStaadIdeaStatiCaAdapter
    {
        private readonly IOSGeometry geometry;
        private readonly IdeaStatiCaMemberForceReader memberForces;

        /// <summary>Creates the IDEA StatiCa adapter with the required native domain bindings.</summary>
        /// <param name="wrapper">A wrapper exposing Geometry, Load and Output adapters.</param>
        /// <exception cref="ArgumentNullException">The wrapper is null.</exception>
        /// <exception cref="ArgumentException">A required adapter is unavailable.</exception>
        public OpenStaadIdeaStatiCaAdapter(OpenStaadWrapper wrapper) : base(wrapper)
        {
            if (wrapper.Geometry == null || wrapper.Load == null || wrapper.Output == null)
                throw new ArgumentException("Geometry, Load and Output bindings are required.", nameof(wrapper));

            geometry = wrapper.Geometry;
            memberForces = new IdeaStatiCaMemberForceReader(wrapper);
        }

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetPlatesConnectedToMember.ByNumber']/*" />
        public IReadOnlyList<Plate> GetPlatesConnectedToMember(int memberNumber)
        {
            if (memberNumber <= 0)
                throw new ArgumentOutOfRangeException(nameof(memberNumber), "Supply a positive analytical member number.");

            memberForces.CheckGeometryBinding();
            Beam resolved = geometry.GetBeam(memberNumber);
            int startId = resolved?.StartNode?.Id ?? 0;
            int endId = resolved?.EndNode?.Id ?? 0;
            if (startId <= 0 || endId <= 0 || startId == endId)
                throw new InvalidOperationException($"OpenSTAAD did not resolve distinct endpoints for member {memberNumber}.");

            return memberForces.FindPlates(startId, endId);
        }

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetPlatesConnectedToMember.ByBeam']/*" />
        public IReadOnlyList<Plate> GetPlatesConnectedToMember(Beam member)
        {
            if (member == null)
                throw new ArgumentNullException(nameof(member));
            if (member.Id <= 0)
                throw new ArgumentOutOfRangeException(nameof(member), "The analytical member number must be positive.");

            int startId = member.StartNode?.Id ?? 0;
            int endId = member.EndNode?.Id ?? 0;
            if (startId <= 0 || endId <= 0 || startId == endId)
                throw new ArgumentException("The member must have distinct positive endpoint node IDs.", nameof(member));

            return memberForces.FindPlates(startId, endId);
        }

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetMemberEndForces.ByNumber']/*" />
        public IReadOnlyList<IdeaStatiCaMemberForcesResult> GetMemberEndForces(
            int memberNumber, int targetJointNumber, IEnumerable<int> loadCaseIds) =>
            memberForces.Read(memberNumber, targetJointNumber, loadCaseIds);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetMemberEndForces.ByMember']/*" />
        public IReadOnlyList<IdeaStatiCaMemberForcesResult> GetMemberEndForces(
            Beam member, Node targetJoint, IEnumerable<ILoadCase> loadCases) =>
            memberForces.Read(member, targetJoint, loadCases);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetMemberEndForcesWithConnectedPlateForces.ByNumber']/*" />
        public IReadOnlyList<IdeaStatiCaMemberForcesResult> GetMemberEndForcesWithConnectedPlateForces(
            int memberNumber, int targetJointNumber, IEnumerable<int> loadCaseIds) =>
            memberForces.Read(memberNumber, targetJointNumber, loadCaseIds, includePlates: true);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOpenStaadIdeaStatiCaAdapter.GetMemberEndForcesWithConnectedPlateForces.ByMember']/*" />
        public IReadOnlyList<IdeaStatiCaMemberForcesResult> GetMemberEndForcesWithConnectedPlateForces(
            Beam member, Node targetJoint, IEnumerable<ILoadCase> loadCases) =>
            memberForces.Read(member, targetJoint, loadCases, includePlates: true);
    }
}
