using System;
using System.Collections.Generic;

namespace StaadPro.Interop.Models.Commands
{
    /// <summary>Reports catalog validation and the ordered operand values of a steel design command request.</summary>
    public sealed class SteelDesignCommandValidationResult
    {
        internal SteelDesignCommandValidationResult(SteelDesignCommandDescriptor descriptor, List<string> errors,
            List<string> warnings, int[] integerValues, double[] floatValues, string[] stringValues,
            int[] assignmentIds, string catalogVersion)
        {
            Descriptor = descriptor;
            Errors = errors.AsReadOnly();
            Warnings = warnings.AsReadOnly();
            IntegerValues = integerValues ?? Array.Empty<int>();
            FloatValues = floatValues ?? Array.Empty<double>();
            StringValues = stringValues ?? Array.Empty<string>();
            AssignmentIds = assignmentIds ?? Array.Empty<int>();
            CatalogVersion = catalogVersion;
        }

        /// <summary>Gets whether the request passed the managed catalog and operand checks.</summary>
        public bool IsValid => Errors.Count == 0;

        /// <summary>Gets the matching catalog descriptor, or null if no catalog entry matched the key.</summary>
        public SteelDesignCommandDescriptor Descriptor { get; }

        /// <summary>Gets the read-only validation errors.</summary>
        public IReadOnlyList<string> Errors { get; }

        /// <summary>Gets the read-only validation warnings.</summary>
        public IReadOnlyList<string> Warnings { get; }

        /// <summary>Gets the detached integer values ordered by slot. Consult <see cref="IsValid"/> before using them.</summary>
        public int[] IntegerValues { get; }

        /// <summary>Gets the detached floating-point values ordered by slot. Values retain the caller's input units.</summary>
        public double[] FloatValues { get; }

        /// <summary>Gets the detached string values ordered by slot, with their supplied text preserved.</summary>
        public string[] StringValues { get; }

        /// <summary>Gets the detached assignment numbers in their original order.</summary>
        public int[] AssignmentIds { get; }

        /// <summary>Gets the edition and revision of the catalog used for validation.</summary>
        public string CatalogVersion { get; }
    }
}
