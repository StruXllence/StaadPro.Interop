using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Adapters.Models;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Interfaces;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public class PlatePointStressAndSupportAssignmentTests
    {
        private const string PointOperation = "GetPlateStressAtPoint";
        private const string AssignmentOperation = "AssignSupportToNode";

        [Test]
        public void PlatePointStressPreservesCoordinateOrderAndOwnsTheReturnedPacket()
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new OutputWorkflowFixture.Root { Output = native }))
            {
                var adapter = new OSOutputAdapter(wrapper);
                var result = adapter.GetPlateStressAtPoint(17, 8, new Node(35, 1, 2, 3), new Node(36, 4, 5, 6));

                Assert.That(native.Calls, Is.EqualTo(new[] { PointOperation }));
                object[] args = native.Arguments.Single();
                Assert.That(args[0], Is.EqualTo(17));
                Assert.That(args[1], Is.EqualTo(8));
                Assert.That(args[2], Is.EqualTo(new[] { 1d, 2d, 3d }));
                Assert.That(args[3], Is.EqualTo(new[] { 4d, 5d, 6d }));
                Assert.That(result.Raw, Is.EqualTo(Enumerable.Range(0, 32).Select(value => value + 1.25)));

                result.Raw[2] = 100;
                ((double[])native.Arrays["platePointStress"])[2] = 200;
                Assert.That(result.TopMax, Is.EqualTo(3.25));
                Assert.That(result.CombXYBot, Is.EqualTo(32.25));
            }
        }

        [Test]
        public void PlatePointStressReadsOneDimensionalNonzeroLowerBoundPackets()
        {
            var native = new OutputWorkflowFixture.Native();
            native.ReplaceArray = (role, values) =>
            {
                var result = Array.CreateInstance(typeof(double), new[] { values.Length }, new[] { 5 });
                for (int i = 0; i < values.Length; i++)
                    result.SetValue(-i * 0.5, i + 5);
                return result;
            };
            using (var wrapper = new OpenStaadWrapper(new OutputWorkflowFixture.Root { Output = native }))
                Assert.That(wrapper.Output.GetPlateStressAtPoint(17, 1, new Node(), new Node()).CombXYBot, Is.EqualTo(-15.5));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(-1, true)]
        public void PlatePointStressRejectsFailureOrUnwrittenOutput(object status, bool write)
        {
            var native = new OutputWorkflowFixture.Native { WriteOutputs = write };
            native.Responses[PointOperation] = new Queue<object>(new[] { status });
            using (var wrapper = new OpenStaadWrapper(new OutputWorkflowFixture.Root { Output = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.Output.GetPlateStressAtPoint(17, 1, new Node(), new Node()));
        }

        [Test]
        public void PlatePointStressRejectsBadCoordinatesAndDisposedBinding()
        {
            var native = new OutputWorkflowFixture.Native();
            var root = new OutputWorkflowFixture.Root { Output = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var output = wrapper.Output;
                var error = Assert.Throws<ArgumentException>(() =>
                    output.GetPlateStressAtPoint(17, 1, new Node(), new Node(0, double.PositiveInfinity, 0)));
                Assert.That(error.ParamName, Is.EqualTo("facingPoint"));
                Assert.That(native.Calls, Is.Empty);

                native.OnCall = _ => wrapper.Dispose();
                Assert.Throws<InvalidOperationException>(() => output.GetPlateStressAtPoint(17, 1, new Node(), new Node()));
                Assert.That(native.Calls, Is.EqualTo(new[] { PointOperation }));
            }
        }

        [Test]
        public void SingleNodeAssignmentRequiresAcknowledgementAndReturnsTheCurrentAdapter()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                var definition = new SupportReference(9);
                Assert.That(support.AssignSupportToNode(definition, 23), Is.SameAs(support));
                Assert.That(native.Calls, Is.EqualTo(new[] { AssignmentOperation }));
                Assert.That(native.Arguments.Single()[0], Is.EqualTo(new[] { 23 }));
                Assert.That(native.Arguments.Single()[1], Is.EqualTo(9));

                native.Returns[AssignmentOperation] = new Queue<object>(new object[] { -1 });
                var error = Assert.Throws<InvalidOperationException>(() => support.AssignSupportToNode(definition, 23));
                Assert.That(error.Message, Does.Contain("status -1"));
                Assert.That(native.Calls.Count, Is.EqualTo(2));
            }
        }

[Test]
        public void NodeOverloadUsesOnlyTheAnalyticalId()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                var definition = new SupportReference(9);
                var node = new Node(23, double.NaN, 0, 0);
                Assert.That(support.AssignSupportToNode(definition, node), Is.SameAs(support));
                Assert.That(native.Arguments.Single(), Is.EqualTo(new object[] { new[] { 23 }, 9 }));
                Assert.That(Assert.Throws<ArgumentNullException>(() => support.AssignSupportToNode(definition, null)).ParamName, Is.EqualTo("node"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => support.AssignSupportToNode(definition, new Node())).ParamName, Is.EqualTo("node"));
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void FluentBatchCapturesTheSequenceOnceAndPreservesOrderAndDuplicates()
        {
            int iterations = 0;
            IEnumerable<int> NodeIds()
            {
                iterations++;
                yield return 18;
                yield return 11;
                yield return 18;
            }

            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                Assert.That(support.AssignSupportToNodes(new SupportReference(4), NodeIds()), Is.SameAs(support));
                Assert.That(iterations, Is.EqualTo(1));
                Assert.That(native.Calls, Is.EqualTo(new[] { AssignmentOperation }));
                Assert.That(native.Arguments.Single(), Is.EqualTo(new object[] { new[] { 18, 11, 18 }, 4 }));
            }
        }

        [Test]
        public void FluentBatchValidatesTheCompleteSelectionBeforeDispatch()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                var definition = new SupportReference(4);
                Assert.That(support.AssignSupportToNodes(definition, Array.Empty<int>()), Is.SameAs(support));
                Assert.That(Assert.Throws<ArgumentNullException>(() => support.AssignSupportToNodes(definition, (IEnumerable<int>)null)).ParamName, Is.EqualTo("nodeIds"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => support.AssignSupportToNodes(definition, new[] { 18, 11, 0 })).ParamName,
                    Is.EqualTo("nodeIds"));
                Assert.That(Assert.Throws<ArgumentException>(() => support.AssignSupportToNodes(definition, Enumerable.Repeat(11, 100001))).ParamName,
                    Is.EqualTo("nodeIds"));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void FluentBatchDoesNotRetryNativeFailure()
        {
            var native = new SupportFoundationFixture.Native();
            native.Returns[AssignmentOperation] = new Queue<object>(new object[] { -1 });
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var error = Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Support.AssignSupportToNodes(new SupportReference(4), new[] { 18, 11 }));
                Assert.That(error.Message, Does.Contain("status -1"));
                Assert.That(native.Calls, Is.EqualTo(new[] { AssignmentOperation }));
            }
        }

        [Test]
        public void FluentBatchCannotReturnAfterSupportBindingChanges()
        {
            var native = new SupportFoundationFixture.Native();
            var root = new SupportFoundationFixture.Root { Support = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var support = wrapper.Support;
                native.OnCall = _ =>
                {
                    root.Support = new SupportFoundationFixture.Native();
                    wrapper.RefreshComObjects();
                };

                Assert.Throws<InvalidOperationException>(() =>
                    support.AssignSupportToNodes(new SupportReference(4), new[] { 18, 11 }));
                Assert.That(native.Calls, Is.EqualTo(new[] { AssignmentOperation }));
            }
        }

        [Test]
        public void NodeSequenceCapturesIdAtEachYieldAndDispatchesOneOrderedPacket()
        {
            int iterations = 0;
            IEnumerable<Node> Nodes()
            {
                iterations++;
                var first = new Node(18, double.NaN, 0, 0);
                yield return first;
                first.Id = 99;
                yield return new Node { Id = 11 };
                yield return new Node { Id = 18 };
            }

            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                Assert.That(support.AssignSupportToNodes(new SupportReference(4), Nodes()), Is.SameAs(support));
                Assert.That(iterations, Is.EqualTo(1));
                Assert.That(native.Calls, Is.EqualTo(new[] { AssignmentOperation }));
                Assert.That(native.Arguments.Single(), Is.EqualTo(new object[] { new[] { 18, 11, 18 }, 4 }));
            }
        }

        [Test]
        public void NodeSequenceValidatesElementsBeforeNativeMutation()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                var definition = new SupportReference(4);
                Assert.That(support.AssignSupportToNodes(definition, Array.Empty<Node>()), Is.SameAs(support));
                Assert.That(Assert.Throws<ArgumentNullException>(() => support.AssignSupportToNodes(definition, (IEnumerable<Node>)null)).ParamName, Is.EqualTo("nodes"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    support.AssignSupportToNodes(definition, new[] { new Node { Id = 11 }, null })).ParamName, Is.EqualTo("nodes"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    support.AssignSupportToNodes(definition, new[] { new Node() })).ParamName, Is.EqualTo("nodes"));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void NodeSequencePropagatesNativeRejectionAfterOneInvocation()
        {
            var native = new SupportFoundationFixture.Native();
            native.Returns[AssignmentOperation] = new Queue<object>(new object[] { -1 });
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var failure = Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Support.AssignSupportToNodes(new SupportReference(4), new[] { new Node { Id = 11 } }));
                Assert.That(failure.Message, Does.Contain("status -1"));
                Assert.That(native.Calls, Is.EqualTo(new[] { AssignmentOperation }));
            }
        }

        private sealed class InvalidDefinition : ISupport
        {
            public int Id => 0;
        }

        [Test]
        public void SingleNodeAssignmentValidatesReferencesBeforeDispatch()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var support = wrapper.Support;
                Assert.That(Assert.Throws<ArgumentNullException>(() => support.AssignSupportToNode(null, 1)).ParamName,
                    Is.EqualTo("supportInstance"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => support.AssignSupportToNode(new InvalidDefinition(), 1)).ParamName,
                    Is.EqualTo("supportInstance"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => support.AssignSupportToNode(new SupportReference(9), 0)).ParamName,
                    Is.EqualTo("nId"));
                Assert.That(native.Calls, Is.Empty);
            }
        }
    }
}
