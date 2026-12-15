using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using StaadPro.Interop.Enums.SteelDesignCommands;
using StaadPro.Interop.Models.Commands;

namespace StaadPro.Interop.Services.Commands
{
    internal static class SteelDesignCommandCatalog
    {
        private const string ResourceName = "StaadPro.Interop.Catalogs.staadpro-2025-steel-design-commands.json";
        private static readonly Lazy<CatalogIndex> Catalog = new Lazy<CatalogIndex>(Load);

        internal static IReadOnlyList<SteelDesignCommandDescriptor> GetCommands(StaadSteelDesignCode designCode)
        {
            if (!Enum.IsDefined(typeof(StaadSteelDesignCode), designCode))
                throw new ArgumentOutOfRangeException(nameof(designCode));

            return Catalog.Value.Commands[designCode];
        }

        internal static SteelDesignCommandValidationResult Validate(SteelDesignCommandRequest request)
        {
            CatalogIndex catalog = Catalog.Value;
            var errors = new List<string>();
            var warnings = new List<string>();
            if (request == null)
            {
                errors.Add("A steel design command request is required.");
                return new SteelDesignCommandValidationResult(null, errors, warnings, null, null, null, null, catalog.Version);
            }

            SteelDesignCommandKey key = request.Key;
            SteelDesignCommandDescriptor descriptor = null;
            if (!catalog.Commands.TryGetValue(key.DesignCode, out IReadOnlyList<SteelDesignCommandDescriptor> commands))
                errors.Add($"Design code {(int)key.DesignCode} is not in the steel design catalog.");
            else if (key.CommandNumber <= 0)
                errors.Add("The command number must be positive.");
            else if (key.Keyword.Length == 0)
                errors.Add("The command keyword is required.");
            else
            {
                descriptor = commands.SingleOrDefault(entry => entry.Key.Equals(key));
                if (descriptor == null)
                    errors.Add($"Command {key.Keyword} ({key.CommandNumber}) is not listed for design code {(int)key.DesignCode}.");
            }

            if (descriptor?.SupportStatus == SteelDesignCatalogSupportStatus.Provisional)
            {
                const string provisional = "The catalog confirms the command identity. Native operand and assignment requirements remain provisional.";
                if (request.AllowProvisionalCatalogEntry)
                    warnings.Add(provisional);
                else
                    errors.Add(provisional + " AllowProvisionalCatalogEntry must be true to accept this entry.");
            }

            int[] integers = OrderOperands(request.IntegerOperands, operand => operand.Value, "integer", errors);
            double[] floats = OrderOperands(request.FloatOperands, operand => operand.Value, "floating-point", errors);
            string[] strings = OrderOperands(request.StringOperands, operand => operand.Value, "string", errors);
            foreach (SteelDesignFloatOperand operand in request.FloatOperands.Where(value => value != null))
            {
                if (!Enum.IsDefined(typeof(SteelDesignUnitDimension), operand.UnitDimension))
                    errors.Add($"Floating-point operand slot {operand.SlotIndex} has an undefined unit dimension.");
                else if (operand.UnitDimension != SteelDesignUnitDimension.Dimensionless &&
                    operand.UnitDimension != SteelDesignUnitDimension.Unspecified &&
                    string.IsNullOrWhiteSpace(operand.UnitContext) && string.IsNullOrWhiteSpace(request.SourceUnitContext))
                    errors.Add($"Floating-point operand slot {operand.SlotIndex} requires an explicit input-unit context.");
                if (double.IsNaN(operand.Value) || double.IsInfinity(operand.Value))
                    errors.Add($"Floating-point operand slot {operand.SlotIndex} must be finite.");
            }
            foreach (SteelDesignStringOperand operand in request.StringOperands.Where(value => value != null))
            {
                if (string.IsNullOrWhiteSpace(operand.Value))
                    errors.Add($"String operand slot {operand.SlotIndex} requires nonblank text.");
                else if (operand.Value.Any(char.IsControl))
                    errors.Add($"String operand slot {operand.SlotIndex} contains a control character.");
            }

            int[] assignmentIds = request.Assignment.TargetIds.ToArray();
            if (!Enum.IsDefined(typeof(SteelDesignAssignmentTargetKind), request.Assignment.TargetKind))
                errors.Add("The assignment target category is undefined.");
            if (assignmentIds.Any(id => id <= 0))
                errors.Add("Assignment IDs must be positive.");
            if (assignmentIds.Distinct().Count() != assignmentIds.Length)
                errors.Add("Assignment IDs must be distinct.");

            return new SteelDesignCommandValidationResult(descriptor, errors, warnings, integers, floats,
                strings, assignmentIds, catalog.Version);
        }

        private static TValue[] OrderOperands<TOperand, TValue>(IReadOnlyList<TOperand> operands,
            Func<TOperand, TValue> selectValue, string family, List<string> errors) where TOperand : SteelDesignOperand
        {
            TOperand[] ordered = operands.Where(operand => operand != null).OrderBy(operand => operand.SlotIndex).ToArray();
            if (ordered.Length != operands.Count)
                errors.Add($"The {family} operand family contains a null entry.");
            if (ordered.Select(operand => operand.SlotIndex).Distinct().Count() != ordered.Length)
                errors.Add($"The {family} operand family contains duplicate slot indices.");
            for (int index = 0; index < ordered.Length; index++)
            {
                if (ordered[index].SlotIndex != index)
                {
                    errors.Add($"The {family} operand slots must be contiguous from zero. Expected slot {index}.");
                    break;
                }
            }
            return ordered.Select(selectValue).ToArray();
        }

        private static CatalogIndex Load()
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

        private static CatalogIndex Index(CatalogData data)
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
            return new CatalogIndex(data.Version, result);
        }

        private sealed class CatalogIndex
        {
            internal CatalogIndex(string version, Dictionary<StaadSteelDesignCode, IReadOnlyList<SteelDesignCommandDescriptor>> commands)
            {
                Version = version;
                Commands = commands;
            }

            internal string Version { get; }
            internal Dictionary<StaadSteelDesignCode, IReadOnlyList<SteelDesignCommandDescriptor>> Commands { get; }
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
