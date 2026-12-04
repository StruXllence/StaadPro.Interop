using System;
using NUnit.Framework;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class SlotDofRestraintTests
    {
        [Test]
        public void SpringRetainsItsExactStiffnessAndOrdinaryChoicesRemainAvailable()
        {
            var spring = SlotDofRestraint.Spring(double.Epsilon);
            Assert.That(spring.Kind, Is.EqualTo(SlotDofKind.Spring));
            Assert.That(spring.Stiffness, Is.EqualTo(double.Epsilon));
            Assert.That(default(SlotDofRestraint).Kind, Is.EqualTo(SlotDofKind.Fixed));
            Assert.That(SlotDofRestraint.Released.Kind, Is.EqualTo(SlotDofKind.Released));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidStiffnessIsRejected(double value)
        {
            var error = Assert.Throws<ArgumentOutOfRangeException>(() => SlotDofRestraint.Spring(value));
            Assert.That(error.ParamName, Is.EqualTo("stiffness"));
        }
    }
}
