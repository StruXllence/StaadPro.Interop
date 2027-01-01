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

        public sealed class GeometryNative
        {
            public bool ZUp { get; set; }
            public int MemberReads { get; private set; }
            public bool IsZUp() => ZUp;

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
                x = node == 1 ? 0.0 : 4.0;
                y = 0.0;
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
