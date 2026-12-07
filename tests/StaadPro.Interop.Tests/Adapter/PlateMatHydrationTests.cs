using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class PlateMatHydrationTests
    {
        [Test]
        public void ResolvesSparseDefinitionsAndPreservesAllReportedValuesAndAssignmentIds()
        {
            var native = new SupportFoundationFixture.Native();
            native.ReplaceArray = (role, buffer) =>
            {
                var ids = Array.CreateInstance(typeof(int), new[] { buffer.Length }, new[] { 1 });
                ids.SetValue(77, 1);
                ids.SetValue(11, 2);
                return ids;
            };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var plate = new Plate { Id = 11 };
                var mats = wrapper.Support.GetAllPlateMatSupports(new[] { plate, new Plate { Id = 11 }, null })
                    .Cast<PlateMatSupportSnapshot>().ToDictionary(mat => mat.Id);
                Assert.That(mats.Keys, Is.EquivalentTo(new[] { 17, 29 }));
                foreach (var mat in mats.Values)
                {
                    Assert.That(mat.Direction, Is.EqualTo(FoundationSupportDirection.AllDirections));
                    Assert.That(mat.SpringType, Is.EqualTo(FoundationSpringType.MultiLinear));
                    Assert.That(mat.PrintInfluence, Is.True);
                    Assert.That(new[] { mat.SubgradeModulus, mat.SubgradeModulus2, mat.SubgradeModulus3 },
                        Is.EqualTo(new[] { 125d, 250d, 375d }));
                    Assert.That(mat.AssignedPlateIds, Is.EqualTo(new[] { 77, 11 }));
                    Assert.That(mat.AssignedPlates.Single(), Is.SameAs(plate));
                }
                var indexArguments = native.Calls.Select((call, i) => new { call, Index = i })
                    .Where(item => item.call == "GetPlateMatSupportId")
                    .Select(item => native.Arguments[item.Index].Single());
                Assert.That(indexArguments, Is.EqualTo(new[] { 0, 1 }));
            }
        }

        [Test]
        public void ReadsDefinitionsWithoutResolvedPlatesAndSkipsEmptyAssignmentBuffers()
        {
            var native = new SupportFoundationFixture.Native { AssignmentCount = 0 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllPlateMatSupports(null));
                Assert.That(native.Calls, Is.Empty);
                var mats = wrapper.Support.GetAllPlateMatSupports(Array.Empty<Plate>()).Cast<PlateMatSupportSnapshot>().ToArray();
                Assert.That(mats, Has.Length.EqualTo(2));
                Assert.That(mats.All(mat => mat.AssignedPlateIds.Count == 0 && mat.AssignedPlates.Count == 0), Is.True);
                Assert.That(native.Calls, Has.No.Member("GetPlateMatAssignmentList"));
            }
        }

        [TestCase("GetPlateMatSupportId", -1)]
        [TestCase("GetPlateMatDetail", false)]
        [TestCase("GetPlateMatAssignmentList", false)]
        public void RejectsNativeFailures(string operation, object value)
        {
            var native = new SupportFoundationFixture.Native();
            native.Returns[operation] = new Queue<object>(new[] { value });
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllPlateMatSupports(Array.Empty<Plate>()));
        }

        [Test]
        public void RejectsDefinitionChangesAndUnwrittenAssignmentIds()
        {
            var native = new SupportFoundationFixture.Native();
            native.OnCall = call =>
            {
                if (call == "GetPlateMatAssignmentList")
                    native.Values["plateSubgrade2"] = 25.0;
            };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllPlateMatSupports(Array.Empty<Plate>()));
                native.OnCall = null;
                native.ReplaceArray = (_, buffer) => new int[buffer.Length];
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllPlateMatSupports(Array.Empty<Plate>()));
            }
        }
    }
}
