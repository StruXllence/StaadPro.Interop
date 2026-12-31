using System;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public class IdeaStatiCaConnectivityTests
    {
        [Test]
        public void ResolvesPlateIncidenceOnTheInterfaceAndConcreteAdapter() =>
            IdeaStatiCaConnectivityFixture.Verify();

        [Test]
        public void RejectsInvalidMemberAndMissingNativeIncidenceBeforeReadingPlates()
        {
            var native = new IdeaStatiCaConnectivityFixture.Root();
            using (var wrapper = new OpenStaadWrapper(native))
            {
                var idea = wrapper.IdeaStatiCa;
                Assert.Throws<ArgumentOutOfRangeException>(() => idea.GetPlatesConnectedToMember(0));
                Assert.Throws<ArgumentNullException>(() => idea.GetPlatesConnectedToMember((Beam)null));
                Assert.Throws<ArgumentException>(() => idea.GetPlatesConnectedToMember(new Beam { Id = 17 }));
                Assert.Throws<ArgumentException>(() => idea.GetPlatesConnectedToMember(
                    new Beam(17, new Node(1, 0, 0, 0), new Node(1, 0, 0, 0))));
                Assert.That(native.Geometry.MemberReads, Is.Zero);
                Assert.Throws<InvalidOperationException>(() => idea.GetPlatesConnectedToMember(999));
                Assert.That(native.Geometry.MemberReads, Is.EqualTo(1));
                Assert.That(native.Geometry.PlateReads, Is.Zero);
            }
        }

        [Test]
        public void ReacquiresGeometryAfterRefreshingTheWrapper()
        {
            var native = new IdeaStatiCaConnectivityFixture.Root();
            using (var wrapper = new OpenStaadWrapper(native))
            {
                var stale = wrapper.IdeaStatiCa;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => stale.GetPlatesConnectedToMember(17));
                Assert.That(native.Geometry.MemberReads, Is.Zero);
                Assert.That(wrapper.IdeaStatiCa.GetPlatesConnectedToMember(17).Count, Is.EqualTo(2));
            }
        }
    }
}
