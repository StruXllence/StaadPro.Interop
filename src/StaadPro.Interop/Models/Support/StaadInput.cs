using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using StaadPro.Interop.Enums;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Formats detached STAAD input for ordinary supports.</summary>
    public static class StaadInput
    {
        private static readonly string[] Degrees = { "FX", "FY", "FZ", "MX", "MY", "MZ" };
        private const int CommandWidth = 78;

        /// <summary>Formats a displacement and spring stiffness pair for a STAAD multilinear spring entry.</summary>
        /// <param name="displacement">Finite signed displacement. Use the active input units of the target degree of freedom.</param>
        /// <param name="stiffness">Finite nonnegative spring constant in the input units of the target degree of freedom. Zero specifies zero spring stiffness for the corresponding interval.</param>
        /// <returns>Two invariant decimal fields separated by one space, ready for a SPRINGS entry in a MULTILINEAR SPRINGS block.</returns>
        /// <remarks>
        /// Use the fragment with a supported degree that has an initial spring. STAAD uses at least two
        /// pairs, ordered by increasing displacement. This method formats one pair from the supplied values.
        /// Use <see cref="BuildMultilinear"/> to build a complete curve from a sliding support model.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">Displacement is nonfinite or stiffness is negative or nonfinite.</exception>
        /// <exception cref="ArgumentException">The complete pair exceeds the available STAAD command width.</exception>
        /// <example><code>
        /// string point = StaadPro.Interop.Models.Support.StaadInput.FormatMultilinearSpringPoint(-0.125, 2500);
        /// Console.WriteLine(point);
        /// </code></example>
        public static string FormatMultilinearSpringPoint(double displacement, double stiffness)
        {
            if (double.IsNaN(displacement) || double.IsInfinity(displacement))
                throw new ArgumentOutOfRangeException(nameof(displacement));
            if (stiffness < 0 || double.IsNaN(stiffness) || double.IsInfinity(stiffness))
                throw new ArgumentOutOfRangeException(nameof(stiffness));

            return RequireSpringPointWidth(FormatPair(displacement, stiffness == 0 ? 0 : stiffness));
        }

        /// <summary>Formats the multilinear spring breakpoint at a configured elastic sliding stop.</summary>
        /// <param name="slot">The sliding support with elastic stops and no open-state springs.</param>
        /// <param name="state">The negative or positive contact direction whose stop supplies the breakpoint.</param>
        /// <returns>Invariant displacement and stiffness fields in the supplied model units.</returns>
        /// <remarks>
        /// Use this overload to obtain an individual breakpoint from a slot. At the negative clearance, stiffness becomes zero for the open travel interval.
        /// At the positive clearance, stiffness becomes the positive stop's stiffness. Two zero-clearance stops share one breakpoint with the positive stop's stiffness.
        /// The scalar overload formats any supplied pair. <see cref="BuildMultilinear"/> adds the leading point, builds the ordered curve and prepares the initial support.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="slot"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="state"/> is Open or undefined.</exception>
        /// <exception cref="ArgumentException">The requested stop is absent, the slot is ineligible for a multilinear spring, or the pair exceeds the command width.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, null, new StaadPro.Interop.Models.Support.SlotEnd(0.125, 2500));
        /// System.Console.WriteLine(StaadPro.Interop.Models.Support.StaadInput.FormatMultilinearSpringPoint(slot, StaadPro.Interop.Models.Support.SlotContactState.Positive));
        /// </code></example>
        public static string FormatMultilinearSpringPoint(SlotSupport slot, SlotContactState state)
        {
            if (!SlotAnalysis.CanUseMultilinear(slot))
                throw new ArgumentException("Use elastic stops and an open support without springs.", nameof(slot));

            SlotEnd stop = slot.GetContactStop(state);
            if (state == SlotContactState.Negative && stop.Clearance == 0 && slot.Positive?.Clearance == 0)
                return RequireSpringPointWidth(FormatStopPoint(slot.Positive, SlotContactState.Positive));

            return RequireSpringPointWidth(FormatStopPoint(stop, state));
        }

        /// <summary>Calculates the auxiliary axial member area for a specified elastic sliding-stop stiffness.</summary>
        /// <param name="stopStiffness">Positive, finite stop stiffness in force per length.</param>
        /// <param name="memberLength">Positive, finite length of the auxiliary member in the model's length units.</param>
        /// <param name="elasticModulus">Positive, finite elastic modulus in force per squared length.</param>
        /// <returns>The cross-sectional area in squared model length units that gives the specified axial stiffness.</returns>
        /// <remarks>
        /// <para>The calculation uses <c>stopStiffness / elasticModulus * memberLength</c>. Supply consistent units and use the length represented by the member coordinates.</para>
        /// <para>Use this method to size the auxiliary section independently. <see cref="BuildContact"/> computes the area from the placed geometry and produces the complete support and member commands.</para>
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">An input is zero, negative or nonfinite.</exception>
        /// <exception cref="ArgumentException">The computed area is zero or nonfinite in double precision.</exception>
        /// <example><code>
        /// double area = StaadPro.Interop.Models.Support.StaadInput.CalculateAxialStopArea(
        ///     stopStiffness: 2000, memberLength: 4, elasticModulus: 80000);
        /// System.Console.WriteLine(area);
        /// </code></example>
        public static double CalculateAxialStopArea(double stopStiffness, double memberLength, double elasticModulus)
        {
            if (!IsPositiveFinite(stopStiffness))
                throw new ArgumentOutOfRangeException(nameof(stopStiffness));
            if (!IsPositiveFinite(memberLength))
                throw new ArgumentOutOfRangeException(nameof(memberLength));
            if (!IsPositiveFinite(elasticModulus))
                throw new ArgumentOutOfRangeException(nameof(elasticModulus));

            return CalculateAxialStopArea(stopStiffness, memberLength, elasticModulus, null);
        }

        /// <summary>Formats one signed global translation for a STAAD SUPPORT DISPL block.</summary>
        /// <param name="node">Positive analytical node number in the input model.</param>
        /// <param name="axis">Global X, Y or Z translation, mapped to FX, FY or FZ.</param>
        /// <param name="displacement">Finite signed translation in the active input length unit of the load case.</param>
        /// <returns>The command body with the node, direction and invariant decimal value. A long entry uses a STAAD continuation line.</returns>
        /// <remarks>
        /// Place the returned text below the SUPPORT DISPL header for the intended primary load case.
        /// The selected node and direction require a compatible support in that case. Negative values act
        /// opposite to the positive global axis. Unit selection and any model validation are the caller's responsibility.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">The node is nonpositive, the axis is undefined, or the displacement is nonfinite or too wide for a STAAD numeric field.</exception>
        /// <example><code>
        /// string entry = StaadPro.Interop.Models.Support.StaadInput.FormatSupportDisplacement(
        ///     17, StaadPro.Interop.Enums.GlobalAxis.Y, -0.125);
        /// Console.WriteLine(entry);
        /// </code></example>
        public static string FormatSupportDisplacement(int node, GlobalAxis axis, double displacement)
        {
            if (node <= 0)
                throw new ArgumentOutOfRangeException(nameof(node));
            if (axis is not (GlobalAxis.X or GlobalAxis.Y or GlobalAxis.Z))
                throw new ArgumentOutOfRangeException(nameof(axis));
            if (double.IsNaN(displacement) || double.IsInfinity(displacement))
                throw new ArgumentOutOfRangeException(nameof(displacement));

            return FormatDisplacement(node, (int)axis, displacement, nameof(displacement));
        }

        /// <summary>Formats the signed support displacement for a rigid sliding stop.</summary>
        /// <param name="slot">The sliding support whose node, axis and stop clearance supply the command values.</param>
        /// <param name="state">The negative or positive engaged contact state. The selected stop must be rigid.</param>
        /// <returns>An invariant node, direction and displacement entry for a support displacement load item. The clearance keeps its supplied model units.</returns>
        /// <remarks>Use this overload when a rigid stop already defines the displacement. The three-argument overload accepts a signed displacement directly.
        /// Use <see cref="BuildContact(SlotSupport, SlotContactState, AxialStopAnchor)"/> to prepare the enforced support declaration and displacement together, or to prepare an elastic stop with an auxiliary node.</remarks>
        /// <exception cref="ArgumentNullException"><paramref name="slot"/> is null.</exception>
        /// <exception cref="ArgumentException">The selected stop is absent or elastic.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="state"/> is open or undefined, or the displacement cannot be formatted within STAAD's command width.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, new StaadPro.Interop.Models.Support.SlotEnd(0.125), null);
        /// System.Console.WriteLine(StaadPro.Interop.Models.Support.StaadInput.FormatSupportDisplacement(slot, StaadPro.Interop.Models.Support.SlotContactState.Negative));
        /// </code></example>
        public static string FormatSupportDisplacement(SlotSupport slot, SlotContactState state)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));

            SlotEnd stop = slot.GetContactStop(state);
            if (stop.Stiffness.HasValue)
                throw new ArgumentException("The selected stop must be rigid to enforce displacement at the support node.", nameof(state));

            return FormatDisplacement(slot.OpenSupport.Node, (int)slot.Axis, SignedClearance(stop, state), nameof(slot));
        }

        /// <summary>Formats a fixed-but definition as a STAAD SUPPORTS declaration for the supplied node.</summary>
        /// <param name="nodeId">Positive analytical node number for the declaration.</param>
        /// <param name="definition">Six global release flags and spring stiffnesses in FX, FY, FZ, MX, MY and MZ order.</param>
        /// <returns>Invariant command text retaining the supplied restraints and stiffness units. All fixed degrees produce FIXED.</returns>
        /// <remarks>Use this overload when you already have a typed fixed-but definition. The other overload accepts base restraints that include the node number.
        /// Use <see cref="BuildOpen(SlotBaseRestraints, StaadPro.Interop.Enums.GlobalAxis)"/> to release a translation as part of preparing the open state.</remarks>
        /// <exception cref="ArgumentNullException"><paramref name="definition"/> is null.</exception>
        /// <exception cref="ArgumentException">The definition contains incompatible releases or springs.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="nodeId"/> is nonpositive or a spring field exceeds the STAAD command width.</exception>
        /// <example><code>
        /// var restraints = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, StaadPro.Interop.Enums.GlobalAxis.X);
        /// var definition = StaadPro.Interop.Models.Support.SlotBaseRestraints.ToFixedBut(restraints);
        /// System.Console.WriteLine(StaadPro.Interop.Models.Support.StaadInput.FormatLinearSupport(nodeId: 19, definition: definition));
        /// </code></example>
        public static string FormatLinearSupport(int nodeId, FixedButSupportDefinition definition) =>
            FormatLinearSupport(SlotBaseRestraints.FromFixedBut(nodeId, definition));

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
        /// <summary>Placement key for the displacement and stiffness pairs below MULTILINEAR SPRINGS.</summary>
        public const string MultilinearBlock = "MULTILINEAR_BLOCK";

        private static readonly Dictionary<string, string> TemplateSections = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [SupportLines] = null,
            ["JOINT_LINES"] = null,
            ["INCIDENCE_LINES"] = null,
            ["PROPERTY_LINES"] = null,
            ["CONSTANT_LINES"] = null,
            ["TRUSS_BLOCK"] = "MEMBER TRUSS",
            [MultilinearBlock] = "MULTILINEAR SPRINGS",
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
            if (sections.Contains(MultilinearBlock) && (sections.Contains("CASE_DISPLACEMENT_BLOCK") ||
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

        /// <summary>Creates a new STAAD input file by applying support commands to a source template.</summary>
        /// <param name="templatePath">Path of the existing model text containing whole-line support template markers.</param>
        /// <param name="outputPath">Path of the new model. Its parent directory must exist. Relative paths use the working directory.</param>
        /// <param name="encoding">The input fallback encoding and the output encoding. A byte-order mark in the source can select its input encoding.</param>
        /// <param name="supports">One or more detached command sets, in placement order. Each populated command section must have a unique marker.</param>
        /// <remarks>Resolves the markers before writing. Stages the encoded text in the destination directory, then moves it into place. An existing destination, including the source file itself, is preserved. The operation performs no OpenSTAAD calls.</remarks>
        /// <exception cref="ArgumentNullException">A path or the encoding is null.</exception>
        /// <exception cref="ArgumentException">A path or command set is invalid.</exception>
        /// <exception cref="InvalidOperationException">The template markers fail validation.</exception>
        /// <exception cref="IOException">The destination exists or an input, output or directory operation fails.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller cannot read the source or write to the destination directory.</exception>
        /// <exception cref="DecoderFallbackException">The encoding rejects bytes in the input.</exception>
        /// <exception cref="EncoderFallbackException">The output encoding cannot represent part of the resulting text and is configured to throw.</exception>
        /// <example><code>
        /// var spring = StaadPro.Interop.Models.Support.SlotDofRestraint.Spring(2500.5);
        /// var support = new StaadPro.Interop.Models.Support.SlotBaseRestraints(17, spring, default, default, default, default, default);
        /// var commands = StaadPro.Interop.Models.Support.StaadInput.BuildZeroClearanceSpring(support, StaadPro.Interop.Enums.GlobalAxis.X, compressionOnly: true);
        /// string directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.Guid.NewGuid().ToString("N"));
        /// System.IO.Directory.CreateDirectory(directory);
        /// string template = System.IO.Path.Combine(directory, "template.std");
        /// string output = System.IO.Path.Combine(directory, "model.std");
        /// try
        /// {
        ///     System.IO.File.WriteAllText(template, "SUPPORTS\n* {{SLOT:SUPPORT_LINES}}\n* {{SLOT:COMPRESSION_SPRING_BLOCK}}\nFINISH");
        ///     StaadPro.Interop.Models.Support.StaadInput.WriteNewModel(template, output, new System.Text.UTF8Encoding(false), commands);
        ///     System.Console.WriteLine(System.IO.File.ReadAllText(output));
        /// }
        /// finally
        /// {
        ///     System.IO.File.Delete(output);
        ///     System.IO.File.Delete(template);
        ///     System.IO.Directory.Delete(directory);
        /// }
        /// </code></example>
        public static void WriteNewModel(string templatePath, string outputPath, Encoding encoding, params StaadSupportCommands[] supports)
        {
            if (encoding == null)
                throw new ArgumentNullException(nameof(encoding));

            string destination = Path.GetFullPath(outputPath);
            string text = ApplyToTemplate(File.ReadAllText(templatePath, encoding), supports);
            string scratch = Path.Combine(Path.GetDirectoryName(destination), "." + Guid.NewGuid().ToString("N") + ".tmp");
            bool ownsScratch = false;
            try
            {
                using (var stream = new FileStream(scratch, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    ownsScratch = true;
                    using (var writer = new StreamWriter(stream, encoding))
                        writer.Write(text);
                }

                File.Move(scratch, destination);
                ownsScratch = false;
            }
            finally
            {
                if (ownsScratch)
                    File.Delete(scratch);
            }
        }

        /// <summary>Builds an ordinary support and its one-way translational spring command at zero clearance.</summary>
        /// <param name="support">The support node and its six global degrees. The selected translation must hold a positive finite spring in the model units.</param>
        /// <param name="axis">The global X, Y or Z translation whose spring receives the attribute.</param>
        /// <param name="behavior">Selects compression-only or tension-only behavior for the spring.</param>
        /// <returns>A detached command set with the ordinary support line and the selected spring placement block. The original node is the reaction node.</returns>
        /// <remarks>Preserves the other degrees and their stiffnesses. Emits invariant STAAD input text for a zero-clearance spring. This formatter performs no COM or file operations.</remarks>
        /// <exception cref="ArgumentNullException">The support is null.</exception>
        /// <exception cref="ArgumentException">The selected translation does not have an ordinary spring.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The axis or behavior is undefined, or a stiffness field exceeds the supported command width.</exception>
        /// <example><code>
        /// var spring = StaadPro.Interop.Models.Support.SlotDofRestraint.Spring(1250.5);
        /// var restraint = new StaadPro.Interop.Models.Support.SlotBaseRestraints(17, default, spring, default, default, default, default);
        /// var commands = StaadPro.Interop.Models.Support.StaadInput.BuildZeroClearanceSpring(restraint,
        ///     StaadPro.Interop.Enums.GlobalAxis.Y, StaadPro.Interop.Models.Support.OneWaySpringBehavior.TensionOnly);
        /// System.Console.WriteLine(commands.Sections[StaadPro.Interop.Models.Support.StaadInput.TensionSpringBlock]);
        /// </code></example>
        public static StaadSupportCommands BuildZeroClearanceSpring(SlotBaseRestraints support, GlobalAxis axis, OneWaySpringBehavior behavior)
        {
            bool compressionOnly = behavior switch
            {
                OneWaySpringBehavior.CompressionOnly => true,
                OneWaySpringBehavior.TensionOnly => false,
                _ => throw new ArgumentOutOfRangeException(nameof(behavior))
            };
            return BuildZeroClearanceSpring(support, axis, compressionOnly);
        }

        /// <summary>Formats a support's open sliding state from ordinary global restraints.</summary>
        /// <param name="support">The node and six ordinary global restraints to use as the starting definition.</param>
        /// <param name="slidingAxis">The global X, Y or Z translation to release.</param>
        /// <returns>A detached command set containing only the SUPPORTS fragment for the same support and reaction node.</returns>
        /// <remarks>
        /// Removes the selected translation's restraint or spring and preserves the other five degrees, their stiffnesses and units.
        /// Use this overload when only an open state is needed. <see cref="BuildOpen(SlotSupport)"/> formats the open restraints of an already configured slot.
        /// Both overloads produce command text for later use. Use <see cref="FormatLinearSupport(SlotBaseRestraints)"/> to keep all six supplied restraints.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="support"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="slidingAxis"/> is undefined or a retained spring field exceeds the command width.</exception>
        /// <example><code>
        /// var spring = StaadPro.Interop.Models.Support.SlotDofRestraint.Spring(2500);
        /// var support = new StaadPro.Interop.Models.Support.SlotBaseRestraints(17, default, spring, default, default, default, default);
        /// var commands = StaadPro.Interop.Models.Support.StaadInput.BuildOpen(support, slidingAxis: StaadPro.Interop.Enums.GlobalAxis.Y);
        /// System.Console.WriteLine(commands.Sections[StaadPro.Interop.Models.Support.StaadInput.SupportLines]);
        /// </code></example>
        public static StaadSupportCommands BuildOpen(SlotBaseRestraints support, GlobalAxis slidingAxis)
        {
            if (support == null)
                throw new ArgumentNullException(nameof(support));
            if (slidingAxis != GlobalAxis.X && slidingAxis != GlobalAxis.Y && slidingAxis != GlobalAxis.Z)
                throw new ArgumentOutOfRangeException(nameof(slidingAxis));

            SlotBaseRestraints open = support.Degrees[(int)slidingAxis].Kind == SlotDofKind.Released
                ? support
                : support.WithReleasedAxis(slidingAxis);
            return FormatOpenSupport(open);
        }

        /// <summary>Builds the ordinary STAAD support declaration for the open state of a defined slot.</summary>
        /// <param name="slot">The sliding support with a released translation and one or two stops.</param>
        /// <returns>A detached command set containing one SUPPORTS placement fragment for the original support node.</returns>
        /// <remarks>Formats the slot's six open-state restraints exactly, preserving the transverse and rotational values and their stiffnesses. The support node is also the reaction node. The formatter performs no file, model or analysis operations.</remarks>
        /// <exception cref="ArgumentNullException">The slot is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A retained stiffness field exceeds the supported command width.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var pin = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(pin, axis, new StaadPro.Interop.Models.Support.SlotEnd(0.01), null);
        /// var commands = StaadPro.Interop.Models.Support.StaadInput.BuildOpen(slot);
        /// System.Console.WriteLine(commands.Sections[StaadPro.Interop.Models.Support.StaadInput.SupportLines]);
        /// </code></example>
        public static StaadSupportCommands BuildOpen(SlotSupport slot)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));

            return FormatOpenSupport(slot.OpenSupport);
        }

        private static StaadSupportCommands FormatOpenSupport(SlotBaseRestraints support) =>
            new StaadSupportCommands(new Dictionary<string, string>(1, StringComparer.Ordinal)
            {
                [SupportLines] = FormatLinearSupport(support)
            }, support.Node);

        /// <summary>Builds the support line and multilinear spring command for a single sliding translation.</summary>
        /// <param name="slot">A validated slot with elastic stops and no open-state springs. An absent stop allows free travel in its direction.</param>
        /// <param name="initialStiffness">Positive finite stiffness for the solver's first cycle, in the model's force per length units.</param>
        /// <returns>A detached command set for the original support node containing the SUPPORTS and MULTILINEAR SPRINGS fragments.</returns>
        /// <remarks>
        /// <para>The support line applies the initial stiffness along the sliding axis and preserves the other degrees. The spring block emits ascending signed displacement breakpoints in model length units. Stiffness is zero across the open travel range. Coincident zero-clearance stops share one breakpoint.</para>
        /// <para>Place the fragments using ApplyToTemplate or the corresponding STAAD input sections. This method formats commands without changing a model or running analysis. STAAD requires compatible analysis commands, separate analysis for each load case and a stable initial stiffness.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">The slot is null.</exception>
        /// <exception cref="ArgumentException">The slot contains a rigid stop or an open-state spring.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The initial stiffness is invalid, the leading breakpoint overflows, or a numeric field exceeds the supported width.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var pin = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var stop = new StaadPro.Interop.Models.Support.SlotEnd(0.01, 2500);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(pin, axis, stop, stop);
        /// var commands = StaadPro.Interop.Models.Support.StaadInput.BuildMultilinear(slot, initialStiffness: 500);
        /// System.Console.WriteLine(commands.Sections[StaadPro.Interop.Models.Support.StaadInput.MultilinearBlock]);
        /// </code></example>
        public static StaadSupportCommands BuildMultilinear(SlotSupport slot, double initialStiffness)
        {
            if (!SlotAnalysis.CanUseMultilinear(slot))
                throw new ArgumentException("Use elastic stops and an open support without springs.", nameof(slot));
            if (double.IsNaN(initialStiffness) || double.IsInfinity(initialStiffness) || initialStiffness <= 0)
                throw new ArgumentOutOfRangeException(nameof(initialStiffness));

            double firstBreak = slot.Negative != null ? -slot.Negative.Clearance : slot.Positive.Clearance;
            double leadingPoint = firstBreak - Math.Max(0.001, Math.Abs(firstBreak) * 0.5);
            if (double.IsInfinity(leadingPoint))
                throw new ArgumentOutOfRangeException(nameof(slot), "The leading displacement exceeds the supported range.");

            var pairs = new List<string> { FormatPair(leadingPoint, slot.Negative?.Stiffness ?? 0) };
            if (slot.Negative != null && (slot.Positive == null || firstBreak < slot.Positive.Clearance))
                pairs.Add(FormatStopPoint(slot.Negative, SlotContactState.Negative));
            if (slot.Positive != null)
                pairs.Add(FormatStopPoint(slot.Positive, SlotContactState.Positive));

            var degrees = slot.OpenSupport.Degrees.ToArray();
            degrees[(int)slot.Axis] = SlotDofRestraint.Spring(initialStiffness);
            int node = slot.OpenSupport.Node;
            var support = new SlotBaseRestraints(node, degrees[0], degrees[1], degrees[2], degrees[3], degrees[4], degrees[5]);
            var sections = new Dictionary<string, string>(2, StringComparer.Ordinal)
            {
                [SupportLines] = FormatLinearSupport(support),
                [MultilinearBlock] = FormatLines(node.ToString(CultureInfo.InvariantCulture) + " SPRINGS", pairs, nameof(slot))
            };
            return new StaadSupportCommands(sections, node);
        }

        /// <summary>Formats STAAD input for one assumed open, rigid-stop or elastic-stop contact state.</summary>
        /// <param name="slot">The open restraints, sliding axis and specified travel stops.</param>
        /// <param name="state">The assumed open, negative-contact or positive-contact state.</param>
        /// <param name="anchor">Geometry and material inputs for an elastic stop's auxiliary axial member. Required only for an engaged elastic stop.</param>
        /// <returns>Placement-keyed fragments and the node ID at which to read the reaction. Open and rigid states use the sliding node. An elastic stop uses the auxiliary node.</returns>
        /// <remarks>
        /// <para>Formats managed text using invariant plain decimals. Rigid contact enforces the signed clearance in the chosen primary case, preserving the other support restraints. Elastic contact uses the supplied modulus and cross-sectional area derived from stiffness times actual member length divided by modulus. The auxiliary member is placed along the sliding axis.</para>
        /// <para>Use ApplyToTemplate to insert the fragments into the appropriate geometry, property, support and primary-case sections. Supply unused auxiliary IDs and consistent model units. Confirm that the solved state is admissible before using its results. This method does not edit a model, write files or perform analysis.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">The slot is null, or an engaged elastic stop has no anchor.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The state is undefined or a numeric field exceeds the command width.</exception>
        /// <exception cref="ArgumentException">The requested stop is absent, the anchor duplicates the sliding node, or its resulting member geometry or area cannot be represented.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var pin = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var stop = new StaadPro.Interop.Models.Support.SlotEnd(0.01, 2500);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(pin, axis, null, stop);
        /// var anchor = new StaadPro.Interop.Models.Support.AxialStopAnchor(18, 42, 0, 0, 0, 1, 200000);
        /// var commands = StaadPro.Interop.Models.Support.StaadInput.BuildContact(slot,
        ///     StaadPro.Interop.Models.Support.SlotContactState.Positive, anchor);
        /// System.Console.WriteLine(commands.ReactionNode);
        /// </code></example>
        public static StaadSupportCommands BuildContact(SlotSupport slot, SlotContactState state, AxialStopAnchor anchor = null)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));
            if (state == SlotContactState.Open)
                return BuildOpen(slot);

            var stop = slot.GetContactStop(state);
            int axis = (int)slot.Axis;
            int supportNode = slot.OpenSupport.Node;
            string node = supportNode.ToString(CultureInfo.InvariantCulture);
            int direction = state == SlotContactState.Positive ? 1 : -1;
            double gap = SignedClearance(stop, state);
            if (!stop.Stiffness.HasValue)
            {
                bool hasSpring = slot.OpenSupport.Degrees.Any(degree => degree.Kind == SlotDofKind.Spring);
                var releases = Degrees.Where((_, index) => index != axis &&
                    (hasSpring || slot.OpenSupport.Degrees[index].Kind == SlotDofKind.Released)).ToArray();
                string enforced = releases.Length == 0
                    ? node + " ENFORCED"
                    : FormatLines(node + " ENFORCED BUT", releases, nameof(slot));
                // Release the other directions in the enforced entry so STAAD retains their original restraints.
                if (hasSpring)
                    enforced = FormatLinearSupport(slot.OpenSupport) + "\n" + enforced;
                return new StaadSupportCommands(new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [SupportLines] = enforced,
                    ["CASE_DISPLACEMENT_BLOCK"] = FormatDisplacement(supportNode, axis, gap, nameof(slot))
                }, supportNode);
            }

            if (anchor == null)
                throw new ArgumentNullException(nameof(anchor), "Supply an auxiliary anchor for an elastic stop.");
            if (anchor.Node == supportNode)
                throw new ArgumentException("The auxiliary node must differ from the sliding support node.", nameof(anchor));

            var position = new[] { anchor.SlotX, anchor.SlotY, anchor.SlotZ };
            double slotCoordinate = position[axis];
            position[axis] += direction * anchor.Length;
            double actualLength = Math.Abs(position[axis] - slotCoordinate);
            if (actualLength <= 0 || double.IsInfinity(actualLength))
                throw new ArgumentException("The auxiliary member needs a representable nonzero length.", nameof(anchor));

            double area = CalculateAxialStopArea(stop.Stiffness.Value, actualLength, anchor.ElasticModulus, nameof(anchor));

            string anchorNode = anchor.Node.ToString(CultureInfo.InvariantCulture);
            string member = anchor.Member.ToString(CultureInfo.InvariantCulture);
            return new StaadSupportCommands(new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [SupportLines] = FormatLinearSupport(slot.OpenSupport) + "\n" + anchorNode + " ENFORCED",
                ["JOINT_LINES"] = FormatLines(anchorNode, position.Select(FormatSignedNumber), nameof(anchor)),
                ["INCIDENCE_LINES"] = member + " " + node + " " + anchorNode,
                ["PROPERTY_LINES"] = FormatLines(member + " PRIS AX", new[] { FormatStiffness(area) }, nameof(anchor)),
                ["CONSTANT_LINES"] = FormatLines("E", new[] { FormatStiffness(anchor.ElasticModulus), "MEMB " + member }, nameof(anchor))
                    + "\nPOISSON 0.3 MEMB " + member,
                ["TRUSS_BLOCK"] = member,
                ["CASE_DISPLACEMENT_BLOCK"] = FormatDisplacement(anchor.Node, axis, gap, nameof(slot))
            }, supportNode, anchor.Node, anchor.Member);
        }

        private static bool IsPositiveFinite(double value) => value > 0 && !double.IsInfinity(value);

        private static double CalculateAxialStopArea(double stopStiffness, double memberLength, double elasticModulus, string parameterName)
        {
            double area = stopStiffness / elasticModulus * memberLength;
            if (!IsPositiveFinite(area))
                throw new ArgumentException("The auxiliary member needs a finite positive area.", parameterName);

            return area;
        }

        private static string FormatStopPoint(SlotEnd stop, SlotContactState state) =>
            FormatPair(SignedClearance(stop, state), state == SlotContactState.Negative ? 0 : stop.Stiffness.Value);

        private static string RequireSpringPointWidth(string pair)
        {
            if (pair.Length > CommandWidth - 2)
                throw new ArgumentException("The pair exceeds the available STAAD command width.");

            return pair;
        }

        private static double SignedClearance(SlotEnd stop, SlotContactState state) =>
            state == SlotContactState.Negative ? -stop.Clearance : stop.Clearance;

        private static string FormatDisplacement(int node, int axis, double displacement, string parameterName)
        {
            string prefix = node.ToString(CultureInfo.InvariantCulture) + " " + Degrees[axis];
            return FormatLines(prefix, new[] { FormatSignedNumber(displacement) }, parameterName);
        }

        private static string FormatSignedNumber(double value) =>
            (value < 0 ? "-" : "") + FormatStiffness(Math.Abs(value));

        private static string FormatPair(double displacement, double stiffness)
        {
            return FormatSignedNumber(displacement) + " " + FormatStiffness(stiffness);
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

        private static string FormatLines(string prefix, IEnumerable<string> fields, string parameterName = "support")
        {
            var lines = new List<string>();
            string line = prefix;
            foreach (string field in fields)
            {
                if (field.Length > CommandWidth - 2)
                    throw new ArgumentOutOfRangeException(parameterName, "A numeric field exceeds the STAAD command width.");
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
