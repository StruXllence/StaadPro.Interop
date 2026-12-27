using System;
using NUnit.Framework;
using StaadPro.Interop.Models;
using Native = PackageVerification.ViewFoundationFixture.Native;
using Root = PackageVerification.ViewFoundationFixture.Root;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class OSViewBeamInventoryTests
    {
        [Test]
        public void ReadsAndDetachesTheNativeInventory() =>
            PackageVerification.ViewFoundationFixture.VerifyBeamInventory();

        [Test]
        public void AnEmptyViewNeedsOnlyTheCountQuery()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.GetBeamsInView(), Is.Empty);

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetNoOfBeamsInView" }));
        }

        [TestCase(-1)]
        [TestCase(true)]
        [TestCase("2")]
        public void RejectsInvalidCountsBeforeRequestingTheInventory(object reply)
        {
            var native = new Native { ViewBeamCount = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetBeamsInView());

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetNoOfBeamsInView" }));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void RejectsAListCountThatDiffersFromTheViewCount(int returned)
        {
            var native = new Native { ViewBeamCount = 2, BeamListCount = returned, BeamInventory = new[] { 4, 8 } };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetBeamsInView());
        }

        [Test]
        public void RejectsUnwrittenSlotsAndArraysWithTheWrongElementType()
        {
            var native = new Native { ViewBeamCount = 2, BeamListCount = 2, BeamInventory = new[] { 4, 0 } };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetBeamsInView());
                native.BeamInventory = new[] { 4L, 8L };
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetBeamsInView());
            }
        }

        [Test]
        public void RejectsAChangedViewCountAfterTheListCall()
        {
            var native = new Native { ViewBeamCount = 2, BeamListCount = 2, BeamInventory = new[] { 4, 8 } };
            native.OnCall = () =>
            {
                if (native.Calls.Contains("GetBeamsInView"))
                    native.ViewBeamCount = 1;
            };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetBeamsInView());
        }
    }
}
