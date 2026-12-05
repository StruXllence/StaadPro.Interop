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
        public void ReleasingOneAxisClearsItsSpringAndPreservesOtherRestraints()
        {
            var original = new SlotBaseRestraints(17, SlotDofRestraint.Spring(2.5), SlotDofRestraint.Fixed,
                SlotDofRestraint.Released, SlotDofRestraint.Spring(4), SlotDofRestraint.Fixed, SlotDofRestraint.Released);

            var copy = original.WithReleasedAxis(GlobalAxis.X);
            Assert.That(copy.Node, Is.EqualTo(original.Node));
            Assert.That(copy.Degrees[0], Is.EqualTo(SlotDofRestraint.Released));
            Assert.That(copy.Degrees.Skip(1), Is.EqualTo(original.Degrees.Skip(1)));
            Assert.That(original.Degrees[0].Stiffness, Is.EqualTo(2.5));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => original.WithReleasedAxis((GlobalAxis)99)).ParamName,
                Is.EqualTo("axis"));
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
