using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Media.Media3D;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Adapters.Models;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Enums.Property;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Output;
using StaadPro.Interop.Services.Output.Coordinates;

namespace StaadPro.Interop.Services.Output
{
    internal sealed class IdeaStatiCaMemberForceReader
    {
        private const int MaximumCaseSelection = 100000;
        private const double KipToKilonewton = 4.4482216152605;
        private const double InchToMetre = 0.0254;
        private static readonly LoadCaseType[] CaseSearchOrder =
            { LoadCaseType.PrimaryLoad, LoadCaseType.LoadCombination };

        private readonly OpenStaadWrapper wrapper;
        private readonly IOSGeometry geometry;
        private readonly IOSLoad load;
        private readonly OSOutputAdapter output;
        private readonly IOSProperty property;

        internal IdeaStatiCaMemberForceReader(OpenStaadWrapper wrapper)
        {
            this.wrapper = wrapper;
            geometry = wrapper.Geometry;
            load = wrapper.Load;
            output = (OSOutputAdapter)wrapper.Output;
            property = wrapper.Property;
        }

        internal IReadOnlyList<IdeaStatiCaMemberForcesResult> Read(
            int memberNumber, int targetJointNumber, IEnumerable<int> loadCaseIds)
        {
            Positive(memberNumber, nameof(memberNumber));
            Positive(targetJointNumber, nameof(targetJointNumber));
            int[] ids = Capture(loadCaseIds, nameof(loadCaseIds)).Distinct().ToArray();
            foreach (int id in ids)
                Positive(id, nameof(loadCaseIds));
            CheckBindings();
            if (ids.Length == 0)
                return Array.Empty<IdeaStatiCaMemberForcesResult>();

            Beam resolved = output.ReadMemberGeometryForResults(memberNumber);
            MemberEnd end = FindEnd(resolved, targetJointNumber, nameof(targetJointNumber));
            return ReadCases(resolved, targetJointNumber, end, ResolveCases(ids));
        }

        internal IReadOnlyList<IdeaStatiCaMemberForcesResult> Read(
            Beam member, Node targetJoint, IEnumerable<ILoadCase> loadCases)
        {
            if (member == null) throw new ArgumentNullException(nameof(member));
            if (targetJoint == null) throw new ArgumentNullException(nameof(targetJoint));

            int id = member.Id, jointId = targetJoint.Id;
            int startId = member.StartNode?.Id ?? 0, endId = member.EndNode?.Id ?? 0;
            Positive(id, nameof(member));
            Positive(jointId, nameof(targetJoint));
            if (startId <= 0 || endId <= 0 || startId == endId)
                throw new ArgumentException("Supply distinct positive analytical endpoint IDs.", nameof(member));
            if (jointId != startId && jointId != endId)
                throw new ArgumentException("The target joint must be a member endpoint.", nameof(targetJoint));

            var captured = new List<CaseIdentity>();
            var seen = new HashSet<int>();
            foreach (ILoadCase loadCase in Capture(loadCases, nameof(loadCases)))
            {
                if (loadCase == null) throw new ArgumentException("A load case cannot be null.", nameof(loadCases));
                LoadCaseType family = loadCase.CaseType;
                if (family != LoadCaseType.PrimaryLoad && family != LoadCaseType.LoadCombination && family != LoadCaseType.RepeatLoad)
                    throw new ArgumentException("Supply analyzed primary, repeat or combination cases.", nameof(loadCases));

                var item = new CaseIdentity(loadCase.Id, loadCase.Title);
                Positive(item.Id, nameof(loadCases));
                if (seen.Add(item.Id))
                    captured.Add(item);
            }

            CheckBindings();
            if (captured.Count == 0)
                return Array.Empty<IdeaStatiCaMemberForcesResult>();

            Beam resolved = output.ReadMemberGeometryForResults(id);
            if (resolved.StartNode.Id != startId || resolved.EndNode.Id != endId)
                throw new ArgumentException("The supplied endpoints do not match the current analytical incidence in order.", nameof(member));

            return ReadCases(resolved, jointId, FindEnd(resolved, jointId, nameof(targetJoint)), captured);
        }

        private IReadOnlyList<IdeaStatiCaMemberForcesResult> ReadCases(
            Beam member, int jointId, MemberEnd end, IReadOnlyList<CaseIdentity> cases)
        {
            CheckBindings();
            BaseUnitSystem units = wrapper.BaseUnitSystem;
            if (units != BaseUnitSystem.Metric && units != BaseUnitSystem.Imperial)
                throw new InvalidOperationException("OpenSTAAD base force and length units are unavailable.");

            GlobalVerticalAxis vertical = geometry.GetGlobalVerticalAxis();
            CheckBindings();
            var beta = property.GetBetaAngle(member.Id);
            if (!beta.IsSuccessful)
                throw new InvalidOperationException($"OpenSTAAD could not read beta for member {member.Id}: {beta.Status}.");
            var startOffset = ReadOffset(member.Id, MemberEnd.Start);
            var endOffset = ReadOffset(member.Id, MemberEnd.End);
            var start = new Point3D(member.StartNode.X, member.StartNode.Y, member.StartNode.Z) + startOffset;
            var finish = new Point3D(member.EndNode.X, member.EndNode.Y, member.EndNode.Z) + endOffset;
            var frame = MemberResultFrame.Create(start, finish, beta.Data, vertical);
            var basis = new MemberCoordinateSystem(member.Id, start, frame.X, frame.Y, frame.Z, frame.Beta);
            Vector3D jointOffset = end == MemberEnd.Start ? startOffset : endOffset;

            var results = new List<IdeaStatiCaMemberForcesResult>(cases.Count);
            foreach (CaseIdentity item in cases)
            {
                CheckBindings();
                ForceComponents local = ReadComponents(member.Id, end, item.Id, ResultCoordinateSystem.Local);
                ForceComponents global = ReadComponents(member.Id, end, item.Id, ResultCoordinateSystem.Global);
                results.Add(CreateResult(member.Id, jointId, end, item, jointOffset, basis, units, local, global));
            }
            CheckBindings();
            return results.AsReadOnly();
        }

        private static IdeaStatiCaMemberForcesResult CreateResult(
            int memberId, int jointId, MemberEnd end, CaseIdentity loadCase, Vector3D offset,
            MemberCoordinateSystem basis, BaseUnitSystem units, ForceComponents local, ForceComponents global)
        {
            Vector3D rotatedForce = basis.ToGlobal(local.ForceVector);
            Vector3D rotatedMoment = basis.ToGlobal(local.MomentVector);
            Vector3D jointMoment = global.MomentVector + Vector3D.CrossProduct(offset, global.ForceVector);
            Forces jointActions = MakeForces(global.ForceVector, jointMoment);

            bool imperial = units == BaseUnitSystem.Imperial;
            double forceScale = imperial ? KipToKilonewton : 1;
            double momentScale = imperial ? KipToKilonewton * InchToMetre : 1;
            double cutFace = end == MemberEnd.Start ? -1.0 : 1.0;
            Vector3D force = forceScale * local.ForceVector;
            Vector3D moment = momentScale * local.MomentVector;
            MemberResultFrame.Finite(force);
            MemberResultFrame.Finite(moment);
            var internalForces = new IdeaStatiCaInternalForces(
                cutFace * force.X, cutFace * force.Z, -cutFace * force.Y,
                cutFace * moment.X, cutFace * moment.Z, cutFace * moment.Y);
            IdeaStatiCaInternalForces effects = ApplyConnectionSigns(internalForces, end);
            IdeaStatiCaInternalForces reconstructed = ApplyConnectionSigns(effects, end);
            var restoredForce = cutFace * new Vector3D(reconstructed.N, -reconstructed.Vz, reconstructed.Vy);
            var restoredMoment = cutFace * new Vector3D(reconstructed.Mx, reconstructed.Mz, reconstructed.My);

            // Without plate actions, the original face actions already are the combined face actions.
            return new IdeaStatiCaMemberForcesResult
            {
                JointId = jointId,
                LoadCaseId = loadCase.Id,
                LoadCaseName = loadCase.Title,
                MemberId = memberId,
                IdeaMemberName = "M" + memberId.ToString(CultureInfo.InvariantCulture),
                MemberEnd = end,
                ContributionKind = IdeaStatiCaJointForceContributionKind.MemberEnd,
                AllocationReason = "Analytical member end",
                StaadMemberEndActions = local.ToForces(),
                StaadMemberEndActionsGlobal = global.ToForces(),
                StaadMemberEndActionsGlobalFromLocal = MakeForces(rotatedForce, rotatedMoment),
                MemberLocalToGlobalResidual = MakeForces(rotatedForce - global.ForceVector, rotatedMoment - global.MomentVector),
                StaadMemberEndActionsAtJointGlobal = jointActions,
                PlateCornerActionsAtJointGlobal = new Forces(),
                CombinedStaadMemberEndActions = local.ToForces(),
                CombinedStaadMemberEndActionsAtMemberEndGlobal = global.ToForces(),
                CombinedStaadMemberEndActionsGlobal = MakeForces(global.ForceVector, jointMoment),
                RawCombinedStaadMemberEndActionsGlobal = MakeForces(global.ForceVector, jointMoment),
                EquilibriumClosureActionsAtJointGlobal = new Forces(),
                MemberLocalXInGlobal = basis.XAxis,
                MemberLocalYInGlobal = basis.YAxis,
                MemberLocalZInGlobal = basis.ZAxis,
                MemberBetaAngle = basis.BetaAngleDegrees,
                GlobalMemberEndOffset = offset,
                SourceForceUnit = imperial ? "kip" : "kN",
                SourceLengthUnit = imperial ? "in" : "m",
                InternalForces = internalForces,
                ConnectionLoadEffects = effects,
                IdeaExportRoundTripResidualMemberLocal = MakeForces(restoredForce - force, restoredMoment - moment)
            };
        }

        private static IdeaStatiCaInternalForces ApplyConnectionSigns(IdeaStatiCaInternalForces f, MemberEnd end) =>
            end == MemberEnd.Start
                ? new IdeaStatiCaInternalForces(f.N, -f.Vy, -f.Vz, f.Mx, -f.My, f.Mz)
                : new IdeaStatiCaInternalForces(-f.N, f.Vy, f.Vz, -f.Mx, f.My, -f.Mz);

        private static Forces MakeForces(Vector3D force, Vector3D moment)
        {
            MemberResultFrame.Finite(force);
            MemberResultFrame.Finite(moment);
            return new Forces(force.X, force.Y, force.Z, moment.X, moment.Y, moment.Z);
        }

        private Vector3D ReadOffset(int memberId, MemberEnd end)
        {
            CheckBindings();
            var offset = property.GetMemberGlobalOffset(memberId, end);
            if (offset.IsSuccessful)
                return offset.Data;
            if (offset.Status == PropertyQueryStatus.NoSpecification)
                return new Vector3D();
            throw new InvalidOperationException($"OpenSTAAD could not read the {end} offset of member {memberId}: {offset.Status}.");
        }

        private ForceComponents ReadComponents(int memberId, MemberEnd end, int loadCaseId, ResultCoordinateSystem axes)
        {
            var result = output.GetMemberEndForces(memberId, end, loadCaseId, axes);
            CheckBindings();
            if (!result.IsSuccessful)
                throw new InvalidOperationException(
                    $"OpenSTAAD could not read the {axes} {end} actions for member {memberId}, case {loadCaseId}: {result.Status}.");
            return result.Data;
        }

        private IReadOnlyList<CaseIdentity> ResolveCases(int[] ids)
        {
            var remaining = new HashSet<int>(ids);
            var found = new Dictionary<int, CaseIdentity>();
            foreach (LoadCaseType family in CaseSearchOrder)
            {
                CheckBindings();
                foreach (ILoadCase loadCase in load.GetAllLoadCasesOfType(family))
                    if (remaining.Remove(loadCase.Id))
                        found.Add(loadCase.Id, new CaseIdentity(loadCase.Id, loadCase.Title));
                if (remaining.Count == 0)
                    return ids.Select(id => found[id]).ToArray();
            }
            throw new InvalidOperationException("OpenSTAAD did not find requested cases: " + string.Join(", ", ids.Where(remaining.Contains)) + ".");
        }

        private void CheckBindings()
        {
            if (property == null || !ReferenceEquals(geometry, wrapper.Geometry) ||
                !ReferenceEquals(load, wrapper.Load) || !ReferenceEquals(output, wrapper.Output) ||
                !ReferenceEquals(property, wrapper.Property))
                throw new InvalidOperationException("Member-end forces require the current Geometry, Load, Output and Property bindings. Reacquire wrapper.IdeaStatiCa.");
        }

        private static MemberEnd FindEnd(Beam member, int jointId, string parameter)
        {
            int start = member.StartNode.Id, end = member.EndNode.Id;
            if (start == end)
                throw new InvalidOperationException("OpenSTAAD returned coincident member incidence IDs.");
            if (start == jointId) return MemberEnd.Start;
            if (end == jointId) return MemberEnd.End;
            throw new ArgumentException($"Node {jointId} is not an endpoint of member {member.Id}.", parameter);
        }

        private static void Positive(int id, string parameter)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(parameter, "Supply positive analytical IDs.");
        }

        private static T[] Capture<T>(IEnumerable<T> values, string parameter)
        {
            if (values == null) throw new ArgumentNullException(parameter);
            T[] selection = values.Take(MaximumCaseSelection + 1).ToArray();
            if (selection.Length > MaximumCaseSelection)
                throw new ArgumentException("The selection exceeds 100,000 cases.", parameter);
            return selection;
        }

        private sealed class CaseIdentity
        {
            internal CaseIdentity(int id, string title)
            {
                Id = id;
                Title = string.IsNullOrWhiteSpace(title) ? "LC" + id.ToString(CultureInfo.InvariantCulture) : title;
            }

            internal int Id { get; }
            internal string Title { get; }
        }
    }
}
