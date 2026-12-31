using System;
using System.Collections.Generic;
using System.Linq;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Adapters.Models;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Models;

namespace PackageVerification
{
    // Managed stand-in shared by the test suite and the installed NuGet consumer.
    public static class IdeaStatiCaConnectivityFixture
    {
        public sealed class Root
        {
            public GeometryNative Geometry { get; } = new GeometryNative();
            public object Load { get; } = new object();
            public object Output { get; } = new object();
        }

        public sealed class GeometryNative
        {
            public int[] PlateIds { get; set; } = new[] { 42, 23, 19, 42, 11 };
            public int MemberReads { get; private set; }
            public int PlateReads { get; private set; }

            private readonly Dictionary<int, int[]> incidence = new Dictionary<int, int[]>
            {
                [42] = new[] { 1, 2, 3, 0 },
                [23] = new[] { 1, 3, 4, 0 },
                [19] = new[] { 1, 4, 2, 5 },
                [11] = new[] { 2, 4, 6, 0 }
            };

            public int GetMemberIncidence(int member, ref object start, ref object end)
            {
                MemberReads++;
                if (member != 17)
                    return -3001;
                start = 1;
                end = 2;
                return 0;
            }

            public int GetPlateCount()
            {
                PlateReads++;
                return PlateIds.Length;
            }

            public void GetPlateList(ref object plates) => plates = (int[])PlateIds.Clone();

            public int GetPlateIncidence(int plate, ref object a, ref object b, ref object c, ref object d)
            {
                int[] nodes = incidence[plate];
                a = nodes[0]; b = nodes[1]; c = nodes[2]; d = nodes[3];
                return 0;
            }

            public void GetNodeCoordinates(int node, ref object x, ref object y, ref object z)
            {
                x = (double)node;
                y = node == 1 || node == 2 ? 0.0 : 1.0;
                z = 0.0;
            }
        }

        internal static void Verify()
        {
            var native = new Root();
            using (var wrapper = new OpenStaadWrapper(native))
            {
                IOpenStaadIdeaStatiCaAdapter idea = wrapper.IdeaStatiCa;
                var byNumber = idea.GetPlatesConnectedToMember(memberNumber: 17);
                var adapter = new OpenStaadIdeaStatiCaAdapter(wrapper);
                var reversed = new Beam(17, new Node(2, 2, 0, 0), new Node(1, 1, 0, 0));
                var byBeam = adapter.GetPlatesConnectedToMember(member: reversed);
                int[] expected = { 19, 42 };
                if (!byNumber.Select(plate => plate.Id).SequenceEqual(expected) ||
                    !byBeam.Select(plate => plate.Id).SequenceEqual(expected) ||
                    native.Geometry.MemberReads != 1 || native.Geometry.PlateReads != 2 ||
                    byNumber[0].C.Id != 2 || byNumber[1].D != null ||
                    !(byNumber is IList<Plate> list) || !list.IsReadOnly)
                    throw new InvalidOperationException("The IDEA StatiCa query did not preserve endpoint incidence, ordering or snapshot shape.");

                native.Geometry.PlateIds = Array.Empty<int>();
                if (idea.GetPlatesConnectedToMember(reversed).Count != 0 || byNumber.Count != 2)
                    throw new InvalidOperationException("A later plate inventory changed the earlier result.");
            }
        }
    }
}
