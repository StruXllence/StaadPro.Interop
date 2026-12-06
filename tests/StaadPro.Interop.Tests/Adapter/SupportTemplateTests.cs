using System;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class SupportTemplateTests
    {
        [TestCase("\n")]
        [TestCase("\r\n")]
        public void FillsCommandSectionsInOrderAndRemovesUnusedMarkers(string endOfLine)
        {
            string template = string.Join(endOfLine, "STAAD SPACE", "* Retain this line", "SUPPORTS",
                "  * {{SLOT:SUPPORT_LINES}}  ", "* {{SLOT:COMPRESSION_SPRING_BLOCK}}",
                "* {{SLOT:TENSION_SPRING_BLOCK}}", "* {{SLOT:MULTILINEAR_BLOCK}}", "FINISH", "");
            string actual = StaadInput.ApplyToTemplate(template, Spring(9, false), Spring(17, true), Spring(4, true));

            string expected = string.Join(endOfLine, "STAAD SPACE", "* Retain this line", "SUPPORTS",
                "9 FIXED BUT KFX 12.5", "17 FIXED BUT KFX 12.5", "4 FIXED BUT KFX 12.5",
                "SPRING COMPRESSION", "17 KFX", "4 KFX", "SPRING TENSION", "9 KFX", "FINISH", "");
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("* {{SLOT:UNRECOGNIZED}}", "UNRECOGNIZED")]
        [TestCase("* {{SLOT:SUPPORT_LINES}}\n* {{SLOT:SUPPORT_LINES}}", "repeated")]
        [TestCase("* {{SLOT:SUPPORT_LINES}}", "COMPRESSION_SPRING_BLOCK")]
        public void RejectsUnusableMarkerSets(string template, string diagnostic)
        {
            var error = Assert.Throws<InvalidOperationException>(() => StaadInput.ApplyToTemplate(template, Spring(17, true)));
            Assert.That(error.Message, Does.Contain(diagnostic));
        }

        [Test]
        public void RejectsDuplicateSupportNodesAndMissingCommands()
        {
            const string template = "* {{SLOT:SUPPORT_LINES}}\n* {{SLOT:COMPRESSION_SPRING_BLOCK}}";
            Assert.Throws<ArgumentNullException>(() => StaadInput.ApplyToTemplate(null, Spring(17, true)));
            Assert.Throws<ArgumentException>(() => StaadInput.ApplyToTemplate(template));
            Assert.Throws<ArgumentException>(() => StaadInput.ApplyToTemplate(template, new StaadSupportCommands[] { null }));
            Assert.Throws<ArgumentException>(() => StaadInput.ApplyToTemplate(template, Spring(17, true), Spring(17, true)));
        }

        private static StaadSupportCommands Spring(int node, bool compressionOnly)
        {
            var restraints = new SlotBaseRestraints(node, SlotDofRestraint.Spring(12.5), default, default, default, default, default);
            return StaadInput.BuildZeroClearanceSpring(restraints, GlobalAxis.X, compressionOnly);
        }
    }
}
