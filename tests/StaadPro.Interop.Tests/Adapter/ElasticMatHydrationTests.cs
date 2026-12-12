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
    public sealed class ElasticMatHydrationTests
    {
        [Test]
        public void PopulateElasticMatKeepsTheTargetAndReplacesVerifiedDefinitionAndAssignments()
        {
            var native = new SupportFoundationFixture.Native();
            var target = new ElasticMatSupport(4);
            var node = new Node { Id = 11 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(target.Snapshot, Is.Null);
                Assert.That(target.AssignedNodes, Is.Empty);
                Assert.That(wrapper.Support.PopulateElasticMatSupport(target, id => id == node.Id ? node : null), Is.SameAs(target));
                Assert.That(target.AssignedNodeIds, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(target.AssignedNodes.Single(), Is.SameAs(node));
                Assert.That(target.Direction, Is.EqualTo(StaadPro.Interop.Enums.FoundationSupportDirection.YOnly));
                Assert.That(target.SubgradeModulus, Is.EqualTo(125d));
                Assert.That(target.PrintInfluence, Is.True);
                Assert.That(target.SpringType, Is.EqualTo(target.Snapshot.Definition.SpringType));

                var previous = target.Snapshot;
                native.Values["subgrade"] = 175d;
                native.AssignmentCount = 0;
                Assert.That(wrapper.Support.PopulateElasticMatSupport(target,
                    _ => throw new AssertionException("An empty assignment must not call the resolver.")), Is.SameAs(target));
                Assert.That(target.SubgradeModulus, Is.EqualTo(175d));
                Assert.That(target.AssignedNodeIds, Is.Empty);
                Assert.That(target.AssignedNodes, Is.Empty);
                Assert.That(previous.AssignedNodes.Single(), Is.SameAs(node));
                Assert.That(previous.Definition.SubgradeModulus, Is.EqualTo(125d));
            }
        }

        [Test]
        public void PopulateElasticMatPreservesThePreviousSnapshotOnReadOrResolverFailure()
        {
            var native = new SupportFoundationFixture.Native();
            var target = new ElasticMatSupport(4);
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                support.PopulateElasticMatSupport(target, id => new Node { Id = id });
                var previous = target.Snapshot;
                native.Values["subgrade"] = 175d;

                var failure = new ApplicationException("Resolver failed.");
                Assert.That(Assert.Throws<ApplicationException>(() =>
                    support.PopulateElasticMatSupport(target, id => id == 11 ? new Node { Id = id } : throw failure)), Is.SameAs(failure));
                Assert.That(target.Snapshot, Is.SameAs(previous));
                Assert.Throws<InvalidOperationException>(() =>
                    support.PopulateElasticMatSupport(target, id => new Node { Id = id + 1 }));
                Assert.That(target.Snapshot, Is.SameAs(previous));

                native.Returns["GetElasticMatAssignmentList"] = new Queue<object>(new object[] { false });
                Assert.Throws<InvalidOperationException>(() => support.PopulateElasticMatSupport(target,
                    _ => throw new AssertionException("An invalid native read must not call the resolver.")));
                Assert.That(target.Snapshot, Is.SameAs(previous));
            }
        }

        [Test]
        public void PopulateElasticMatChecksArgumentsBeforeAccessingOpenStaad()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => new ElasticMatSupport(0));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.PopulateElasticMatSupport(null, _ => null));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.PopulateElasticMatSupport(new ElasticMatSupport(4), null));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void UsesOneProjectionPerDistinctSupportAndKeepsUnmatchedAssignmentIds()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var first = new Node { Id = 11 };
                var results = wrapper.Support.GetAllElasticMatSupports(new[] { null, first, new Node { Id = 11 } }, new[] { 7, 4, 7 });
                Assert.That(results.Select(support => support.Id), Is.EquivalentTo(new[] { 4, 7 }));
                foreach (var result in results.Cast<ElasticMatSupportSnapshot>())
                {
                    Assert.That(result.Definition.SubgradeModulus, Is.EqualTo(125.0));
                    Assert.That(result.Definition.AssignedNodeCount, Is.EqualTo(2));
                    Assert.That(result.AssignedNodeIds, Is.EqualTo(new[] { 11, 12 }));
                    Assert.That(result.AssignedNodes.Single(), Is.SameAs(first));
                }
                Assert.That(native.Calls, Is.EqualTo(new[]
                {
                    "GetElasticMatDetail", "GetElasticMatAssignmentList", "GetElasticMatDetail",
                    "GetElasticMatDetail", "GetElasticMatAssignmentList", "GetElasticMatDetail"
                }));
            }
        }

        [Test]
        public void ValidatesTheSelectionBeforeCallingNative()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(wrapper.Support.GetAllElasticMatSupports(Array.Empty<Node>(), Array.Empty<int>()), Is.Empty);
                var error = Assert.Throws<ArgumentOutOfRangeException>(() =>
                    wrapper.Support.GetAllElasticMatSupports(Array.Empty<Node>(), new[] { 4, 0 }));
                Assert.That(error.ParamName, Is.EqualTo("emSupportIds"));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void HydratesDistinctAssignedNodesOnceAndKeepsNativeOrder()
        {
            var geometry = new SupportFoundationFixture.NodeGeometry();
            var root = new SupportFoundationFixture.Root { Support = new SupportFoundationFixture.Native(), Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var mats = wrapper.Support.GetAllElasticMatSupports(wrapper.Geometry, new[] { 7, 4, 7 })
                    .Cast<ElasticMatSupportSnapshot>().ToDictionary(mat => mat.Id);
                Assert.That(mats.Keys, Is.EquivalentTo(new[] { 4, 7 }));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(mats[4].AssignedNodeIds, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(mats[4].AssignedNodes.Select(node => node.X), Is.EqualTo(new[] { 11.25, 12.25 }));
                Assert.That(mats[4].AssignedNodes.Select(node => node.Z), Is.EqualTo(new[] { 0d, 0d }));
                Assert.That(mats[4].AssignedNodes[0], Is.SameAs(mats[7].AssignedNodes[0]));
            }
        }

        [Test]
        public void RejectsForeignOrReplacedGeometryAndMakesNoNativeCallsForEmptyIds()
        {
            var support = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry();
            var root = new SupportFoundationFixture.Root { Support = support, Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            using (var foreign = new OpenStaadWrapper(root))
            {
                Assert.Throws<ArgumentException>(() => wrapper.Support.GetAllElasticMatSupports(foreign.Geometry, new[] { 4 }));
                Assert.That(wrapper.Support.GetAllElasticMatSupports(wrapper.Geometry, Array.Empty<int>()), Is.Empty);
                var stale = wrapper.Geometry;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllElasticMatSupports(stale, new[] { 4 }));
                Assert.That(support.Calls, Is.Empty);
                Assert.That(geometry.Calls, Is.Empty);
            }
        }

        [Test]
        public void RejectsUnwrittenCoordinatesWithoutReturningPartialResults()
        {
            var support = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry { UnwrittenNode = 12 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = support, Geometry = geometry }))
            {
                var error = Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Support.GetAllElasticMatSupports(wrapper.Geometry, new[] { 4, 7 }));
                Assert.That(error.Message, Does.Contain("GetNodeCoordinates Z"));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(support.Calls.Count(call => call == "GetElasticMatAssignmentList"), Is.EqualTo(1));
            }
        }

        [Test]
        public void DetectsRebindingDuringNativeCoordinateHydration()
        {
            var geometry = new SupportFoundationFixture.NodeGeometry();
            var root = new SupportFoundationFixture.Root { Support = new SupportFoundationFixture.Native(), Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                geometry.OnCall = _ => wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllElasticMatSupports(wrapper.Geometry, new[] { 4 }));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11 }));
            }
        }

        [Test]
        public void NativeRejectionIdentifiesTheDefinitionAndStops()
        {
            var native = new SupportFoundationFixture.Native();
            native.Returns["GetElasticMatAssignmentList"] = new Queue<object>(new object[] { false });
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var error = Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Support.GetAllElasticMatSupports(Array.Empty<Node>(), new[] { 4, 6 }));
                Assert.That(error.Message, Does.Contain("elastic mat 4").And.Contain("NativeFailure"));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetElasticMatDetail", "GetElasticMatAssignmentList" }));
            }
        }

        [Test]
        public void ChangingMatDetailsPreventPublishingAssignments()
        {
            var native = new SupportFoundationFixture.Native();
            native.OnCall = name =>
            {
                if (name == "GetElasticMatAssignmentList") native.Values["subgrade"] = 150.0;
            };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var error = Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Support.GetAllElasticMatSupports(Array.Empty<Node>(), new[] { 4 }));
                Assert.That(error.Message, Does.Contain("StateChanged"));
            }
        }

        [Test]
        public void BatchQualifiesEveryDefinitionAndResolvesEachAssignedNodeOnce()
        {
            var native = new SupportFoundationFixture.Native { AssignmentCount = 3 };
            native.ReplaceArray = (key, buffer) => key == "matNodes" ? new[] { 11, 11, 12 } : buffer;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var node = new Node { Id = 11 };
                var visits = new List<int>();
                var mats = wrapper.Support.GetElasticMatSupports(new[] { 7, 4, 7 }, id =>
                {
                    Assert.That(native.Calls, Is.EqualTo(new[]
                    {
                        "GetElasticMatDetail", "GetElasticMatAssignmentList", "GetElasticMatDetail",
                        "GetElasticMatDetail", "GetElasticMatAssignmentList", "GetElasticMatDetail"
                    }));
                    visits.Add(id);
                    return id == 11 ? node : null;
                });
                Assert.That(mats.Select(mat => mat.Id), Is.EquivalentTo(new[] { 7, 4 }));
                Assert.That(visits, Is.EqualTo(new[] { 11, 12 }));
                foreach (var mat in mats.Cast<ElasticMatSupportSnapshot>())
                {
                    Assert.That(mat.AssignedNodeIds, Is.EqualTo(new[] { 11, 11, 12 }));
                    Assert.That(mat.AssignedNodes, Is.EqualTo(new[] { node, node }));
                }
            }
        }

        [Test]
        public void BatchRejectsInvalidArgumentsBeforeMakingNativeRequests()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Func<int, Node> resolve = _ => throw new AssertionException("Unexpected lookup.");
                Assert.That(wrapper.Support.GetElasticMatSupports(Array.Empty<int>(), resolve), Is.Empty);
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetElasticMatSupports(null, resolve));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetElasticMatSupports(new[] { 4 }, null));
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.Support.GetElasticMatSupports(new[] { 4, 0 }, resolve));
                Assert.Throws<ArgumentException>(() => wrapper.Support.GetElasticMatSupports(Enumerable.Repeat(4, 100001), resolve));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void BatchSkipsResolutionIfALaterDefinitionFails()
        {
            var native = new SupportFoundationFixture.Native();
            native.Returns["GetElasticMatAssignmentList"] = new Queue<object>(new object[] { true, false });
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var exception = Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetElasticMatSupports(
                    new[] { 4, 7 }, _ => throw new AssertionException("Unexpected lookup.")));
                Assert.That(exception.Message, Does.Contain("elastic mat 7"));
            }
        }

        [Test]
        public void SingleMatQualifiesNativeDataBeforeResolvingDistinctAssignedNodes()
        {
            var native = new SupportFoundationFixture.Native { AssignmentCount = 3 };
            native.ReplaceArray = (key, buffer) => key == "matNodes" ? new[] { 11, 11, 12 } : buffer;
            var first = new Node { Id = 11 };
            var resolved = new List<int>();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var mat = wrapper.Support.GetElasticMatSupport(4, id =>
                {
                    Assert.That(native.Calls, Is.EqualTo(new[] { "GetElasticMatDetail", "GetElasticMatAssignmentList", "GetElasticMatDetail" }));
                    resolved.Add(id);
                    return id == 11 ? first : null;
                });
                Assert.That(mat.Id, Is.EqualTo(4));
                Assert.That(mat.AssignedNodeIds, Is.EqualTo(new[] { 11, 11, 12 }));
                Assert.That(resolved, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(mat.AssignedNodes, Is.EqualTo(new[] { first, first }));
            }
        }

        [Test]
        public void SingleMatRejectsInvalidArgumentsAndResolverResults()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.Support.GetElasticMatSupport(0, _ => null));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetElasticMatSupport(4, null));
                Assert.That(native.Calls, Is.Empty);
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetElasticMatSupport(4, id => new Node { Id = id + 1 }));

                var failure = new InvalidOperationException("Lookup failed.");
                Assert.That(Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Support.GetElasticMatSupport(4, _ => throw failure)), Is.SameAs(failure));
            }
        }

        [Test]
        public void SingleMatSkipsResolutionForNativeRejectionAndStopsAfterRebinding()
        {
            var native = new SupportFoundationFixture.Native();
            native.Returns["GetElasticMatAssignmentList"] = new Queue<object>(new object[] { false });
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var visits = new List<int>();
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetElasticMatSupport(4, id =>
                {
                    visits.Add(id);
                    return null;
                }));
                Assert.That(visits, Is.Empty);

                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetElasticMatSupport(4, id =>
                {
                    visits.Add(id);
                    wrapper.RefreshComObjects();
                    return new Node { Id = id };
                }));
                Assert.That(visits, Is.EqualTo(new[] { 11 }));
            }
        }

    }
}
