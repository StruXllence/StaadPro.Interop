using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class CombinedSupportTests
    {
        [Test]
        public void MatchesSelectionsByIdAndPreservesFullPlateAssignmentsAndDistinctFamilies()
        {
            var native = new SupportFoundationFixture.Native();
            native.NodalDefinitions[11] = 17;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var node = new Node { Id = 11 };
                var catalogPlate = new Plate { Id = 11 };
                var result = wrapper.Support.GetAllSupports(new[] { node, new Node { Id = 11 }, new Node { Id = 99 } },
                    new[] { new Plate { Id = 12 } }, new[] { catalogPlate, new Plate { Id = 11 } }).ToArray();

                Assert.That(result, Has.Length.EqualTo(3));
                var nodal = (NodalSupportSnapshot)result[0];
                Assert.That(nodal.Id, Is.EqualTo(17));
                Assert.That(nodal.AssignedNodes.Single(), Is.SameAs(node));

                var mats = result.Skip(1).Cast<PlateMatSupportSnapshot>().ToArray();
                Assert.That(mats.Select(mat => mat.Id), Is.EquivalentTo(new[] { 17, 29 }));
                foreach (var mat in mats)
                {
                    Assert.That(mat.AssignedPlateIds, Is.EqualTo(new[] { 11, 12 }));
                    Assert.That(mat.AssignedPlates.Single(), Is.SameAs(catalogPlate));
                }
            }
        }

        [Test]
        public void ValidatesInputsAndSkipsInventoriesWithoutSelectedIds()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var nodes = Array.Empty<Node>();
                var plates = new Plate[] { null, new Plate() };
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllSupports(null, plates, plates));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllSupports(nodes, null, plates));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllSupports(nodes, plates, null));
                Assert.That(wrapper.Support.GetAllSupports(nodes, plates, plates), Is.Empty);
                Assert.That(native.Calls, Is.Empty);

                Assert.That(wrapper.Support.GetAllSupports(new[] { new Node { Id = 11 } }, plates, plates).Single(),
                    Is.TypeOf<NodalSupportSnapshot>());
                Assert.That(native.Calls, Has.No.Member("GetCountOfPlateMat"));
                native.Calls.Clear();
                Assert.That(wrapper.Support.GetAllSupports(nodes, new[] { new Plate { Id = 80 } }, plates), Is.Empty);
                Assert.That(native.Calls, Has.No.Member("GetSupportCount"));
                Assert.That(native.Calls, Has.Member("GetCountOfPlateMat"));
            }
        }

        [Test]
        public void AFailedPlateReadThrowsBeforeReturningACombinedSnapshot()
        {
            var native = new SupportFoundationFixture.Native();
            native.Returns["GetPlateMatAssignmentList"] = new Queue<object>(new object[] { false });
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var plates = new[] { new Plate { Id = 11 } };
                var error = Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Support.GetAllSupports(new[] { new Node { Id = 11 } }, plates, plates));
                Assert.That(error.Message, Does.Contain("GetPlateMatAssignmentList"));
                Assert.That(native.Calls, Has.Member("GetSupportInformationEx"));
            }
        }
    }
}
