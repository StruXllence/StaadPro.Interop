using System;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class SlotOpenCommandsTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void EmitsOnlyTheOpenSupportAndKeepsTheTransverseSpring(bool hasNegativeStop)
        {
            var open = new SlotBaseRestraints(21, SlotDofRestraint.Released, SlotDofRestraint.Spring(12.5),
                default, default, default, default);
            var stop = new SlotEnd(.01, 125);
            var slot = new SlotSupport(open, GlobalAxis.X, hasNegativeStop ? stop : null, hasNegativeStop ? null : stop);
            var commands = StaadInput.BuildOpen(slot);

            Assert.That(commands.SupportNode, Is.EqualTo(21));
            Assert.That(commands.ReactionNode, Is.EqualTo(21));
            Assert.That(commands.Sections.Count, Is.EqualTo(1));
            Assert.That(commands.Sections[StaadInput.SupportLines], Is.EqualTo("21 FIXED BUT FX KFY 12.5"));
            Assert.That(commands.AuxiliaryNode, Is.Null);
            Assert.That(commands.AuxiliaryMember, Is.Null);
            Assert.That(open.Degrees[1].Stiffness, Is.EqualTo(12.5));
        }

        [Test]
        public void RejectsInvalidStopsAndASlotWithNoFreeTranslation()
        {
            var pin = SlotBaseRestraints.GuidedPin(21, GlobalAxis.X);
            var stop = new SlotEnd(0);
            Assert.Throws<ArgumentNullException>(() => StaadInput.BuildOpen(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotEnd(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotEnd(1, double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotEnd(1, 0));
            Assert.Throws<ArgumentException>(() => new SlotSupport(pin, GlobalAxis.Y, stop, null));
            Assert.Throws<ArgumentException>(() => new SlotSupport(pin, GlobalAxis.X, null, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotSupport(pin, (GlobalAxis)99, stop, null));
        }
    }
}
