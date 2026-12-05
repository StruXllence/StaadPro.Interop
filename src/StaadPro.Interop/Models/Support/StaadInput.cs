using System;
using System.Collections.Generic;
using System.Globalization;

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
