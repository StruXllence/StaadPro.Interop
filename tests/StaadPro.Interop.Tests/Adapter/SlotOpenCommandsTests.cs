using System;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class SlotOpenCommandsTests
    {
        [Test]
        public void CalculatesTheAxialAreaUsedByTheElasticStopCommands()
        {
            double area = StaadInput.CalculateAxialStopArea(stopStiffness: 2000, memberLength: 4, elasticModulus: 80000);
            Assert.That(area, Is.EqualTo(0.1).Within(1e-14));

            var axis = GlobalAxis.X;
            var open = SlotBaseRestraints.GuidedPin(21, axis);
            var slot = new SlotSupport(open, axis, null, new SlotEnd(0.125, 2000));
            var anchor = new AxialStopAnchor(41, 51, 2, 0, 0, 4, 80000);
            var commands = StaadInput.BuildContact(slot, SlotContactState.Positive, anchor);

            Assert.That(commands.Sections["PROPERTY_LINES"], Is.EqualTo("51 PRIS AX 0.1"));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void RejectsAnInvalidAxialSizingInput(double invalid)
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.CalculateAxialStopArea(invalid, 4, 80000)).ParamName, Is.EqualTo("stopStiffness"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.CalculateAxialStopArea(2000, invalid, 80000)).ParamName, Is.EqualTo("memberLength"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.CalculateAxialStopArea(2000, 4, invalid)).ParamName, Is.EqualTo("elasticModulus"));
        }

        [Test]
        public void RejectsAnAxialAreaOutsideDoublePrecision()
        {
            Assert.Throws<ArgumentException>(() => StaadInput.CalculateAxialStopArea(double.Epsilon, 1, double.MaxValue));
            Assert.Throws<ArgumentException>(() => StaadInput.CalculateAxialStopArea(double.MaxValue, 2, 1));
        }

        [Test, SetCulture("de-DE")]
        public void FormatsElasticStopBreakpointsInTheSameUnitsAsTheBuiltCurve()
        {
            var axis = GlobalAxis.Y;
            var open = SlotBaseRestraints.GuidedPin(21, axis);
            var slot = new SlotSupport(open, axis, new SlotEnd(0.125, 2500), new SlotEnd(0.2, 1875.5));

            Assert.That(StaadInput.FormatMultilinearSpringPoint(slot, SlotContactState.Negative), Is.EqualTo("-0.125 0"));
            Assert.That(StaadInput.FormatMultilinearSpringPoint(slot, SlotContactState.Positive), Is.EqualTo("0.2 1875.5"));
            Assert.That(StaadInput.BuildMultilinear(slot, 100).Sections[StaadInput.MultilinearBlock],
                Is.EqualTo("21 SPRINGS -0.1875 2500 -0.125 0 0.2 1875.5"));
        }

        [Test]
        public void ReusesTheSharedBreakpointWhenBothStopClearancesAreZero()
        {
            var axis = GlobalAxis.X;
            var open = SlotBaseRestraints.GuidedPin(17, axis);
            var slot = new SlotSupport(open, axis, new SlotEnd(0, 800), new SlotEnd(0, 1200));

            Assert.That(StaadInput.FormatMultilinearSpringPoint(slot, SlotContactState.Negative), Is.EqualTo("0 1200"));
            Assert.That(StaadInput.FormatMultilinearSpringPoint(slot, SlotContactState.Positive), Is.EqualTo("0 1200"));
            Assert.That(StaadInput.BuildMultilinear(slot, 100).Sections[StaadInput.MultilinearBlock],
                Is.EqualTo("17 SPRINGS -0.001 800 0 1200"));
        }

        [Test]
        public void RejectsUnavailableOrIneligibleMultilinearStopBreakpoints()
        {
            var axis = GlobalAxis.Z;
            var open = SlotBaseRestraints.GuidedPin(21, axis);
            var slot = new SlotSupport(open, axis, new SlotEnd(0.125, 2500), null);
            var rigidSlot = new SlotSupport(open, axis, new SlotEnd(0.125), null);

            Assert.Throws<ArgumentNullException>(() => StaadInput.FormatMultilinearSpringPoint(null, SlotContactState.Negative));
            Assert.Throws<ArgumentOutOfRangeException>(() => StaadInput.FormatMultilinearSpringPoint(slot, SlotContactState.Open));
            Assert.Throws<ArgumentException>(() => StaadInput.FormatMultilinearSpringPoint(slot, SlotContactState.Positive));
            Assert.Throws<ArgumentException>(() => StaadInput.FormatMultilinearSpringPoint(rigidSlot, SlotContactState.Negative));
        }


        [TestCase(SlotContactState.Negative, "21 FY -0.125")]
        [TestCase(SlotContactState.Positive, "21 FY 0.2")]
        [SetCulture("de-DE")]
        public void FormatsTheSignedRigidStopClearance(SlotContactState state, string expected)
        {
            var open = SlotBaseRestraints.GuidedPin(21, GlobalAxis.Y);
            var slot = new SlotSupport(open, GlobalAxis.Y, new SlotEnd(0.125), new SlotEnd(0.2));

            Assert.That(StaadInput.FormatSupportDisplacement(slot, state), Is.EqualTo(expected));
            Assert.That(StaadInput.BuildContact(slot, state).Sections["CASE_DISPLACEMENT_BLOCK"], Is.EqualTo(expected));
        }

        [Test]
        public void RejectsMissingAndElasticStopsForDirectDisplacementFormatting()
        {
            var open = SlotBaseRestraints.GuidedPin(21, GlobalAxis.Y);
            var slot = new SlotSupport(open, GlobalAxis.Y, null, new SlotEnd(0.2, 2500));

            Assert.That(Assert.Throws<ArgumentNullException>(() =>
                StaadInput.FormatSupportDisplacement(null, SlotContactState.Positive)).ParamName, Is.EqualTo("slot"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.FormatSupportDisplacement(slot, SlotContactState.Open)).ParamName, Is.EqualTo("state"));
            Assert.That(Assert.Throws<ArgumentException>(() =>
                StaadInput.FormatSupportDisplacement(slot, SlotContactState.Negative)).ParamName, Is.EqualTo("state"));
            Assert.That(Assert.Throws<ArgumentException>(() =>
                StaadInput.FormatSupportDisplacement(slot, SlotContactState.Positive)).ParamName, Is.EqualTo("state"));

            var zero = new SlotSupport(open, GlobalAxis.Y, new SlotEnd(0), null);
            Assert.That(StaadInput.FormatSupportDisplacement(zero, SlotContactState.Negative), Is.EqualTo("21 FY 0"));
        }

        [Test, SetCulture("de-DE")]
        public void FormatsMultilinearSpringPointUsingInvariantDecimals()
        {
            Assert.That(StaadInput.FormatMultilinearSpringPoint(-0.125, 2500.5), Is.EqualTo("-0.125 2500.5"));
            Assert.That(StaadInput.FormatMultilinearSpringPoint(1e-7, -0.0), Is.EqualTo("0.0000001 0"));
        }

        [Test]
        public void RejectsInvalidMultilinearSpringPointValuesAndOverlongPairs()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.FormatMultilinearSpringPoint(double.NaN, 1)).ParamName, Is.EqualTo("displacement"));
            foreach (double invalid in new[] { -1d, double.NaN, double.PositiveInfinity })
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    StaadInput.FormatMultilinearSpringPoint(0, invalid)).ParamName, Is.EqualTo("stiffness"));
            Assert.Throws<ArgumentException>(() => StaadInput.FormatMultilinearSpringPoint(double.MaxValue, 1));
        }

        [Test, SetCulture("de-DE")]
        public void FormatsSignedSupportDisplacementUsingInvariantDecimalNotation()
        {
            Assert.That(StaadInput.FormatSupportDisplacement(17, GlobalAxis.X, 1e-7), Is.EqualTo("17 FX 0.0000001"));
            Assert.That(StaadInput.FormatSupportDisplacement(17, GlobalAxis.Y, -0.125), Is.EqualTo("17 FY -0.125"));
            Assert.That(StaadInput.FormatSupportDisplacement(17, GlobalAxis.Z, -0.0), Is.EqualTo("17 FZ 0"));

            var slot = new SlotSupport(SlotBaseRestraints.GuidedPin(17, GlobalAxis.Y), GlobalAxis.Y, new SlotEnd(0.125), null);
            Assert.That(StaadInput.BuildContact(slot, SlotContactState.Negative).Sections["CASE_DISPLACEMENT_BLOCK"],
                Is.EqualTo(StaadInput.FormatSupportDisplacement(17, GlobalAxis.Y, -0.125)));
        }

        [Test]
        public void RejectsInvalidOrUnrepresentableSupportDisplacementInputs()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.FormatSupportDisplacement(0, GlobalAxis.X, 1)).ParamName, Is.EqualTo("node"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.FormatSupportDisplacement(17, (GlobalAxis)3, 1)).ParamName, Is.EqualTo("axis"));
            foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.MaxValue, double.Epsilon })
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    StaadInput.FormatSupportDisplacement(17, GlobalAxis.X, invalid)).ParamName, Is.EqualTo("displacement"));
        }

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

        [Test, SetCulture("de-DE")]
        public void FormatsAnOpenSupportWithoutStopsAndPreservesTheOtherDegrees()
        {
            var baseSupport = new SlotBaseRestraints(21, SlotDofRestraint.Spring(12.5), SlotDofRestraint.Spring(25),
                default, SlotDofRestraint.Released, SlotDofRestraint.Spring(8.75), default);
            var commands = StaadInput.BuildOpen(baseSupport, slidingAxis: GlobalAxis.Y);

            Assert.That(commands.Sections.Count, Is.EqualTo(1));
            Assert.That(commands.Sections[StaadInput.SupportLines], Is.EqualTo("21 FIXED BUT FY MX KFX 12.5 KMY 8.75"));
            Assert.That(commands.SupportNode, Is.EqualTo(21));
            Assert.That(commands.ReactionNode, Is.EqualTo(21));
            Assert.That(commands.AuxiliaryNode, Is.Null);
            Assert.That(commands.AuxiliaryMember, Is.Null);
            Assert.That(baseSupport.Degrees[1].Stiffness, Is.EqualTo(25));
        }

        [Test]
        public void ValidatesTheRestraintAndSlidingAxisBeforeFormatting()
        {
            var baseSupport = SlotBaseRestraints.GuidedPin(21, GlobalAxis.X);
            Assert.That(Assert.Throws<ArgumentNullException>(() => StaadInput.BuildOpen(null, GlobalAxis.X)).ParamName, Is.EqualTo("support"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.BuildOpen(baseSupport, (GlobalAxis)3)).ParamName, Is.EqualTo("slidingAxis"));
        }

        [Test]
        public void ContactStopReturnsTheConfiguredInstanceAndRejectsUnavailableStates()
        {
            var axis = GlobalAxis.Y;
            var open = SlotBaseRestraints.GuidedPin(21, axis);
            var negative = new SlotEnd(0.2);
            var positive = new SlotEnd(0.3, 42);
            var slot = new SlotSupport(open, axis, negative, positive);
            var oneWay = new SlotSupport(open, axis, null, positive);

            Assert.That(slot.GetContactStop(SlotContactState.Negative), Is.SameAs(negative));
            Assert.That(slot.GetContactStop(SlotContactState.Positive), Is.SameAs(positive));
            Assert.Throws<ArgumentException>(() => oneWay.GetContactStop(SlotContactState.Negative));
            Assert.Throws<ArgumentOutOfRangeException>(() => slot.GetContactStop(SlotContactState.Open));
            Assert.Throws<ArgumentOutOfRangeException>(() => slot.GetContactStop((SlotContactState)7));
        }

        [Test]
        public void ContactFormatterPreservesOpenAndRigidRestraints()
        {
            var open = new SlotBaseRestraints(21, SlotDofRestraint.Released, SlotDofRestraint.Spring(12.5),
                default, default, default, default);
            var slot = new SlotSupport(open, GlobalAxis.X, new SlotEnd(.01), null);
            var openCommands = StaadInput.BuildContact(slot, SlotContactState.Open);
            Assert.That(openCommands.Sections[StaadInput.SupportLines], Is.EqualTo("21 FIXED BUT FX KFY 12.5"));
            Assert.That(openCommands.Sections.Count, Is.EqualTo(1));

            var contact = StaadInput.BuildContact(slot, SlotContactState.Negative);
            Assert.That(contact.Sections[StaadInput.SupportLines],
                Is.EqualTo("21 FIXED BUT FX KFY 12.5\n21 ENFORCED BUT FY FZ MX MY MZ"));
            Assert.That(contact.Sections["CASE_DISPLACEMENT_BLOCK"], Is.EqualTo("21 FX -0.01"));
            Assert.That(contact.ReactionNode, Is.EqualTo(21));
            Assert.That(contact.AuxiliaryNode, Is.Null);
        }

        [TestCase(SlotContactState.Negative, "25 1 0 -3", "25 FY -0.125")]
        [TestCase(SlotContactState.Positive, "25 1 4 -3", "25 FY 0.125")]
        public void ElasticContactUsesAnAxialMemberAndPopulatesTemplateMarkers(SlotContactState state, string position, string displacement)
        {
            var pin = SlotBaseRestraints.GuidedPin(21, GlobalAxis.Y);
            var stop = new SlotEnd(.125, 50);
            var slot = new SlotSupport(pin, GlobalAxis.Y, stop, stop);
            var anchor = new AxialStopAnchor(25, 32, 1, 2, -3, 2, 200);

            var commands = StaadInput.BuildContact(slot, state, anchor);
            Assert.That(commands.AuxiliaryNode, Is.EqualTo(25));
            Assert.That(commands.AuxiliaryMember, Is.EqualTo(32));
            Assert.That(commands.ReactionNode, Is.EqualTo(25));
            Assert.That(commands.Sections["JOINT_LINES"], Is.EqualTo(position));
            Assert.That(commands.Sections["INCIDENCE_LINES"], Is.EqualTo("32 21 25"));
            Assert.That(commands.Sections["PROPERTY_LINES"], Is.EqualTo("32 PRIS AX 0.5"));
            Assert.That(commands.Sections["CONSTANT_LINES"], Is.EqualTo("E 200 MEMB 32\nPOISSON 0.3 MEMB 32"));
            const string template = "* {{SLOT:JOINT_LINES}}\n* {{SLOT:INCIDENCE_LINES}}\n* {{SLOT:PROPERTY_LINES}}\n"
                + "* {{SLOT:CONSTANT_LINES}}\n* {{SLOT:TRUSS_BLOCK}}\n* {{SLOT:SUPPORT_LINES}}\n* {{SLOT:CASE_DISPLACEMENT_BLOCK}}";
            var model = StaadInput.ApplyToTemplate(template, commands);
            Assert.That(model, Does.Contain("MEMBER TRUSS\n32"));
            Assert.That(model, Does.Contain("SUPPORT DISPL\n" + displacement));
            Assert.Throws<ArgumentException>(() => StaadInput.ApplyToTemplate(template, commands, commands));
        }

        [Test]
        public void RejectsMissingContactInputsAndAnUnrepresentableMember()
        {
            var pin = SlotBaseRestraints.GuidedPin(21, GlobalAxis.X);
            var slot = new SlotSupport(pin, GlobalAxis.X, null, new SlotEnd(1, 50));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AxialStopAnchor(17, 25, double.NaN, 0, 0, 1, 200));
            Assert.Throws<ArgumentOutOfRangeException>(() => StaadInput.BuildContact(slot, (SlotContactState)3));
            Assert.Throws<ArgumentException>(() => StaadInput.BuildContact(slot, SlotContactState.Negative));
            Assert.Throws<ArgumentNullException>(() => StaadInput.BuildContact(slot, SlotContactState.Positive));
            Assert.Throws<ArgumentException>(() => StaadInput.BuildContact(slot, SlotContactState.Positive,
                new AxialStopAnchor(21, 22, 0, 0, 0, 1, 200)));
            Assert.Throws<ArgumentException>(() => StaadInput.BuildContact(slot, SlotContactState.Positive,
                new AxialStopAnchor(22, 25, 1e20, 0, 0, 1, 200)));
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
