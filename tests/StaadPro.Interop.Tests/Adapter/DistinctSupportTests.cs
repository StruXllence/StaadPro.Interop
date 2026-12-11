using System;
using System.Linq;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Interfaces;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class DistinctSupportTests
    {
        [Test]
        public void CollapsesSharedReferencesAndKeepsKnownFoundationTypes()
        {
            var native = new SupportFoundationFixture.Native { NodeCount = 4 };
            native.NodalTypes[13] = (int)SupportType.ElasticMat;
            native.NodalTypes[14] = (int)SupportType.NoSupport;
            native.NodalDefinitions[13] = 21;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var results = wrapper.Support.GetDistinctSupports();
                Assert.That(results.Count, Is.EqualTo(2));
                Assert.That(results[4], Is.EqualTo(SupportType.FixedBut));
                Assert.That(results[21], Is.EqualTo(SupportType.ElasticMat));
                Assert.That(native.Calls.Count(call => call == "GetSupportInformationEx"), Is.EqualTo(3));
                results.Clear();
                Assert.That(wrapper.Support.GetDistinctSupports().Count, Is.EqualTo(2));
            }
        }

        [Test]
        public void SkipsAnEmptyInventoryAndRejectsConflictingDefinitionTypes()
        {
            var native = new SupportFoundationFixture.Native { NodeCount = 0 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(wrapper.Support.GetDistinctSupports(), Is.Empty);
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportCount", "GetSupportCount" }));
                native.NodeCount = 2;
                native.NodalTypes[12] = (int)SupportType.Fixed;
                var error = Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetDistinctSupports());
                Assert.That(error.Message, Does.Contain("conflicting types"));
            }
        }

        [TestCase("nodalReference", 0)]
        [TestCase("nodalTypeOutput", 2)]
        public void RejectsMissingReferencesAndContradictoryTypeOutputs(string field, int value)
        {
            var native = new SupportFoundationFixture.Native();
            native.Values[field] = value;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetDistinctSupports());
        }


        [Test]
        public void LookupReturnsTheFirstCatalogObjectWithTheObservedDefinitionReference()
        {
            var native = new SupportFoundationFixture.Native();
            native.NodalDefinitions[15] = 42;
            var first = new SupportReference(42);
            var catalog = new ISupport[] { null, new SupportReference(15), first, new SupportReference(42) };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.That(wrapper.Support.GetSupport(15, catalog), Is.SameAs(first));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportType", "GetSupportInformationEx" }));
                Assert.That(wrapper.Support.GetSupport(15, new[] { new SupportReference(15) }), Is.Null);
            }
        }

        [Test]
        public void CatalogLookupSkipsEnumerationForAbsentSupportsAndRejectsAReplacedAdapter()
        {
            var native = new SupportFoundationFixture.Native { TypeCode = (int)SupportType.NoSupport };
            var root = new SupportFoundationFixture.Root { Support = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var unused = Enumerable.Range(0, 1).Select<int, ISupport>(_ => throw new AssertionException("Unexpected catalog enumeration."));
                Assert.Throws<ArgumentNullException>(() => wrapper.Support.GetSupport(15, null));
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.Support.GetSupport(0, unused));
                Assert.That(wrapper.Support.GetSupport(15, unused), Is.Null);
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportType" }));

                native.TypeCode = (int)SupportType.FixedBut;
                var refreshing = Enumerable.Range(4, 1).Select(id =>
                {
                    wrapper.RefreshComObjects();
                    return new SupportReference(id);
                });
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupport(15, refreshing));
            }
        }

        [Test]
        public void SingleNodeReadRetainsDefinitionIdAndDofsWithoutScanningTheModel()
        {
            var native = new SupportFoundationFixture.Native();
            native.NodalDefinitions[15] = 42;
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var definition = wrapper.Support.GetSupport(15);
                Assert.That(definition.Id, Is.EqualTo(42));
                Assert.That(definition.Information.NodeId, Is.EqualTo(15));
                Assert.That(definition.Information.Type, Is.EqualTo(SupportType.FixedBut));
                Assert.That(definition.Information.Fx.SpringStiffness, Is.EqualTo(0.25));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportType", "GetSupportInformationEx" }));
            }
        }

        [TestCase(SupportType.NoSupport)]
        [TestCase(SupportType.ElasticMat)]
        public void SingleNodeReadShortCircuitsForNonOrdinarySupport(SupportType type)
        {
            var native = new SupportFoundationFixture.Native { TypeCode = (int)type };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.Support.GetSupport(0));
                Assert.That(wrapper.Support.GetSupport(15), Is.Null);
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportType" }));
            }
        }

        [Test]
        public void SingleNodeReadFailsForUnknownTypesAndUnwrittenOrConflictingOutputs()
        {
            var native = new SupportFoundationFixture.Native { TypeCode = 14 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupport(15));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportType" }));
                native.TypeCode = (int)SupportType.FixedBut;
                native.WriteOutputs = false;
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupport(15));
                native.WriteOutputs = true;
                native.Values["nodalTypeOutput"] = (int)SupportType.Pinned;
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupport(15));
                native.Values.Clear();
                native.ReplaceArray = (role, buffer) => role == "states" ? new int[5] : buffer;
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetSupport(15));
            }
        }

        [Test]
        public void RefusesUnrecognizedNativeTypes()
        {
            var native = new SupportFoundationFixture.Native { TypeCode = 14 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.GetDistinctSupports());
                Assert.That(native.Calls, Has.No.Member("GetSupportInformationEx"));
            }
        }
    }
}
