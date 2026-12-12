using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Enums.Support;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class NodalSupportHydrationTests
    {
        [Test]
        public void SupportNodeReaderHydratesDistinctAssignmentsWithoutReadingSupportDefinitions()
        {
            var support = new SupportFoundationFixture.Native
            {
                NodeCount = 3,
                ReplaceArray = (key, buffer) => key == "nodes" ? new[] { 11, 11, 13 } : buffer
            };
            var geometry = new SupportFoundationFixture.NodeGeometry();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = support, Geometry = geometry }))
            {
                var nodes = wrapper.Support.GetAllSupportNodes(wrapper.Geometry, 1);
                Assert.That(nodes.Select(node => node.Id), Is.EquivalentTo(new[] { 11, 13 }));
                Assert.That(nodes.Single(node => node.Id == 13).X, Is.EqualTo(13.25));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11, 13 }));
                Assert.That(support.Calls, Is.EqualTo(new[] { "GetSupportCount", "GetSupportNodes", "GetSupportCount" }));
                Assert.That(support.Threads, Is.All.EqualTo(System.Threading.Thread.CurrentThread.ManagedThreadId));
            }
        }

        [Test]
        public void SupportNodeReaderRejectsInvalidArgumentsBeforeNativeCalls()
        {
            var support = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = support, Geometry = geometry }))
            using (var other = new OpenStaadWrapper(new SupportFoundationFixture.Root { Geometry = geometry }))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.Support.GetAllSupportNodes(wrapper.Geometry, 0));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllSupportNodes(null, 1));
                Assert.Throws<ArgumentException>(() => wrapper.Support.GetAllSupportNodes(other.Geometry, 1));
                Assert.That(support.Calls, Is.Empty);
                Assert.That(geometry.Calls, Is.Empty);
            }
        }

        [Test]
        public void SupportNodeReaderStopsOnUnwrittenCoordinatesAndReturnsEmptyForNoAssignments()
        {
            var support = new SupportFoundationFixture.Native { NodeCount = 1 };
            var geometry = new SupportFoundationFixture.NodeGeometry { UnwrittenNode = 11 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = support, Geometry = geometry }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllSupportNodes(wrapper.Geometry, 1));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11 }));
                geometry.Calls.Clear();
                support.NodeCount = 0;
                Assert.That(wrapper.Support.GetAllSupportNodes(wrapper.Geometry, 1), Is.Empty);
                Assert.That(geometry.Calls, Is.Empty);
            }
        }

        [Test]
        public void SupportNodeReaderRejectsAChangingInventoryBeforeHydration()
        {
            var support = new SupportFoundationFixture.Native();
            support.Returns["GetSupportCount"] = new Queue<object>(new object[] { 2, 1 });
            var geometry = new SupportFoundationFixture.NodeGeometry();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = support, Geometry = geometry }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllSupportNodes(wrapper.Geometry, 1));
                Assert.That(geometry.Calls, Is.Empty);
            }
        }

        [Test]
        public void SlotRestraintConversionPreservesAllSixDegreePositions()
        {
            var restraints = new SlotBaseRestraints(17, SlotDofRestraint.Released, SlotDofRestraint.Spring(12.25),
                SlotDofRestraint.Fixed, SlotDofRestraint.Spring(14.5), SlotDofRestraint.Fixed, SlotDofRestraint.Released);
            var definition = FixedButSupportDefinition.FromSlotRestraints(restraints);
            Assert.That(definition.ToReleaseFlags().ToDoubleArray(), Is.EqualTo(new[] { 1d, 0, 0, 0, 0, 1 }));
            Assert.That(definition.ToSpringConstants().ToArray(), Is.EqualTo(new[] { 0d, 12.25, 0, 14.5, 0, 0 }));
            var copy = definition.ToReleaseFlags();
            copy.Mz = false;
            Assert.That(definition.ToReleaseFlags().Mz, Is.True);
            Assert.Throws<ArgumentNullException>(() => FixedButSupportDefinition.FromSlotRestraints(null));
        }


        [Test]
        public void GroupsByWrittenReferenceAndPreservesNativeAssignmentOrder()
        {
            var native = new SupportFoundationFixture.Native { NodeCount = 5 };
            native.NodalTypes[13] = (int)SupportType.ElasticMat;
            native.NodalTypes[14] = (int)SupportType.EnforcedBut;
            native.NodalDefinitions[14] = 6;
            var first = new Node { Id = 11 };
            var second = new Node { Id = 12 };
            var enforced = new Node { Id = 14 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var result = wrapper.Support.GetAllNodalSupports(new[]
                {
                    enforced, second, null, first, new Node { Id = 12 }, new Node { Id = 13 }, new Node { Id = 99 }
                }).Cast<NodalSupportSnapshot>().ToArray();
                Assert.That(result.Select(item => item.Id), Is.EqualTo(new[] { 4, 6 }));
                Assert.That(result[0].AssignedNodes[0], Is.SameAs(first));
                Assert.That(result[0].AssignedNodes[1], Is.SameAs(second));
                Assert.That(result[0].NodeInformation.Select(item => item.NodeId), Is.EqualTo(new[] { 11, 12 }));
                Assert.That(result[0].NodeInformation[0].Fx.State, Is.EqualTo(SupportDofState.Spring));
                Assert.That(result[0].NodeInformation[0].Fx.SpringStiffness, Is.EqualTo(0.25));
                Assert.That(result[1].Type, Is.EqualTo(SupportType.EnforcedBut));
                Assert.That(result[1].AssignedNodes.Single(), Is.SameAs(enforced));
                Assert.That(native.Calls.Count(call => call == "GetSupportInformationEx"), Is.EqualTo(3));
            }
        }

        [Test]
        public void SuppliedNodeQueryKeepsTheFirstSelectedNodeAndUsesTheQualifiedInventory()
        {
            var native = new SupportFoundationFixture.Native();
            var node = new Node { Id = 11 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetNodalSupports(null)).ParamName, Is.EqualTo("forNodes"));
                Assert.That(wrapper.Support.GetNodalSupports(Array.Empty<Node>()), Is.Empty);
                Assert.That(native.Calls, Is.Empty);

                var snapshot = wrapper.Support.GetNodalSupports(new[] { new Node { Id = 99 }, node, new Node { Id = node.Id } })
                    .Cast<NodalSupportSnapshot>().Single();
                Assert.That(snapshot.AssignedNodes.Single(), Is.SameAs(node));
                Assert.That(snapshot.NodeInformation.Single().NodeId, Is.EqualTo(11));
                Assert.That(native.Calls.Count(method => method == "GetSupportInformationEx"), Is.EqualTo(1));
            }
        }

        [Test]
        public void EmptyInputDoesNotDispatchAndNullIsRejected()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(wrapper.Support.GetAllNodalSupports(new[] { null, new Node() }), Is.Empty);
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllNodalSupports((IEnumerable<Node>)null));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [TestCase("nodalReference", 0)]
        [TestCase("nodalTypeOutput", 5)]
        public void RejectsUnqualifiedReferenceOrType(string output, int value)
        {
            var native = new SupportFoundationFixture.Native();
            native.Values[output] = value;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllNodalSupports(new[] { new Node { Id = 11 } }));
            }
        }

        [Test]
        public void GeometryHydratesOnlyQualifiedOrdinarySupportNodesInNativeOrder()
        {
            var support = new SupportFoundationFixture.Native { NodeCount = 3 };
            support.NodalTypes[12] = (int)SupportType.ElasticMat;
            var geometry = new SupportFoundationFixture.NodeGeometry();
            var root = new SupportFoundationFixture.Root { Support = support, Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var results = wrapper.Support.GetAllNodalSupports(wrapper.Geometry);
                var snapshot = (NodalSupportSnapshot)results.Single();
                Assert.That(snapshot.Id, Is.EqualTo(4));
                Assert.That(snapshot.AssignedNodes.Select(n => n.Id), Is.EqualTo(new[] { 11, 13 }));
                Assert.That(snapshot.AssignedNodes.Select(n => n.X), Is.EqualTo(new[] { 11.25, 13.25 }));
                Assert.That(snapshot.AssignedNodes.Select(n => n.Y), Is.EqualTo(new[] { -5.5, -6.5 }));
                Assert.That(snapshot.NodeInformation.Select(info => info.NodeId), Is.EqualTo(new[] { 11, 13 }));
                Assert.That(results.Single(), Is.SameAs(snapshot));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11, 13 }));
            }
        }

        [Test]
        public void GeometryOverloadRejectsNullForeignAndReplacedAdaptersBeforeNativeReads()
        {
            var support = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry();
            var root = new SupportFoundationFixture.Root { Support = support, Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            using (var another = new OpenStaadWrapper(root))
            {
                var previous = wrapper.Geometry;
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllNodalSupports((IOSGeometry)null));
                Assert.Throws<ArgumentException>(() => wrapper.Support.GetAllNodalSupports(another.Geometry));
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllNodalSupports(previous));
                Assert.That(support.Calls, Is.Empty);
                Assert.That(geometry.Calls, Is.Empty);
            }
        }

        [Test]
        public void GeometryOverloadRejectsAnUnwrittenCoordinateBeforeReturningAnyResults()
        {
            var support = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry { UnwrittenNode = 12 };
            var root = new SupportFoundationFixture.Root { Support = support, Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var error = Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllNodalSupports(wrapper.Geometry));
                Assert.That(error.Message, Does.Contain("GetNodeCoordinates Z"));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11, 12 }));
            }
        }

        [Test]
        public void GeometryOverloadDetectsRefreshDuringCoordinateLookup()
        {
            var support = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry();
            var root = new SupportFoundationFixture.Root { Support = support, Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                geometry.OnCall = _ => wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetAllNodalSupports(wrapper.Geometry));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11 }));
            }
        }

        [Test]
        public void GeometryOverloadRechecksEmptySupportInventoryWithoutReadingCoordinates()
        {
            var support = new SupportFoundationFixture.Native { NodeCount = 0 };
            var geometry = new SupportFoundationFixture.NodeGeometry();
            var root = new SupportFoundationFixture.Root { Support = support, Geometry = geometry };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                Assert.That(wrapper.Support.GetAllNodalSupports(wrapper.Geometry), Is.Empty);
                Assert.That(support.Calls, Is.EqualTo(new[] { "GetSupportCount", "GetSupportCount" }));
                Assert.That(geometry.Calls, Is.Empty);
            }
        }

        [Test]
        public void FilterPreservesMatchingSuppliedNodeObjectsAndComparer()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var first = new Node(11, 3, 5, 6);
                var another = new Node(11, 4, 5, 6);
                var supplied = new HashSet<Node>(new ByReference()) { first, another, new Node { Id = 22 }, new Node(), null };
                var result = wrapper.Support.GetSupportedNodes(supplied, nThreads: 2);

                Assert.That(result.Count, Is.EqualTo(2));
                Assert.That(result.Contains(first) && result.Contains(another), Is.True);
                Assert.That(result.Comparer, Is.SameAs(supplied.Comparer));
                Assert.That(first.X, Is.EqualTo(3));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportCount", "GetSupportNodes", "GetSupportCount" }));
            }
        }

        [Test]
        public void FilterValidatesRequestsAndRejectsAnUnstableNativeInventory()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var nodes = new HashSet<Node>();
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetSupportedNodes(null, 1));
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.Support.GetSupportedNodes(nodes, 0));
                Assert.That(wrapper.Support.GetSupportedNodes(nodes, 1), Is.Empty);
                Assert.That(native.Calls, Is.Empty);

                nodes.Add(new Node { Id = 11 });
                native.Returns["GetSupportCount"] = new Queue<object>(new object[] { 2, 3 });
                var error = Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupportedNodes(nodes, 1));
                Assert.That(error.Message, Does.Contain("StateChanged"));
            }
        }

        [Test]
        public void GetSupportNodesReturnsOriginalObjectsAndRetainsTheInputComparer()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var first = new Node(11, 1, 2, 3);
                var sameId = new Node(11, 3, 2, 1);
                var nodes = new HashSet<Node>(new ByReference()) { first, sameId, new Node { Id = 90 }, null };

                var result = wrapper.Support.GetSupportNodes(nodes);

                Assert.That(result, Is.EquivalentTo(new[] { first, sameId }));
                Assert.That(result.Contains(first) && result.Contains(sameId), Is.True);
                Assert.That(result.Comparer, Is.SameAs(nodes.Comparer));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportCount", "GetSupportNodes", "GetSupportCount" }));
            }
        }

        [Test]
        public void GetSupportNodesQualifiesTheRequestedSetAndRejectsAnUnstableInventory()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var error = Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetSupportNodes((HashSet<Node>)null));
                Assert.That(error.ParamName, Is.EqualTo("allNodes"));
                Assert.That(wrapper.Support.GetSupportNodes(new HashSet<Node>()), Is.Empty);
                Assert.That(native.Calls, Is.Empty);

                native.Returns["GetSupportCount"] = new Queue<object>(new object[] { 2, 3 });
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupportNodes(new HashSet<Node> { new Node { Id = 11 } }));
            }
        }

        [Test]
        public void GeometrySupportNodesHydratesOnlyTheReportedDistinctNodes()
        {
            var native = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native, Geometry = geometry }))
            {
                var nodes = wrapper.Support.GetSupportNodes(wrapper.Geometry);
                Assert.That(nodes.Select(node => node.Id), Is.EquivalentTo(new[] { 11, 12 }));
                Assert.That(nodes.Single(node => node.Id == 11).X, Is.EqualTo(11.25));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11, 12 }));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportCount", "GetSupportNodes", "GetSupportCount" }));
            }
        }

        [Test]
        public void GeometrySupportNodesRejectsAReplacedBindingAndUnwrittenCoordinates()
        {
            var native = new SupportFoundationFixture.Native();
            var geometry = new SupportFoundationFixture.NodeGeometry { UnwrittenNode = 12 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native, Geometry = geometry }))
            {
                var stale = wrapper.Geometry;
                wrapper.RefreshComObjects();
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetSupportNodes((IOSGeometry)null));
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupportNodes(stale));
                Assert.That(native.Calls, Is.Empty);
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupportNodes(wrapper.Geometry));
                Assert.That(geometry.Calls, Is.EqualTo(new[] { 11, 12 }));
            }
        }

        private sealed class ByReference : IEqualityComparer<Node>
        {
            public bool Equals(Node x, Node y) => ReferenceEquals(x, y);
            public int GetHashCode(Node value) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);
        }

        [Test]
        public void RejectsConflictingTypesForTheSameReportedDefinition()
        {
            var native = new SupportFoundationFixture.Native();
            native.NodalTypes[12] = (int)SupportType.Fixed;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var error = Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Support.GetAllNodalSupports(new[] { new Node { Id = 11 }, new Node { Id = 12 } }));
                Assert.That(error.Message, Does.Contain("conflicting types"));
            }
        }
    }
}
