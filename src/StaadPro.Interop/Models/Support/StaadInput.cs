using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using StaadPro.Interop.Enums;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Formats detached STAAD input for ordinary supports.</summary>
    public static class StaadInput
    {
        private static readonly string[] Degrees = { "FX", "FY", "FZ", "MX", "MY", "MZ" };
        private const int CommandWidth = 78;

        /// <summary>Formats one ordinary global support declaration for use below a STAAD SUPPORTS header.</summary>
        /// <param name="support">Support node and its six global degrees in FX, FY, FZ, MX, MY and MZ order. Supply spring stiffnesses in the model units for each degree.</param>
        /// <returns>Invariant STAAD input text. A fully restrained node emits FIXED. Otherwise FIXED BUT carries releases followed by spring terms. Long declarations use a hyphen and a line feed between continuation lines.</returns>
        /// <remarks>Formats the supplied restraint without changing it. Fixed degrees are implicit. A spring field contains its degree and a positive stiffness in plain decimal notation. This managed formatter performs no model edit or file write.</remarks>
        /// <exception cref="ArgumentNullException">The support is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A stiffness field exceeds the supported STAAD command width.</exception>
        /// <example><code>
        /// var pin = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, StaadPro.Interop.Enums.GlobalAxis.X);
        /// string declaration = StaadPro.Interop.Models.Support.StaadInput.FormatLinearSupport(pin);
        /// System.Console.WriteLine(declaration);
        /// </code></example>
        public static string FormatLinearSupport(SlotBaseRestraints support)
        {
            if (support == null)
                throw new ArgumentNullException(nameof(support));

            string node = support.Node.ToString(CultureInfo.InvariantCulture);
            var releases = new List<string>();
            var springs = new List<string>();
            for (int i = 0; i < Degrees.Length; i++)
            {
                var restraint = support.Degrees[i];
                if (restraint.Kind == SlotDofKind.Released)
                    releases.Add(Degrees[i]);
                if (restraint.Kind == SlotDofKind.Spring)
                    springs.Add("K" + Degrees[i] + " " + FormatStiffness(restraint.Stiffness));
            }
            releases.AddRange(springs);
            return releases.Count == 0 ? node + " FIXED" : FormatLines(node + " FIXED BUT", releases);
        }

        /// <summary>Placement key for the ordinary support declaration below SUPPORTS.</summary>
        public const string SupportLines = "SUPPORT_LINES";

        /// <summary>Placement key for the node and degree below SPRING COMPRESSION.</summary>
        public const string CompressionSpringBlock = "COMPRESSION_SPRING_BLOCK";

        /// <summary>Placement key for the node and degree below SPRING TENSION.</summary>
        public const string TensionSpringBlock = "TENSION_SPRING_BLOCK";

        /// <summary>Builds the STAAD support and spring attribute lines for one zero-clearance translational spring.</summary>
        /// <param name="support">Node and six ordinary global restraints. The selected translation must have a positive spring stiffness in the model's input units.</param>
        /// <param name="axis">The global translation to make one-way.</param>
        /// <param name="compressionOnly">True selects compression-only behavior. False selects tension-only behavior.</param>
        /// <returns>Two placement-keyed fragments. Insert the ordinary declaration below SUPPORTS. Insert the node and selected spring degree below the appropriate SPRING COMPRESSION or SPRING TENSION header.</returns>
        /// <remarks>Preserves all other restraints. Reuses the invariant decimal support formatter, including its line continuations. This prepares text without editing a model or writing a file. Coordinate the command with the model's analysis and spring definitions.</remarks>
        /// <exception cref="ArgumentNullException">The support is null.</exception>
        /// <exception cref="ArgumentException">The selected translation is not a spring.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The axis is undefined or a stiffness field exceeds the command width.</exception>
        /// <example><code>
        /// var k = StaadPro.Interop.Models.Support.SlotDofRestraint.Spring(2500.5);
        /// var fixedDof = StaadPro.Interop.Models.Support.SlotDofRestraint.Fixed;
        /// var restraint = new StaadPro.Interop.Models.Support.SlotBaseRestraints(17, fixedDof, k, fixedDof, fixedDof, fixedDof, fixedDof);
        /// var text = StaadPro.Interop.Models.Support.StaadInput.BuildZeroClearanceSpring(restraint, StaadPro.Interop.Enums.GlobalAxis.Y, compressionOnly: true);
        /// System.Console.WriteLine(text.Sections[StaadPro.Interop.Models.Support.StaadInput.CompressionSpringBlock]);
        /// </code></example>
        public static StaadSupportCommands BuildZeroClearanceSpring(SlotBaseRestraints support, GlobalAxis axis, bool compressionOnly)
        {
            if (support == null)
                throw new ArgumentNullException(nameof(support));
            if (axis != GlobalAxis.X && axis != GlobalAxis.Y && axis != GlobalAxis.Z)
                throw new ArgumentOutOfRangeException(nameof(axis));
            int index = (int)axis;
            if (support.Degrees[index].Kind != SlotDofKind.Spring)
                throw new ArgumentException("Assign a positive stiffness on the selected translation.", nameof(support));

            string node = support.Node.ToString(CultureInfo.InvariantCulture);
            string block = compressionOnly ? CompressionSpringBlock : TensionSpringBlock;
            var sections = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [SupportLines] = FormatLinearSupport(support),
                [block] = node + " K" + Degrees[index]
            };
            return new StaadSupportCommands(sections, support.Node);
        }

        private static readonly Regex TemplateMarker = new Regex(@"^\s*\*\s*\{\{SLOT:([A-Z_]+)\}\}\s*$", RegexOptions.CultureInvariant);
        private static readonly Dictionary<string, string> TemplateSections = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [SupportLines] = null,
            ["JOINT_LINES"] = null,
            ["INCIDENCE_LINES"] = null,
            ["PROPERTY_LINES"] = null,
            ["CONSTANT_LINES"] = null,
            ["TRUSS_BLOCK"] = "MEMBER TRUSS",
            ["MULTILINEAR_BLOCK"] = "MULTILINEAR SPRINGS",
            ["CASE_DISPLACEMENT_BLOCK"] = "SUPPORT DISPL",
            [CompressionSpringBlock] = "SPRING COMPRESSION",
            [TensionSpringBlock] = "SPRING TENSION"
        };

        /// <summary>Inserts placement-keyed support command fragments into a caller-supplied STAAD input template.</summary>
        /// <param name="template">Model text with explicit whole-line markers such as * {{SLOT:SUPPORT_LINES}}. Place the support marker below the SUPPORTS header. Place block markers where the corresponding command headers belong.</param>
        /// <param name="supports">One or more command sets to insert, in input order. Each main or auxiliary node number and each auxiliary member number can occur only once in the same category of IDs.</param>
        /// <returns>New model text with commands at the matching markers and unused recognized markers removed. The result uses CRLF when the template contains CRLF and LF otherwise.</returns>
        /// <remarks>Supplies the header at a populated SPRING COMPRESSION or SPRING TENSION block marker. Leaves ordinary template lines in place and inserts support lines under the caller's existing header. Requires a unique marker for every populated section. This operation works with text and performs no file or COM operations.</remarks>
        /// <exception cref="ArgumentNullException">The template is null.</exception>
        /// <exception cref="ArgumentException">The commands are empty, contain null entries or duplicate IDs, or mix incompatible spring and displacement sections.</exception>
        /// <exception cref="InvalidOperationException">A marker is unknown or repeated, or a command section has no marker.</exception>
        /// <example><code>
        /// var spring = StaadPro.Interop.Models.Support.SlotDofRestraint.Spring(2500.5);
        /// var support = new StaadPro.Interop.Models.Support.SlotBaseRestraints(17, spring, default, default, default, default, default);
        /// var commands = StaadPro.Interop.Models.Support.StaadInput.BuildZeroClearanceSpring(support, StaadPro.Interop.Enums.GlobalAxis.X, compressionOnly: true);
        /// string template = "SUPPORTS\n* {{SLOT:SUPPORT_LINES}}\n* {{SLOT:COMPRESSION_SPRING_BLOCK}}\nFINISH";
        /// System.Console.WriteLine(StaadPro.Interop.Models.Support.StaadInput.ApplyToTemplate(template, commands));
        /// </code></example>
        public static string ApplyToTemplate(string template, params StaadSupportCommands[] supports)
        {
            if (template == null)
                throw new ArgumentNullException(nameof(template));
            if (supports == null || supports.Length == 0)
                throw new ArgumentException("Supply at least one commands object.", nameof(supports));

            var commands = (StaadSupportCommands[])supports.Clone();
            var nodes = new HashSet<int>();
            var members = new HashSet<int>();
            foreach (var item in commands)
            {
                if (item == null)
                    throw new ArgumentException("A commands object is null.", nameof(supports));
                if (!nodes.Add(item.SupportNode) || (item.AuxiliaryNode is int node && !nodes.Add(node)) ||
                    (item.AuxiliaryMember is int member && !members.Add(member)))
                    throw new ArgumentException("The commands contain a repeated node or auxiliary member ID.", nameof(supports));
            }

            var sections = commands.SelectMany(item => item.Sections).ToLookup(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
            if (sections.Contains("MULTILINEAR_BLOCK") && (sections.Contains("CASE_DISPLACEMENT_BLOCK") ||
                sections.Contains(CompressionSpringBlock) || sections.Contains(TensionSpringBlock)))
                throw new ArgumentException("Use a separate model for multilinear spring analysis.", nameof(supports));

            string[] lines = Regex.Split(template, "\r\n|\n|\r");
            string newLine = template.Contains("\r\n") ? "\r\n" : "\n";
            var result = new List<string>(lines.Length);
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (string line in lines)
            {
                Match marker = TemplateMarker.Match(line);
                if (!marker.Success)
                {
                    result.Add(line);
                    continue;
                }

                string key = marker.Groups[1].Value;
                if (!TemplateSections.TryGetValue(key, out string header) || !used.Add(key))
                    throw new InvalidOperationException($"Unknown or repeated support template marker {key}.");
                if (!sections.Contains(key))
                    continue;
                if (header != null)
                    result.Add(header);
                foreach (string value in sections[key])
                    result.AddRange(value.Split('\n'));
            }

            string[] missing = sections.Select(section => section.Key).Where(key => !used.Contains(key)).ToArray();
            if (missing.Length != 0)
                throw new InvalidOperationException("Missing support template markers " + string.Join(", ", missing) + ".");
            return string.Join(newLine, result);
        }

        private static string FormatStiffness(double value)
        {
            string text = value.ToString("R", CultureInfo.InvariantCulture);
            int separator = text.IndexOf('E');
            if (separator < 0)
                return text;

            string mantissa = text.Substring(0, separator);
            int exponent = int.Parse(text.Substring(separator + 1), CultureInfo.InvariantCulture);
            int decimalPoint = mantissa.IndexOf('.');
            int position = (decimalPoint < 0 ? mantissa.Length : decimalPoint) + exponent;
            string digits = mantissa.Replace(".", string.Empty);
            if (position <= 0)
                return "0." + new string('0', -position) + digits;
            if (position >= digits.Length)
                return digits + new string('0', position - digits.Length);
            return digits.Insert(position, ".");
        }

        private static string FormatLines(string prefix, IEnumerable<string> fields)
        {
            var lines = new List<string>();
            string line = prefix;
            foreach (string field in fields)
            {
                if (field.Length > CommandWidth - 2)
                    throw new ArgumentOutOfRangeException("support", "A spring stiffness field exceeds the STAAD command width.");
                if (line.Length + 1 + field.Length > CommandWidth - 2)
                {
                    lines.Add(line + " -");
                    line = field;
                }
                else
                {
                    line += " " + field;
                }
            }
            lines.Add(line);
            return string.Join("\n", lines);
        }
    }
}
