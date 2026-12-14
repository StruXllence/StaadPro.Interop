using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using StaadPro.Interop.Enums.SteelDesignCommands;
using StaadPro.Interop.Models.Commands;

namespace StaadPro.Interop.Services.Commands
{
    internal static class SteelDesignCommandCatalog
    {
        private const string ResourceName = "StaadPro.Interop.Catalogs.staadpro-2025-steel-design-commands.json";
        private static readonly Lazy<Dictionary<StaadSteelDesignCode, IReadOnlyList<SteelDesignCommandDescriptor>>> Catalog =
            new Lazy<Dictionary<StaadSteelDesignCode, IReadOnlyList<SteelDesignCommandDescriptor>>>(Load);

        internal static IReadOnlyList<SteelDesignCommandDescriptor> GetCommands(StaadSteelDesignCode designCode)
        {
            if (!Enum.IsDefined(typeof(StaadSteelDesignCode), designCode))
                throw new ArgumentOutOfRangeException(nameof(designCode));

            return Catalog.Value[designCode];
        }

        private static Dictionary<StaadSteelDesignCode, IReadOnlyList<SteelDesignCommandDescriptor>> Load()
        {
            using (Stream stream = typeof(SteelDesignCommandCatalog).Assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("The embedded steel design command catalog is unavailable.");

                try
                {
                    using (var reader = new JsonTextReader(new StreamReader(stream)))
                        return Index(new JsonSerializer().Deserialize<CatalogData>(reader));
                }
                catch (JsonException error)
                {
                    throw new InvalidOperationException("The embedded steel design command catalog is invalid.", error);
                }
            }
        }

        private static Dictionary<StaadSteelDesignCode, IReadOnlyList<SteelDesignCommandDescriptor>> Index(CatalogData data)
        {
            int expectedCodes = Enum.GetValues(typeof(StaadSteelDesignCode)).Length;
            if (data?.Codes == null || data.Codes.Length != expectedCodes || data.Groups == null ||
                data.Groups.Length != 38 || string.IsNullOrWhiteSpace(data.Version) ||
                data.SourceSha256 != "F59F4093BD9FC61795A352B16FDF4CDBBC075409898B00A4D43845137F9AD11A")
                throw new InvalidOperationException("The embedded steel design catalog metadata differs from the reviewed version.");

            var groups = new Dictionary<string, CommandGroup>(StringComparer.Ordinal);
            int nativeRows = 0;
            foreach (CommandGroup group in data.Groups)
            {
                if (group == null || string.IsNullOrWhiteSpace(group.Name) || group.Table <= 0 ||
                    group.Commands == null || group.Commands.Length == 0 || groups.ContainsKey(group.Name))
                    throw new InvalidOperationException("The embedded steel design catalog contains an invalid command group.");

                groups.Add(group.Name, group);
                nativeRows += group.Commands.Length;
                foreach (CommandRow command in group.Commands)
                    if (command == null || command.Number <= 0 || string.IsNullOrWhiteSpace(command.Keyword))
                        throw new InvalidOperationException("The embedded steel design catalog contains an invalid command identifier.");
            }
            if (nativeRows != 1066)
                throw new InvalidOperationException("The embedded steel design catalog has an unexpected command count.");

            var result = new Dictionary<StaadSteelDesignCode, IReadOnlyList<SteelDesignCommandDescriptor>>(expectedCodes);
            foreach (CodeRow row in data.Codes)
            {
                if (row == null || !Enum.IsDefined(typeof(StaadSteelDesignCode), row.Id) ||
                    string.IsNullOrWhiteSpace(row.Name) || result.ContainsKey((StaadSteelDesignCode)row.Id))
                    throw new InvalidOperationException("The embedded steel design catalog contains an invalid code mapping.");

                var code = (StaadSteelDesignCode)row.Id;
                if (row.Group == null)
                {
                    result.Add(code, Array.Empty<SteelDesignCommandDescriptor>());
                    continue;
                }
                if (!groups.TryGetValue(row.Group, out CommandGroup group))
                    throw new InvalidOperationException("The steel design code maps to an unknown catalog command group.");

                var descriptors = new List<SteelDesignCommandDescriptor>(group.Commands.Length);
                var keys = new HashSet<SteelDesignCommandKey>();
                string provenance = $"Bentley OpenSTAAD 2025 help, {group.Name}, table {group.Table}. SHA-256 {data.SourceSha256}.";
                foreach (CommandRow command in group.Commands)
                {
                    var key = new SteelDesignCommandKey(code, command.Number, command.Keyword.Trim().ToUpperInvariant());
                    // The source repeats FYLD 9100 for AISC N690 1994. Preserve the first documented row.
                    if (keys.Add(key))
                        descriptors.Add(new SteelDesignCommandDescriptor(key, row.Name, group.Name, group.Table, data.Version, provenance));
                    else if (code != StaadSteelDesignCode.AiscN690_1994 || key.CommandNumber != 9100 || key.Keyword != "FYLD")
                        throw new InvalidOperationException("The embedded steel design catalog contains an unexpected duplicate command.");
                }
                result.Add(code, descriptors.AsReadOnly());
            }
            return result;
        }

        private sealed class CatalogData
        {
            public string Version { get; set; }
            public string SourceSha256 { get; set; }
            public CodeRow[] Codes { get; set; }
            public CommandGroup[] Groups { get; set; }
        }

        private sealed class CodeRow
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Group { get; set; }
        }

        private sealed class CommandGroup
        {
            public string Name { get; set; }
            public int Table { get; set; }
            public CommandRow[] Commands { get; set; }
        }

        private sealed class CommandRow
        {
            public int Number { get; set; }
            public string Keyword { get; set; }
        }
    }
}
