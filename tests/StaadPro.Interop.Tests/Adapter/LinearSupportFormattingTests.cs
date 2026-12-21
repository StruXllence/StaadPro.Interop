using System;
using System.Linq;
using NUnit.Framework;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class LinearSupportFormattingTests
    {
        [Test, SetCulture("de-DE")]
        public void FormatsATypedFixedButDefinitionAtTheSuppliedNode()
        {
            var original = new SlotBaseRestraints(17, default, SlotDofRestraint.Spring(12.5), SlotDofRestraint.Released,
                SlotDofRestraint.Spring(8), default, SlotDofRestraint.Released);
            var definition = SlotBaseRestraints.ToFixedBut(original);

            Assert.That(StaadInput.FormatLinearSupport(nodeId: 29, definition: definition),
                Is.EqualTo("29 FIXED BUT FZ MZ KFY 12.5 KMX 8"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => StaadInput.FormatLinearSupport(29, null)).ParamName,
                Is.EqualTo("definition"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => StaadInput.FormatLinearSupport(0, definition)).ParamName,
                Is.EqualTo("nodeId"));
        }

        [Test]
        public void OmitsImplicitFixedDegreesAndQualifiesMissingInput()
        {
            var fixedSupport = new SlotBaseRestraints(17, default, default, default, default, default, default);
            Assert.That(StaadInput.FormatLinearSupport(fixedSupport), Is.EqualTo("17 FIXED"));
            Assert.Throws<ArgumentNullException>(() => StaadInput.FormatLinearSupport(null));
        }

        [Test]
        [SetCulture("fr-FR")]
        public void FormatsReleasesAndSpringsInOrderWithInvariantStiffness()
        {
            var spring = SlotDofRestraint.Spring(2.5e-8);
            var support = new SlotBaseRestraints(17, SlotDofRestraint.Fixed, spring, SlotDofRestraint.Released,
                SlotDofRestraint.Spring(1250.5), SlotDofRestraint.Fixed, SlotDofRestraint.Released);
            Assert.That(StaadInput.FormatLinearSupport(support), Is.EqualTo("17 FIXED BUT FZ MZ KFY 0.000000025 KMX 1250.5"));
            Assert.That(support.Degrees[1].Stiffness, Is.EqualTo(2.5e-8));
        }

        [Test]
        public void WrapsWholeSpringFieldsAndRejectsAnOversizedField()
        {
            var spring = SlotDofRestraint.Spring(1e20);
            var support = new SlotBaseRestraints(17, spring, spring, spring, spring, spring, spring);
            var lines = StaadInput.FormatLinearSupport(support).Split('\n');
            Assert.That(lines.Length, Is.GreaterThan(1));
            Assert.That(lines.All(line => line.Length <= 78), Is.True);
            Assert.That(lines.Take(lines.Length - 1).All(line => line.EndsWith(" -", StringComparison.Ordinal)), Is.True);
            Assert.That(string.Join(" ", lines).Replace(" -", ""), Is.EqualTo("17 FIXED BUT KFX 100000000000000000000 KFY 100000000000000000000 KFZ 100000000000000000000 KMX 100000000000000000000 KMY 100000000000000000000 KMZ 100000000000000000000"));

            var big = SlotDofRestraint.Spring(1e100);
            var oversized = new SlotBaseRestraints(17, big, default, default, default, default, default);
            Assert.Throws<ArgumentOutOfRangeException>(() => StaadInput.FormatLinearSupport(oversized));
        }
    }
}
