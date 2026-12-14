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
