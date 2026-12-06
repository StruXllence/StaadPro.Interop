using System;
using System.Linq;
using NUnit.Framework;
using PackageVerification;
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
        public void EmptyInputDoesNotDispatchAndNullIsRejected()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(wrapper.Support.GetAllNodalSupports(new[] { null, new Node() }), Is.Empty);
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetAllNodalSupports(null));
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
