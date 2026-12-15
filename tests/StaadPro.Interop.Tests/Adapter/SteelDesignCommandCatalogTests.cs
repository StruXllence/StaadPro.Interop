using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Enums.SteelDesignCommands;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Commands;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class SteelDesignCommandCatalogTests
    {
        [Test]
        public void ValidatesAnOptedInCommandAndOrdersEachOperandFamilyWithoutNativeCalls()
        {
            var native = new CommandsSupportFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new CommandsSupportFixture.Root { Command = native }))
            {
                var commands = wrapper.Commands;
                var key = new SteelDesignCommandKey(StaadSteelDesignCode.Aisc360_16, 9010, " code ");
                var integers = new[] { new SteelDesignIntegerOperand(1, 20), new SteelDesignIntegerOperand(0, -5) };
                var request = new SteelDesignCommandRequest(key, integers,
                    new[] { new SteelDesignFloatOperand(0, 2.5, SteelDesignUnitDimension.Length) },
                    new[] { new SteelDesignStringOperand(0, " user value ") },
                    new SteelDesignAssignment(SteelDesignAssignmentTargetKind.Members, new[] { 23, 11 }),
                    sourceUnitContext: "m", allowProvisionalCatalogEntry: true);
                integers[0] = null;

                var result = commands.ValidateSteelDesignCommand(request: request);

                Assert.That(result.IsValid, Is.True);
                Assert.That(result.Descriptor, Is.SameAs(commands.GetSteelDesignCommands(StaadSteelDesignCode.Aisc360_16)[0]));
                Assert.That(result.CatalogVersion, Is.EqualTo(result.Descriptor.CatalogVersion));
                Assert.That(result.Warnings, Has.Some.Contains("provisional"));
                Assert.That(result.IntegerValues, Is.EqualTo(new[] { -5, 20 }));
                Assert.That(result.FloatValues, Is.EqualTo(new[] { 2.5 }));
                Assert.That(result.StringValues, Is.EqualTo(new[] { " user value " }));
                Assert.That(result.AssignmentIds, Is.EqualTo(new[] { 23, 11 }));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void RejectsMissingRequestsMismatchedKeysAndUnacceptedProvisionalEntries()
        {
            var native = new CommandsSupportFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new CommandsSupportFixture.Root { Command = native }))
            {
                var commands = new StaadPro.Interop.Adapters.Models.OSCommandsAdapter(wrapper);
                var known = commands.GetSteelDesignCommands(StaadSteelDesignCode.Aisc360_16)[0];
                var unaccepted = commands.ValidateSteelDesignCommand(new SteelDesignCommandRequest(known.Key));
                Assert.That(unaccepted.IsValid, Is.False);
                Assert.That(unaccepted.Descriptor, Is.SameAs(known));
                Assert.That(unaccepted.Errors, Has.Some.Contains("AllowProvisionalCatalogEntry"));
                var wrongKeyword = new SteelDesignCommandKey(known.Key.DesignCode, known.Key.CommandNumber, "OTHER");
                var mismatch = commands.ValidateSteelDesignCommand(new SteelDesignCommandRequest(wrongKeyword,
                    allowProvisionalCatalogEntry: true));
                Assert.That(mismatch.IsValid, Is.False);
                Assert.That(mismatch.Descriptor, Is.Null);
                var missing = commands.ValidateSteelDesignCommand(request: null);
                Assert.That(missing.IsValid, Is.False);
                Assert.That(missing.CatalogVersion, Is.EqualTo(known.CatalogVersion));
                Assert.That(missing.IntegerValues, Is.Empty);
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void ReportsMalformedOperandAndAssignmentFamiliesTogether()
        {
            var native = new CommandsSupportFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new CommandsSupportFixture.Root { Command = native }))
            {
                var commands = wrapper.Commands;
                var request = new SteelDesignCommandRequest(new SteelDesignCommandKey(StaadSteelDesignCode.Aisc360_16, 9010, "CODE"),
                    new[] { new SteelDesignIntegerOperand(1, 4), null, new SteelDesignIntegerOperand(1, 5) },
                    new[] { new SteelDesignFloatOperand(0, double.PositiveInfinity, SteelDesignUnitDimension.Stress) },
                    new[] { new SteelDesignStringOperand(0, "row\nend") },
                    new SteelDesignAssignment((SteelDesignAssignmentTargetKind)100, new[] { 0, 3, 3 }),
                    allowProvisionalCatalogEntry: true);

                var result = commands.ValidateSteelDesignCommand(request);
                Assert.That(result.IsValid, Is.False);
                foreach (string expected in new[] { "null entry", "duplicate slot", "contiguous", "input-unit context",
                    "finite", "control character", "category", "positive", "distinct" })
                    Assert.That(result.Errors, Has.Some.Contains(expected));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void ListsDocumentedCodesAndExactIdentifiersWithoutNativeDispatch()
        {
            var native = new CommandsSupportFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new CommandsSupportFixture.Root { Command = native }))
            {
                var commands = wrapper.Commands;
                int covered = 0;
                foreach (StaadSteelDesignCode code in Enum.GetValues(typeof(StaadSteelDesignCode)))
                {
                    var entries = commands.GetSteelDesignCommands(code);
                    if (code == StaadSteelDesignCode.AiscAsd)
                        Assert.That(entries, Is.Empty);
                    else
                        Assert.That(entries, Is.Not.Empty);
                    Assert.That(entries.All(entry => entry.Key.DesignCode == code), Is.True);
                    Assert.That(entries.Select(entry => entry.Key).Distinct().Count(), Is.EqualTo(entries.Count));
                    covered++;
                }
                Assert.That(covered, Is.EqualTo(49));

                var known = commands.GetSteelDesignCommands(StaadSteelDesignCode.Aisc360_16);
                Assert.That(known[0].Key.Keyword, Is.EqualTo("CODE"));
                Assert.That(known[0].Key.CommandNumber, Is.EqualTo(9010));
                Assert.That(known[0].SourceTable, Is.EqualTo(1));
                Assert.That(known[0].SupportStatus, Is.EqualTo(SteelDesignCatalogSupportStatus.Provisional));
                Assert.That(known[0].CatalogVersion, Does.StartWith("STAAD.Pro-2025"));
                Assert.That(known[0].Provenance, Does.Contain("SHA-256"));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void RejectsUnknownCodesAndKeepsTheCatalogReadOnlyAndDeduplicated()
        {
            using (var wrapper = new OpenStaadWrapper(new CommandsSupportFixture.Root { Command = new CommandsSupportFixture.Native() }))
            {
                var commands = wrapper.Commands;
                Assert.Throws<ArgumentOutOfRangeException>(() => commands.GetSteelDesignCommands((StaadSteelDesignCode)0));
                var entries = commands.GetSteelDesignCommands(StaadSteelDesignCode.AiscN690_1994);
                Assert.That(entries.Count(item => item.Key.Keyword == "FYLD" && item.Key.CommandNumber == 9100), Is.EqualTo(1));
                Assert.That(commands.GetSteelDesignCommands(StaadSteelDesignCode.AiscN690_1994), Is.SameAs(entries));
                Assert.Throws<NotSupportedException>(() => ((IList<SteelDesignCommandDescriptor>)entries).Clear());
            }
        }
    }
}
