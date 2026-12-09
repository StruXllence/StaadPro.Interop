using System;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class SlotAnalysisTests
    {
        [TestCase(SlotAnalysisKind.FirstOrderStatic, SupportRoute.MultilinearStatic)]
        [TestCase(SlotAnalysisKind.PDeltaStatic, SupportRoute.StaticContactStates)]
        [TestCase(SlotAnalysisKind.MovingLoadStatic, SupportRoute.StaticContactStates)]
        [TestCase(SlotAnalysisKind.DirectStatic, SupportRoute.ContactSolver)]
        [TestCase(SlotAnalysisKind.GeometricNonlinearStatic, SupportRoute.ContactSolver)]
        [TestCase(SlotAnalysisKind.LinearDynamic, SupportRoute.ContactSolver)]
        [TestCase(SlotAnalysisKind.NonlinearDynamic, SupportRoute.ContactSolver)]
        [TestCase(SlotAnalysisKind.Buckling, SupportRoute.ContactSolver)]
        public void SelectsTheDefaultRouteForEachAnalysis(SlotAnalysisKind analysis, SupportRoute expected)
        {
            var pin = SlotBaseRestraints.GuidedPin(17, GlobalAxis.X);
            var slot = new SlotSupport(pin, GlobalAxis.X, null, new SlotEnd(1, 2500));
            Assert.That(SlotAnalysis.SelectRoute(slot, analysis), Is.EqualTo(expected));
        }

        [Test]
        public void AppliesContactRequirementsAndChecksArguments()
        {
            var pin = SlotBaseRestraints.GuidedPin(17, GlobalAxis.X);
            var slot = new SlotSupport(pin, GlobalAxis.X, null, new SlotEnd(1, 2500));
            var rigid = new SlotSupport(pin, GlobalAxis.X, null, new SlotEnd(1));
            Assert.That(SlotAnalysis.SelectRoute(slot, SlotAnalysisKind.FirstOrderStatic, preferMultilinear: false), Is.EqualTo(SupportRoute.StaticContactStates));
            Assert.That(SlotAnalysis.SelectRoute(rigid, SlotAnalysisKind.FirstOrderStatic), Is.EqualTo(SupportRoute.StaticContactStates));
            Assert.That(SlotAnalysis.SelectRoute(slot, SlotAnalysisKind.Buckling, contactStateCanChange: false), Is.EqualTo(SupportRoute.FixedStateScreening));
            Assert.That(SlotAnalysis.SelectRoute(slot, SlotAnalysisKind.LinearDynamic, contactStateCanChange: false), Is.EqualTo(SupportRoute.FixedStateScreening));
            Assert.That(SlotAnalysis.SelectRoute(slot, SlotAnalysisKind.FirstOrderStatic, requiresFriction: true), Is.EqualTo(SupportRoute.ContactSolver));
            Assert.That(SlotAnalysis.SelectRoute(slot, SlotAnalysisKind.Buckling, movingOrObliqueReference: true, contactStateCanChange: false), Is.EqualTo(SupportRoute.ContactSolver));
            Assert.Throws<ArgumentNullException>(() => SlotAnalysis.SelectRoute(null, SlotAnalysisKind.FirstOrderStatic));
            Assert.Throws<ArgumentOutOfRangeException>(() => SlotAnalysis.SelectRoute(slot, (SlotAnalysisKind)99));
        }

        [Test]
        public void AllowsElasticStopsAndFreeTravelOnEitherSide()
        {
            var pin = SlotBaseRestraints.GuidedPin(17, GlobalAxis.X);
            var elastic = new SlotEnd(0, 2500);
            Assert.That(SlotAnalysis.CanUseMultilinear(new SlotSupport(pin, GlobalAxis.X, elastic, elastic)), Is.True);
            Assert.That(SlotAnalysis.CanUseMultilinear(new SlotSupport(pin, GlobalAxis.X, elastic, null)), Is.True);
            Assert.That(SlotAnalysis.CanUseMultilinear(new SlotSupport(pin, GlobalAxis.X, null, elastic)), Is.True);
        }

        [Test]
        public void RejectsRigidStopsAndExistingOpenStateSprings()
        {
            var pin = SlotBaseRestraints.GuidedPin(17, GlobalAxis.X);
            var elastic = new SlotEnd(0.01, 2500);
            var rigid = new SlotEnd(0.02);
            var sprung = new SlotBaseRestraints(17, SlotDofRestraint.Released, default, default,
                default, default, SlotDofRestraint.Spring(125));
            Assert.That(SlotAnalysis.CanUseMultilinear(new SlotSupport(pin, GlobalAxis.X, elastic, rigid)), Is.False);
            Assert.That(SlotAnalysis.CanUseMultilinear(new SlotSupport(pin, GlobalAxis.X, rigid, elastic)), Is.False);
            Assert.That(SlotAnalysis.CanUseMultilinear(new SlotSupport(sprung, GlobalAxis.X, elastic, null)), Is.False);
            Assert.Throws<ArgumentNullException>(() => SlotAnalysis.CanUseMultilinear(null));
        }

        [TestCase(false, true, "17 SPRINGS 0.5 0 1 2500")]
        [TestCase(true, false, "17 SPRINGS -1.5 2500 -1 0")]
        [TestCase(true, true, "17 SPRINGS -1.5 2500 -1 0 1 2500")]
        [SetCulture("fr-FR")]
        public void WritesAscendingBreakpointsAndKeepsTheInitialSpring(bool negative, bool positive, string expected)
        {
            var pin = SlotBaseRestraints.GuidedPin(17, GlobalAxis.X);
            var stop = new SlotEnd(1, 2500);
            var slot = new SlotSupport(pin, GlobalAxis.X, negative ? stop : null, positive ? stop : null);
            var result = StaadInput.BuildMultilinear(slot, 125.5);
            Assert.That(result.Sections[StaadInput.SupportLines], Is.EqualTo("17 FIXED BUT MX MY MZ KFX 125.5"));
            Assert.That(result.Sections[StaadInput.MultilinearBlock], Is.EqualTo(expected));
            Assert.That(result.ReactionNode, Is.EqualTo(17));
            Assert.That(pin.Degrees[0].Kind, Is.EqualTo(SlotDofKind.Released));
            const string template = "SUPPORTS\n* {{SLOT:SUPPORT_LINES}}\n* {{SLOT:MULTILINEAR_BLOCK}}\nFINISH";
            Assert.That(StaadInput.ApplyToTemplate(template, result), Does.Contain("MULTILINEAR SPRINGS\n" + expected));
        }

        [Test]
        public void MergesCoincidentStopsAndRejectsUnsupportedNumericInputs()
        {
            var pin = SlotBaseRestraints.GuidedPin(17, GlobalAxis.X);
            var negative = new SlotEnd(0, 250);
            var positive = new SlotEnd(0, 500);
            var slot = new SlotSupport(pin, GlobalAxis.X, negative, positive);
            Assert.That(StaadInput.BuildMultilinear(slot, 100).Sections[StaadInput.MultilinearBlock],
                Is.EqualTo("17 SPRINGS -0.001 250 0 500"));
            var tiny = new SlotSupport(pin, GlobalAxis.X, new SlotEnd(1e-8, 250), null);
            Assert.That(StaadInput.BuildMultilinear(tiny, 100).Sections[StaadInput.MultilinearBlock], Does.EndWith(" -0.00000001 0"));
            Assert.Throws<ArgumentNullException>(() => StaadInput.BuildMultilinear(null, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => StaadInput.BuildMultilinear(slot, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => StaadInput.BuildMultilinear(slot, 0));
            Assert.Throws<ArgumentException>(() =>
                StaadInput.BuildMultilinear(new SlotSupport(pin, GlobalAxis.X, new SlotEnd(1), null), 100));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaadInput.BuildMultilinear(new SlotSupport(pin, GlobalAxis.X, new SlotEnd(double.MaxValue, 250), null), 100));
        }
    }
}
