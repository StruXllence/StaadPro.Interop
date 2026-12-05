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
    }
}
