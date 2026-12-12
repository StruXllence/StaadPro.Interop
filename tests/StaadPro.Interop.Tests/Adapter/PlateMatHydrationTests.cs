using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Adapters.Interfaces;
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
        public void PopulatePlateMatKeepsItsIdentityAndRefreshesAllModuliAndAssignments()
        {
            var native = new SupportFoundationFixture.Native();
            var target = new PlateMatSupport(17);
            var resolved = new Plate { Id = 11 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(target.Snapshot, Is.Null);
                Assert.That(target.AssignedPlateIds, Is.Empty);
                var result = wrapper.Support.PopulatePlateMatSupport(target, id => id == resolved.Id ? resolved : null);

                Assert.That(result, Is.SameAs(target));
                Assert.That(result.Direction, Is.EqualTo(FoundationSupportDirection.AllDirections));
                Assert.That(new[] { result.SubgradeModulus, result.SubgradeModulus2, result.SubgradeModulus3 },
                    Is.EqualTo(new[] { 125d, 250d, 375d }));
                Assert.That(result.PrintInfluence, Is.True);
                Assert.That(result.SpringType, Is.EqualTo(FoundationSpringType.MultiLinear));
                Assert.That(result.AssignedPlateIds, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(result.AssignedPlates.Single(), Is.SameAs(resolved));

                var prior = result.Snapshot;
                native.Values["plateSubgrade3"] = 400d;
                native.Values["plateAssignmentCount"] = 0;
                wrapper.Support.PopulatePlateMatSupport(target, _ => throw new AssertionException("Empty assignments must skip the resolver."));
                Assert.That(target.SubgradeModulus3, Is.EqualTo(400d));
                Assert.That(target.AssignedPlateIds, Is.Empty);
                Assert.That(target.AssignedPlates, Is.Empty);
                Assert.That(prior.AssignedPlates.Single(), Is.SameAs(resolved));
                Assert.That(prior.SubgradeModulus3, Is.EqualTo(375d));
            }
        }

        [Test]
        public void PopulatePlateMatPreservesTheLastSnapshotOnFailedReadsOrResolution()
        {
            var native = new SupportFoundationFixture.Native();
            var target = new PlateMatSupport(17);
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                support.PopulatePlateMatSupport(target, id => new Plate { Id = id });
                var prior = target.Snapshot;
                native.Values["plateSubgrade3"] = 400d;

                var error = new ApplicationException("Resolver failed.");
                Assert.That(Assert.Throws<ApplicationException>(() =>
                    support.PopulatePlateMatSupport(target, id => id == 11 ? new Plate { Id = id } : throw error)), Is.SameAs(error));
                Assert.That(target.Snapshot, Is.SameAs(prior));
                Assert.Throws<InvalidOperationException>(() => support.PopulatePlateMatSupport(target, id => new Plate { Id = id + 1 }));
                Assert.That(target.Snapshot, Is.SameAs(prior));

                native.Returns["GetPlateMatAssignmentList"] = new Queue<object>(new object[] { false });
                Assert.Throws<InvalidOperationException>(() => support.PopulatePlateMatSupport(target,
                    _ => throw new AssertionException("An invalid native read must skip the resolver.")));
                Assert.That(target.Snapshot, Is.SameAs(prior));
            }
        }

        [Test]
        public void PopulatePlateMatChecksArgumentsBeforeNativeAccess()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => new PlateMatSupport(0));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.PopulatePlateMatSupport(null, _ => null));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.PopulatePlateMatSupport(new PlateMatSupport(17), null));
                Assert.That(native.Calls, Is.Empty);
            }
        }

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
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllPlateMatSupports((IEnumerable<Plate>)null));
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

        [Test]
        public void ActiveGeometryReadsEachAssignedPlateAndCornerOnce()
        {
            var native = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native, Geometry = geometry }))
            {
                var mats = wrapper.Support.GetAllPlateMatSupports(wrapper.Geometry).Cast<PlateMatSupportSnapshot>().ToArray();
                Assert.That(mats, Has.Length.EqualTo(2));
                Assert.That(mats[0].AssignedPlates.Select(p => p.Id), Is.EqualTo(new[] { 11, 12 }));
                var triangle = mats[0].AssignedPlates[0];
                var quadrilateral = mats[0].AssignedPlates[1];
                Assert.That(triangle.D, Is.Null);
                Assert.That(quadrilateral.D.Id, Is.EqualTo(14));
                Assert.That(triangle.A, Is.SameAs(quadrilateral.A));
                Assert.That(triangle.A.X, Is.EqualTo(11.25));
                Assert.That(mats[1].AssignedPlates[0], Is.SameAs(triangle));
                Assert.That(geometry.PlateCalls, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11, 12, 13, 14 }));
            }
        }

        [Test]
        public void ActiveGeometryRejectsForeignAndReplacedAdaptersBeforeNativeReads()
        {
            var native = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry();
            var root = new SupportFoundationFixture.Root { Support = native, Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            using (var other = new OpenStaadWrapper(root))
            {
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllPlateMatSupports((IOSGeometry)null));
                Assert.Throws<ArgumentException>(() => wrapper.Support.GetAllPlateMatSupports(other.Geometry));
                var previous = wrapper.Geometry;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllPlateMatSupports(previous));
                Assert.That(native.Calls, Is.Empty);
                Assert.That(geometry.PlateCalls, Is.Empty);
            }
        }

        [TestCase(-4001, false)]
        [TestCase(0, true)]
        public void ActiveGeometryRejectsMissingIncidenceBeforeReadingCorners(int status, bool incomplete)
        {
            var native = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry { PlateStatus = status };
            if (incomplete)
                geometry.UnwrittenPlate = 11;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native, Geometry = geometry }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllPlateMatSupports(wrapper.Geometry));
                Assert.That(geometry.Calls, Is.Empty);
            }
        }

        [Test]
        public void ActiveGeometryRejectsRefreshDuringIncidenceRead()
        {
            var native = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native, Geometry = geometry }))
            {
                geometry.OnPlateCall = _ => wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllPlateMatSupports(wrapper.Geometry));
                Assert.That(geometry.Calls, Is.Empty);
            }
        }

        [Test]
        public void SuppliedPlateSelectionFiltersDefinitionsAndHydratesWholeMatches()
        {
            var native = new SupportFoundationFixture.Native();
            int assignmentRead = 0;
            native.ReplaceArray = (role, array) => role != "matPlates" ? array :
                (++assignmentRead == 1 ? new[] { 11, 12 } : new[] { 13, 15 });
            var assigned = new Plate { Id = 12 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var catalog = new[] { new Plate { Id = 11 }, assigned, new Plate { Id = 12 }, new Plate { Id = 13 } };
                var selection = new[] { new Plate { Id = 11 }, new Plate { Id = 11 }, null };
                var snapshot = wrapper.Support.GetPlateMatSupports(selection, catalog).Cast<PlateMatSupportSnapshot>().Single();
                Assert.That(snapshot.Id, Is.EqualTo(17));
                Assert.That(snapshot.AssignedPlateIds, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(snapshot.AssignedPlates[0], Is.SameAs(catalog[0]));
                Assert.That(snapshot.AssignedPlates[1], Is.SameAs(assigned));
                Assert.That(assignmentRead, Is.EqualTo(2));
            }
        }

        [Test]
        public void SuppliedPlateSelectionSkipsAnEmptyCatalogIntersection()
        {
            var native = new SupportFoundationFixture.Native();
            var selected = new[] { new Plate { Id = 11 } };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetPlateMatSupports(null, selected));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetPlateMatSupports(selected, null));
                Assert.That(wrapper.Support.GetPlateMatSupports(selected, new[] { new Plate { Id = 12 } }), Is.Empty);
                Assert.That(wrapper.Support.GetPlateMatSupports(Array.Empty<Plate>(), selected), Is.Empty);
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void InventoryFinishesBeforeCallingTheResolverOncePerDistinctPlate()
        {
            var native = new SupportFoundationFixture.Native();
            var resolved = new List<int>();
            var plate = new Plate { Id = 12 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var mats = wrapper.Support.GetPlateMatSupports(id =>
                {
                    Assert.That(native.Calls.Last(), Is.EqualTo("GetCountOfPlateMat"));
                    Assert.That(native.Calls.Count(call => call == "GetCountOfPlateMat"), Is.EqualTo(2));
                    resolved.Add(id);
                    return id == plate.Id ? plate : null;
                }).Cast<PlateMatSupportSnapshot>().ToArray();
                Assert.That(mats.Select(mat => mat.Id), Is.EquivalentTo(new[] { 17, 29 }));
                Assert.That(resolved, Is.EqualTo(new[] { 11, 12 }));
                foreach (var mat in mats)
                {
                    Assert.That(mat.AssignedPlateIds, Is.EqualTo(new[] { 11, 12 }));
                    Assert.That(mat.AssignedPlates.Single(), Is.SameAs(plate));
                }
            }
        }

        [Test]
        public void UnstableInventoryNeverInvokesTheCaller()
        {
            var native = new SupportFoundationFixture.Native();
            native.Returns["GetCountOfPlateMat"] = new Queue<object>(new object[] { 2, 1 });
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetPlateMatSupports(null)).ParamName,
                    Is.EqualTo("getPlateById"));
                Assert.That(native.Calls, Is.Empty);
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetPlateMatSupports(
                    _ => throw new AssertionException("The inventory has not qualified.")));
            }
        }

        [Test]
        public void InventoryRejectsTheWrongPlateIdAndStopsIfTheResolverRebinds()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetPlateMatSupports(id => new Plate { Id = id + 1 }));
                int visits = 0;
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetPlateMatSupports(id =>
                {
                    visits++;
                    wrapper.RefreshComObjects();
                    return new Plate { Id = id };
                }));
                Assert.That(visits, Is.EqualTo(1));
            }
        }

        [Test]
        public void SinglePlateMatQualifiesAssignmentsBeforeResolvingCallerObjects()
        {
            var native = new SupportFoundationFixture.Native();
            var plate = new Plate { Id = 12 };
            var resolved = new List<int>();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var mat = wrapper.Support.GetPlateMatSupport(17, id =>
                {
                    Assert.That(native.Calls, Is.EqualTo(new[] { "GetPlateMatDetail", "GetPlateMatAssignmentList", "GetPlateMatDetail" }));
                    resolved.Add(id);
                    return id == 12 ? plate : null;
                });
                Assert.That(mat.Id, Is.EqualTo(17));
                Assert.That(mat.AssignedPlateIds, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(resolved, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(mat.AssignedPlates.Single(), Is.SameAs(plate));
            }
        }

        [Test]
        public void SinglePlateMatRejectsBadArgumentsAndStopsAfterRebinding()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.Support.GetPlateMatSupport(0, _ => null));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetPlateMatSupport(17, null));
                Assert.That(native.Calls, Is.Empty);
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetPlateMatSupport(17, id => new Plate { Id = id + 1 }));

                int count = 0;
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetPlateMatSupport(17, id =>
                {
                    count++;
                    wrapper.RefreshComObjects();
                    return new Plate { Id = id };
                }));
                Assert.That(count, Is.EqualTo(1));
            }
        }

        [Test]
        public void SinglePlateMatNeverResolvesAnInvalidOrEmptyAssignmentList()
        {
            var native = new SupportFoundationFixture.Native();
            native.ReplaceArray = (role, buffer) => role == "matPlates" ? new[] { 11, 11 } : buffer;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetPlateMatSupport(17, _ => throw new Exception("Lookup must not run.")));
                native.AssignmentCount = 0;
                var mat = wrapper.Support.GetPlateMatSupport(17, _ => throw new Exception("Lookup must not run."));
                Assert.That(mat.AssignedPlateIds, Is.Empty);
                Assert.That(mat.AssignedPlates, Is.Empty);
            }
        }

    }
}
