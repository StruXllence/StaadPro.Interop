using System;
using System.Collections.Generic;
using System.Globalization;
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
