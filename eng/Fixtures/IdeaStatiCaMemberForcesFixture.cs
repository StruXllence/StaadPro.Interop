using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Media3D;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models;

namespace PackageVerification
{
    public static class IdeaStatiCaMemberForcesFixture
    {
        public sealed class Root
        {
            public int BaseUnits { get; set; } = 2;
            public GeometryNative Geometry { get; } = new GeometryNative();
            public LoadNative Load { get; } = new LoadNative();
            public PropertyNative Property { get; } = new PropertyNative();
            public OutputNative Output { get; } = new OutputNative();

            public int GetBaseUnit() => BaseUnits;
        }

        internal static Root WithConnectedPlates()
        {
            var root = new Root();
            root.Geometry.PlateIds = new[] { 42, 23, 19, 42, 11 };
            return root;
        }

        public sealed class GeometryNative
        {
            public bool ZUp { get; set; }
            public int MemberReads { get; private set; }
            public int[] PlateIds { get; set; } = Array.Empty<int>();
            public int PlateInventoryReads { get; private set; }
            public bool IsZUp() => ZUp;

            public int GetPlateCount()
            {
                PlateInventoryReads++;
                return PlateIds.Length;
            }

            public void GetPlateList(ref object ids) => ids = (int[])PlateIds.Clone();

            public int GetPlateIncidence(int plate, ref object a, ref object b, ref object c, ref object d)
            {
                switch (plate)
                {
                    case 19: a = 1; b = 4; c = 2; d = 5; return 0;
                    case 42: a = 1; b = 2; c = 3; d = 0; return 0;
                    case 23: a = 1; b = 3; c = 4; d = 0; return 0;
                    case 11: a = 2; b = 4; c = 5; d = 0; return 0;
                    default: return -4001;
                }
            }

            public int GetMemberIncidence(int member, ref object start, ref object end)
            {
                MemberReads++;
                if (member != 17) return -3001;
                start = 1;
                end = 2;
                return 0;
            }

            public void GetNodeCoordinates(int node, ref object x, ref object y, ref object z)
            {
                x = node == 1 || node == 4 ? 0.0 : 4.0;
                y = node == 3 || node == 4 ? 3.0 : node == 5 ? -3.0 : 0.0;
                z = 0.0;
            }
        }

        public sealed class LoadNative
        {
            public int GetPrimaryLoadCaseCount() => 2;
            public bool GetPrimaryLoadCaseNumbers(ref object ids)
            {
                ids = new[] { 1, 2 };
                return true;
            }

            public int GetLoadCombinationCaseCount() => 0;
            public string GetLoadCaseTitle(int id) => id == 1 ? "Dead" : "Wind";
            public int GetLoadType(int id) => 0;
        }

        public sealed class PropertyNative
        {
            public double Beta { get; set; }
            public double OffsetY { get; set; } = 2;

            public double GetBetaAngle(int member) => member == 17 ? Beta : -3001;

            public int GetMemberGlobalOffSet(int member, int end, ref object x, ref object y, ref object z)
            {
                if (member != 17) return -3001;
                if (OffsetY == 0) return -6027;
                x = 0.0;
                y = OffsetY;
                z = 0.0;
                return 0;
            }
        }

        public sealed class OutputNative
        {
            public readonly List<string> Calls = new List<string>();
            public bool RejectGlobal { get; set; }
            public bool RotateGlobal { get; set; }
            public int RejectedPlate { get; set; }

            public bool GetPlateCornerForces(int plate, int joint, int loadCase, ref object values)
            {
                if ((plate != 19 && plate != 42) || joint < 1 || joint > 2 || loadCase < 1 || loadCase > 2 ||
                    !(values is double[] buffer) || buffer.Length != 6 || !buffer.All(double.IsNaN))
                    throw new InvalidOperationException("Unexpected connected plate-corner dispatch.");
                Calls.Add("plate:" + plate + ":" + joint + ":" + loadCase);
                values = plate == 19
                    ? new[] { 2d, 7d, 5d, 1d, 2d, 3d }
                    : new[] { -1d, 3d, -2d, 4d, -5d, 6d };
                return plate != RejectedPlate;
            }

            public bool GetMemberEndForces(int member, int end, int loadCase, ref object values, int axes)
            {
                if (member != 17 || end < 0 || end > 1 || loadCase < 1 || loadCase > 2 || axes < 0 || axes > 1 ||
                    !(values is double[] buffer) || buffer.Length != 6 || !buffer.All(double.IsNaN))
                    throw new InvalidOperationException("Unexpected member-end force dispatch.");
                Calls.Add(end + ":" + loadCase + ":" + axes);
                if (axes == 1 && RejectGlobal) return false;
                values = axes == 1 && RotateGlobal
                    ? new[] { (double)loadCase, -3d, 2d, 4d, -6d, 5d }
                    : new[] { (double)loadCase, 2d, 3d, 4d, 5d, 6d };
                return true;
            }
        }

        internal static void VerifyMetric()
        {
            var native = new Root();
            using (var wrapper = new OpenStaadWrapper(native))
            {
                var rows = wrapper.IdeaStatiCa.GetMemberEndForces(17, 1, new[] { 2, 1, 2 });
                if (!rows.Select(result => result.LoadCaseId).SequenceEqual(new[] { 2, 1 }) ||
                    !native.Output.Calls.SequenceEqual(new[] { "0:2:0", "0:2:1", "0:1:0", "0:1:1" }) ||
                    !(rows is IList<IdeaStatiCaMemberForcesResult> list) || !list.IsReadOnly)
                    throw new InvalidOperationException("Expected one local/global read pair per distinct case in request order.");

                var row = rows[1];
                if (row.JointId != 1 || row.MemberId != 17 || row.LoadCaseName != "Dead" ||
                    row.MemberEnd != MemberEnd.Start || row.IdeaLoadPosition != IdeaConnectionEnd.End ||
                    row.StaadMemberEndActionsGlobal.Mx != 4 || row.StaadMemberEndActionsAtJointGlobal.Mx != 10 ||
                    row.StaadMemberEndActionsAtJointGlobal.Mz != 4 || row.CombinedStaadMemberEndActions.Mz != 6 ||
                    row.InternalForces.N != -1 || row.InternalForces.Vy != -3 || row.InternalForces.Vz != 2 ||
                    row.InternalForces.My != -6 || row.ConnectionLoadEffects.My != 6 ||
                    row.SourceForceUnit != "kN" || row.SourceLengthUnit != "m" ||
                    row.ConnectedPlateIds.Count != 0 || row.PlateContributions.Count != 0 ||
                    row.MemberLocalToGlobalResidual.Fy != 0 || row.IdeaExportRoundTripResidualMemberLocal.My != 0)
                    throw new InvalidOperationException("The metric member force, offset or IDEA sign contract changed.");
                row.StaadMemberEndActionsGlobal.Mz = 99;
                if (row.CombinedStaadMemberEndActionsAtMemberEndGlobal.Mz != 6)
                    throw new InvalidOperationException("The result's force vectors share mutable storage.");
            }
        }

        internal static void VerifyConnectedPlates()
        {
            var native = WithConnectedPlates();
            using (var wrapper = new OpenStaadWrapper(native))
            {
                var rows = wrapper.IdeaStatiCa.GetMemberEndForcesWithConnectedPlateForces(17, 1, new[] { 2, 1, 2 });
                string[] calls = { "0:2:0", "0:2:1", "plate:19:1:2", "plate:42:1:2",
                    "0:1:0", "0:1:1", "plate:19:1:1", "plate:42:1:1" };
                if (!rows.Select(row => row.LoadCaseId).SequenceEqual(new[] { 2, 1 }) ||
                    !native.Output.Calls.SequenceEqual(calls) || native.Geometry.PlateInventoryReads != 1)
                    throw new InvalidOperationException("The plate inventory or case/corner dispatch changed.");

                var result = rows[1];
                if (!result.ConnectedPlateIds.SequenceEqual(new[] { 19, 42 }) ||
                    result.ContributionKind != IdeaStatiCaJointForceContributionKind.MemberEndWithSharedEdgePlates ||
                    result.PlateContributions.Any(item => item.AssignedMemberId != 17 || item.AllocationFactor != 1) ||
                    result.StaadMemberEndActionsAtJointGlobal.Mx != 10 ||
                    result.PlateCornerActionsAtJointGlobal.Fy != 10 || result.PlateCornerActionsAtJointGlobal.Mz != 9 ||
                    result.CombinedStaadMemberEndActionsGlobal.MomentVector != new Vector3D(15, 2, 13) ||
                    result.CombinedStaadMemberEndActionsAtMemberEndGlobal.MomentVector != new Vector3D(3, 2, 17) ||
                    result.CombinedStaadMemberEndActions.ForceVector != new Vector3D(2, 12, 6) ||
                    result.ConnectionLoadEffects.N != -2 || result.ConnectionLoadEffects.My != 17 ||
                    result.IdeaExportRoundTripResidualMemberLocal.MomentVector.Length != 0)
                    throw new InvalidOperationException("The full plate contribution or offset transfer changed.");

                var plate = result.PlateContributions[0];
                plate.RawGlobalActionsAtJoint.Fx = 99;
                if (plate.AllocatedGlobalActionsAtJoint.Fx != 2 || result.PlateCornerActionsAtJointGlobal.Fx != 1)
                    throw new InvalidOperationException("The plate result records share mutable storage.");

                var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 4, 0, 0));
                native.Output.Calls.Clear();
                var supplied = wrapper.IdeaStatiCa.GetMemberEndForcesWithConnectedPlateForces(beam, beam.EndNode,
                    new[] { new LoadCase(1, "Repeat", LoadCaseType.RepeatLoad) }).Single();
                if (supplied.LoadCaseName != "Repeat" || supplied.MemberEnd != MemberEnd.End ||
                    !native.Output.Calls.SequenceEqual(new[] { "1:1:0", "1:1:1", "plate:19:2:1", "plate:42:2:1" }))
                    throw new InvalidOperationException("The typed overload did not use the selected endpoint.");
            }
        }

        internal static void VerifyImperial()
        {
            var native = new Root { BaseUnits = 1 };
            native.Geometry.ZUp = true;
            native.Property.OffsetY = 0;
            native.Property.Beta = 90;
            native.Output.RotateGlobal = true;
            using (var wrapper = new OpenStaadWrapper(native))
            {
                var member = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 4, 0, 0));
                member.BetaAngle = 45;
                var result = wrapper.IdeaStatiCa.GetMemberEndForces(member, member.EndNode, new[]
                {
                    new LoadCase(1, "Supplied"), new LoadCase(1, "Ignored duplicate")
                }).Single();
                const double kN = 4.4482216152605;
                if (result.LoadCaseName != "Supplied" || result.MemberEnd != MemberEnd.End ||
                    result.IdeaLoadPosition != IdeaConnectionEnd.Begin || result.SourceForceUnit != "kip" ||
                    result.SourceLengthUnit != "in" || result.MemberBetaAngle != 90 || member.BetaAngle != 45 ||
                    result.GlobalMemberEndOffset.Length != 0 ||
                    Math.Abs(result.InternalForces.N - kN) > 1e-10 ||
                    Math.Abs(result.InternalForces.My - 6 * kN * 0.0254) > 1e-10 ||
                    Math.Abs(result.ConnectionLoadEffects.N + kN) > 1e-10 ||
                    Math.Abs(result.ConnectionLoadEffects.Mz + 5 * kN * 0.0254) > 1e-10 ||
                    Math.Abs(result.MemberLocalToGlobalResidual.Fy) > 1e-10 ||
                    (result.MemberLocalYInGlobal - new Vector3D(0, 0, 1)).Length > 1e-10 ||
                    !native.Output.Calls.SequenceEqual(new[] { "1:1:0", "1:1:1" }))
                    throw new InvalidOperationException("The imperial conversion, Z-up basis or end selection changed.");
            }
        }
    }
}
