using System;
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
    public sealed class SupportCreationTests
    {
        [TestCase(SupportType.Fixed, "CreateSupportFixed")]
        [TestCase(SupportType.Pinned, "CreateSupportPinned")]
        [TestCase(SupportType.FixedBut, "CreateSupportFixedBut")]
        [TestCase(SupportType.ElasticMat, "CreateElasticMat")]
        [TestCase(SupportType.ElasticFooting, "CreateElasticFooting")]
        [TestCase(SupportType.PlateMat, "CreatePlateMat")]
        public void CapturesTheCreatedIdAndRejectsReusingTheRequest(SupportType type, string nativeName)
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var request = RequestFor(type);
                Assert.That(request.Id, Is.Zero);
                Assert.That(wrapper.Support.CreateSupport(request), Is.SameAs(wrapper.Support));
                Assert.That(request.Id, Is.EqualTo(4));
                Assert.That(native.Calls, Is.EqualTo(new[] { nativeName }));
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.CreateSupport(request));
                Assert.That(native.Calls, Has.Count.EqualTo(1));
                wrapper.Support.AssignSupportToNode(request, 11);
                Assert.That(native.Arguments.Last(), Is.EqualTo(new object[] { new[] { 11 }, 4 }));
            }
        }

        [Test]
        public void ARejectedDefinitionLeavesNoAssignableId()
        {
            var native = new SupportFoundationFixture.Native { CreatedId = -1 };
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var request = new SupportCreation(SupportType.Fixed);
                Assert.Throws<InvalidOperationException>(() => wrapper.Support.CreateSupport(request));
                Assert.That(request.Id, Is.Zero);
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.Support.AssignSupportToNode(request, 11));
                Assert.That(native.Calls, Is.EqualTo(new[] { "CreateSupportFixed" }));
            }
        }

        [Test]
        public void CreationRejectsIdentityOnlyReferencesAndInvalidPlateMatControls()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                Assert.Throws<ArgumentException>(() => wrapper.Support.CreateSupport(new SupportReference(4)));
                Assert.Throws<ArgumentException>(() => wrapper.Support.CreateSupport(new SupportCreation(new[] { double.NaN }, FoundationSupportDirection.Z)));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void PlateMatUsesAScalarOrAnOwnedThreeDirectionPacket()
        {
            var native = new SupportFoundationFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new SupportFoundationFixture.Root { Support = native }))
            {
                var all = new[] { 1d, 2d, 3d };
                var packet = new SupportCreation(all);
                all[0] = 900;
                wrapper.Support.CreateSupport(packet);
                Assert.That(native.Arguments[0], Is.EqualTo(new object[] { 6, new[] { 1d, 2d, 3d }, 0, 0 }));
                wrapper.Support.CreateSupport(new SupportCreation(new[] { 7d }, FoundationSupportDirection.Z, true));
                Assert.That(native.Arguments[1], Is.EqualTo(new object[] { 2, 7d, 1, 0 }));
            }
        }

        private static SupportCreation RequestFor(SupportType type) => type switch
        {
            SupportType.FixedBut => new SupportCreation(new FixedButSupportDefinition(new Releases(), new Springs())),
            SupportType.ElasticMat => new SupportCreation(FoundationSupportDirection.Y, 50),
            SupportType.ElasticFooting => new SupportCreation(1, 2, FoundationSupportDirection.Y, 50),
            SupportType.PlateMat => new SupportCreation(new[] { 10d, 20d, 30d }),
            _ => new SupportCreation(type)
        };
    }
}
