using System;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public class IdeaStatiCaMemberForcesTests
    {
        [Test]
        public void ReadsLocalAndGlobalActionsInRequestedCaseOrder() =>
            IdeaStatiCaMemberForcesFixture.VerifyMetric();

        [Test]
        public void ConvertsImperialForcesAndResolvesTheLiveZUpBasis() =>
            IdeaStatiCaMemberForcesFixture.VerifyImperial();

        [Test]
        public void TransfersAndAuditsConnectedPlateActionsForBothOverloads() =>
            IdeaStatiCaMemberForcesFixture.VerifyConnectedPlates();

        [Test]
        public void PreservesTheMemberOnlyResultWhenNoPlateMatches()
        {
            var native = new IdeaStatiCaMemberForcesFixture.Root();
            using (var wrapper = new OpenStaadWrapper(native))
            {
                var row = wrapper.IdeaStatiCa.GetMemberEndForcesWithConnectedPlateForces(17, 1, new[] { 1 })[0];
                Assert.That(row.ConnectedPlateIds, Is.Empty);
                Assert.That(row.PlateContributions, Is.Empty);
                Assert.That(row.ContributionKind, Is.EqualTo(IdeaStatiCaJointForceContributionKind.MemberEnd));
                Assert.That(row.CombinedStaadMemberEndActions.Mz, Is.EqualTo(row.StaadMemberEndActions.Mz));
                Assert.That(native.Output.Calls, Is.EqualTo(new[] { "0:1:0", "0:1:1" }));
            }
        }

        [Test]
        public void RejectsTheBatchIfAnyConnectedPlateCornerReadFails()
        {
            var native = IdeaStatiCaMemberForcesFixture.WithConnectedPlates();
            native.Output.RejectedPlate = 42;
            using (var wrapper = new OpenStaadWrapper(native))
            {
                Assert.That(wrapper.IdeaStatiCa.GetMemberEndForcesWithConnectedPlateForces(17, 1, Array.Empty<int>()), Is.Empty);
                Assert.That(native.Geometry.PlateInventoryReads, Is.Zero);
                var failure = Assert.Throws<InvalidOperationException>(() =>
                    wrapper.IdeaStatiCa.GetMemberEndForcesWithConnectedPlateForces(17, 1, new[] { 1, 2 }));
                Assert.That(failure.Message, Does.Contain("plate 42").And.Contain("case 1"));
                Assert.That(native.Output.Calls, Is.EqualTo(new[] { "0:1:0", "0:1:1", "plate:19:1:1", "plate:42:1:1" }));
            }
        }

        [Test]
        public void RejectsNonincidentJointsAndUnsolvedOrMissingCases()
        {
            var native = new IdeaStatiCaMemberForcesFixture.Root();
            using (var wrapper = new OpenStaadWrapper(native))
            {
                var idea = wrapper.IdeaStatiCa;
                Assert.That(idea.GetMemberEndForces(17, 1, Array.Empty<int>()), Is.Empty);
                Assert.That(native.Geometry.MemberReads, Is.Zero);
                Assert.Throws<ArgumentException>(() => idea.GetMemberEndForces(17, 9, new[] { 1 }));
                Assert.Throws<InvalidOperationException>(() => idea.GetMemberEndForces(17, 1, new[] { 999 }));
                var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 4, 0, 0));
                var reference = new LoadCase(1, "Reference", LoadCaseType.ReferenceLoad);
                Assert.Throws<ArgumentException>(() => idea.GetMemberEndForces(beam, beam.EndNode, new[] { reference }));
                var reversed = new Beam(17, beam.EndNode, beam.StartNode);
                Assert.Throws<ArgumentException>(() => idea.GetMemberEndForces(reversed, beam.EndNode, new[] { new LoadCase(1) }));
                Assert.That(native.Output.Calls, Is.Empty);
            }
        }

        [Test]
        public void ReportsNativeFailureAndRejectsAStaleAdapter()
        {
            var native = new IdeaStatiCaMemberForcesFixture.Root();
            native.Output.RejectGlobal = true;
            using (var wrapper = new OpenStaadWrapper(native))
            {
                var idea = wrapper.IdeaStatiCa;
                Assert.Throws<InvalidOperationException>(() => idea.GetMemberEndForces(17, 1, new[] { 1 }));
                Assert.That(native.Output.Calls, Is.EqualTo(new[] { "0:1:0", "0:1:1" }));
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => idea.GetMemberEndForces(17, 1, new[] { 1 }));
                Assert.That(native.Output.Calls, Has.Count.EqualTo(2));
            }
        }
    }
}
