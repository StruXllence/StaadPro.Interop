using System;
using System.IO;
using System.Text;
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

        [Test]
        public void WritesNewModelAndPreservesExistingFilesOnFailure()
        {
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string template = Path.Combine(directory, "template.std");
            string output = Path.Combine(directory, "model.std");
            string rejected = Path.Combine(directory, "rejected.std");
            var encoding = new UTF8Encoding(false, true);
            const string text = "STAAD SPACE\r\n* Test Ω\r\nSUPPORTS\r\n* {{SLOT:SUPPORT_LINES}}\r\n* {{SLOT:COMPRESSION_SPRING_BLOCK}}\r\nFINISH";
            try
            {
                File.WriteAllText(template, text, new UTF8Encoding(true, true));
                var commands = Spring(17, true);
                StaadInput.WriteNewModel(template, output, encoding, commands);
                Assert.That(File.ReadAllBytes(output), Is.EqualTo(encoding.GetBytes(StaadInput.ApplyToTemplate(text, commands))));
                Assert.Throws<IOException>(() => StaadInput.WriteNewModel(template, output, encoding, Spring(19, true)));
                Assert.That(File.ReadAllText(output, encoding), Does.Contain("17 FIXED BUT"));
                Assert.That(File.ReadAllText(template, encoding), Is.EqualTo(text));

                Assert.Throws<InvalidOperationException>(() => StaadInput.WriteNewModel(template, rejected, encoding, Spring(19, false)));
                Assert.Throws<EncoderFallbackException>(() => StaadInput.WriteNewModel(template, rejected,
                    Encoding.GetEncoding("us-ascii", EncoderFallback.ExceptionFallback, DecoderFallback.ReplacementFallback), commands));
                Assert.That(Directory.GetFiles(directory), Is.EquivalentTo(new[] { template, output }));
            }
            finally
            {
                File.Delete(template);
                File.Delete(output);
                File.Delete(rejected);
                Directory.Delete(directory);
            }
        }

        private static StaadSupportCommands Spring(int node, bool compressionOnly)
        {
            var restraints = new SlotBaseRestraints(node, SlotDofRestraint.Spring(12.5), default, default, default, default, default);
            return StaadInput.BuildZeroClearanceSpring(restraints, GlobalAxis.X, compressionOnly);
        }
    }
}
