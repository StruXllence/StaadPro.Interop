using System;
using System.Collections.Generic;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class ZeroClearanceSpringTests
    {
        [TestCase(true, StaadInput.CompressionSpringBlock)]
        [TestCase(false, StaadInput.TensionSpringBlock)]
        [SetCulture("fr-FR")]
        public void GeneratesTheOneWayAttributeAndKeepsOrdinaryRestraints(bool compressionOnly, string key)
        {
            var spring = SlotDofRestraint.Spring(1250.5);
            var support = new SlotBaseRestraints(17, default, spring, SlotDofRestraint.Released, default, default, default);

            var commands = StaadInput.BuildZeroClearanceSpring(support, GlobalAxis.Y, compressionOnly);

            Assert.That(commands.Sections.Count, Is.EqualTo(2));
            Assert.That(commands.Sections[StaadInput.SupportLines], Is.EqualTo("17 FIXED BUT FZ KFY 1250.5"));
            Assert.That(commands.Sections[key], Is.EqualTo("17 KFY"));
            Assert.That(commands.ReactionNode, Is.EqualTo(17));
            Assert.That(commands.AuxiliaryNode, Is.Null);
            Assert.That(commands.AuxiliaryMember, Is.Null);
            Assert.Throws<NotSupportedException>(() => ((IDictionary<string, string>)commands.Sections)[key] = "changed");
        }

        [TestCase(OneWaySpringBehavior.CompressionOnly, true, StaadInput.CompressionSpringBlock)]
        [TestCase(OneWaySpringBehavior.TensionOnly, false, StaadInput.TensionSpringBlock)]
        public void TypedBehaviorUsesTheSameCommandLayout(OneWaySpringBehavior behavior, bool compressionOnly, string section)
        {
            var restraints = new SlotBaseRestraints(17, SlotDofRestraint.Spring(1250.5), default, default, default, default, default);
            var commands = StaadInput.BuildZeroClearanceSpring(restraints, GlobalAxis.X, behavior);
            var equivalent = StaadInput.BuildZeroClearanceSpring(restraints, GlobalAxis.X, compressionOnly);
            Assert.That(commands.Sections, Is.EquivalentTo(equivalent.Sections));
            Assert.That(commands.Sections[section], Is.EqualTo("17 KFX"));
            var invalid = Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.BuildZeroClearanceSpring(restraints, GlobalAxis.X, (OneWaySpringBehavior)99));
            Assert.That(invalid.ParamName, Is.EqualTo("behavior"));
        }

        [Test]
        public void RequiresTheSelectedAxisToHaveAnOrdinarySpring()
        {
            var pin = SlotBaseRestraints.GuidedPin(17, GlobalAxis.X);
            Assert.Throws<ArgumentNullException>(() => StaadInput.BuildZeroClearanceSpring(null, GlobalAxis.X, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => StaadInput.BuildZeroClearanceSpring(pin, (GlobalAxis)4, true));
            Assert.Throws<ArgumentException>(() => StaadInput.BuildZeroClearanceSpring(pin, GlobalAxis.X, true));
        }
    }
}
