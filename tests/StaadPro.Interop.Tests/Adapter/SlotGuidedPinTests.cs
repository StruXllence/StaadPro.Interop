using System;
using System.Linq;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests
{
    public sealed class SlotGuidedPinTests
    {
        [TestCase(GlobalAxis.X)]
        [TestCase(GlobalAxis.Y)]
        [TestCase(GlobalAxis.Z)]
        public void ReleasesOnlyTheSuppliedTranslationAndAllRotations(GlobalAxis axis)
        {
            var pin = SlotBaseRestraints.GuidedPin(17, axis);
            Assert.That(pin.Node, Is.EqualTo(17));
            var expected = Enumerable.Range(0, 6).Select(i =>
                i == (int)axis || i >= 3 ? SlotDofKind.Released : SlotDofKind.Fixed);
            Assert.That(pin.Degrees.Select(d => d.Kind), Is.EqualTo(expected));
            Assert.That(pin.Degrees.Select(d => d.Stiffness), Is.All.Zero);
        }

        [Test]
        public void RejectsInvalidNodeAndAxis()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => SlotBaseRestraints.GuidedPin(0, GlobalAxis.X)).ParamName,
                Is.EqualTo("node"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => SlotBaseRestraints.GuidedPin(17, (GlobalAxis)99)).ParamName,
                Is.EqualTo("axis"));
        }
    }
}
