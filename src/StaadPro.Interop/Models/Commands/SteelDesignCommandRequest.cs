using System;
using System.Collections.Generic;
using System.Linq;
using StaadPro.Interop.Enums.SteelDesignCommands;

namespace StaadPro.Interop.Models.Commands
{
    /// <summary>Holds the caller's intended target category and assignment numbers.</summary>
    public sealed class SteelDesignAssignment
    {
        /// <summary>Captures the target category and a snapshot of its assignment numbers.</summary>
        /// <param name="targetKind">The intended category of the supplied numbers.</param>
        /// <param name="targetIds">Target numbers in caller order. Null represents an empty assignment.</param>
        public SteelDesignAssignment(SteelDesignAssignmentTargetKind targetKind, IEnumerable<int> targetIds)
        {
            TargetKind = targetKind;
            TargetIds = Array.AsReadOnly(targetIds?.ToArray() ?? Array.Empty<int>());
        }

        /// <summary>Gets the caller's intended target category.</summary>
        public SteelDesignAssignmentTargetKind TargetKind { get; }

        /// <summary>Gets the captured assignment numbers in caller order.</summary>
        public IReadOnlyList<int> TargetIds { get; }
    }

    /// <summary>Describes a catalog-backed steel design command request for managed validation.</summary>
    public sealed class SteelDesignCommandRequest
    {
        /// <summary>Captures the command key, operand sequences and optional assignment.</summary>
        /// <param name="key">The design code, command number and keyword to look up together.</param>
        /// <param name="integerOperands">Positional integer values. Null represents an empty family.</param>
        /// <param name="floatOperands">Positional floating-point values and their unit dimensions. Null represents an empty family.</param>
        /// <param name="stringOperands">Positional text values. Null represents an empty family.</param>
        /// <param name="assignment">Target category and assignment IDs. Null represents an unspecified category with no IDs.</param>
        /// <param name="sourceUnitContext">Optional input-unit context to use when a dimensional operand has no individual context.</param>
        /// <param name="userNote">Optional caller text carried with the request.</param>
        /// <param name="allowProvisionalCatalogEntry">True to allow a documented identifier whose native operand and assignment schema remains provisional.</param>
        /// <exception cref="ArgumentNullException">The command key is null.</exception>
        public SteelDesignCommandRequest(SteelDesignCommandKey key,
            IEnumerable<SteelDesignIntegerOperand> integerOperands = null,
            IEnumerable<SteelDesignFloatOperand> floatOperands = null,
            IEnumerable<SteelDesignStringOperand> stringOperands = null,
            SteelDesignAssignment assignment = null, string sourceUnitContext = null, string userNote = null,
            bool allowProvisionalCatalogEntry = false)
        {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            IntegerOperands = Snapshot(integerOperands);
            FloatOperands = Snapshot(floatOperands);
            StringOperands = Snapshot(stringOperands);
            Assignment = assignment ?? new SteelDesignAssignment(SteelDesignAssignmentTargetKind.Unspecified, null);
            SourceUnitContext = sourceUnitContext;
            UserNote = userNote;
            AllowProvisionalCatalogEntry = allowProvisionalCatalogEntry;
        }

        /// <summary>Gets the exact command identity to validate.</summary>
        public SteelDesignCommandKey Key { get; }

        /// <summary>Gets the captured integer operands in caller order.</summary>
        public IReadOnlyList<SteelDesignIntegerOperand> IntegerOperands { get; }

        /// <summary>Gets the captured floating-point operands in caller order.</summary>
        public IReadOnlyList<SteelDesignFloatOperand> FloatOperands { get; }

        /// <summary>Gets the captured string operands in caller order.</summary>
        public IReadOnlyList<SteelDesignStringOperand> StringOperands { get; }

        /// <summary>Gets the intended assignment.</summary>
        public SteelDesignAssignment Assignment { get; }

        /// <summary>Gets the optional request-level input-unit context.</summary>
        public string SourceUnitContext { get; }

        /// <summary>Gets the optional caller note.</summary>
        public string UserNote { get; }

        /// <summary>Gets whether the caller allows a provisional catalog entry.</summary>
        public bool AllowProvisionalCatalogEntry { get; }

        private static IReadOnlyList<T> Snapshot<T>(IEnumerable<T> values) =>
            Array.AsReadOnly(values?.ToArray() ?? Array.Empty<T>());
    }
}
