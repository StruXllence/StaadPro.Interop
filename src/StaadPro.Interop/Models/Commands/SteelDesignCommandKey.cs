using System;
using StaadPro.Interop.Enums.SteelDesignCommands;

namespace StaadPro.Interop.Models.Commands
{
    /// <summary>Identifies a steel design command within a specific design code edition.</summary>
    public sealed class SteelDesignCommandKey : IEquatable<SteelDesignCommandKey>
    {
        /// <summary>Captures a steel design command identifier for catalog lookup or validation.</summary>
        /// <param name="designCode">The STAAD design code identifier.</param>
        /// <param name="commandNumber">The documented native command number.</param>
        /// <param name="keyword">The documented keyword. Surrounding whitespace is trimmed and letters are uppercased using invariant culture.</param>
        public SteelDesignCommandKey(StaadSteelDesignCode designCode, int commandNumber, string keyword)
        {
            DesignCode = designCode;
            CommandNumber = commandNumber;
            Keyword = (keyword ?? string.Empty).Trim().ToUpperInvariant();
        }

        /// <summary>Gets the design code identifier.</summary>
        public StaadSteelDesignCode DesignCode { get; }

        /// <summary>Gets the native command number.</summary>
        public int CommandNumber { get; }

        /// <summary>Gets the documented command keyword.</summary>
        public string Keyword { get; }

        /// <summary>Compares the design code, command number and ordinal keyword.</summary>
        /// <param name="other">The command key to compare.</param>
        /// <returns>True when all three fields match.</returns>
        public bool Equals(SteelDesignCommandKey other) => other != null && DesignCode == other.DesignCode &&
            CommandNumber == other.CommandNumber && string.Equals(Keyword, other.Keyword, StringComparison.Ordinal);

        /// <summary>Compares this identifier with another key object.</summary>
        /// <param name="obj">The object to compare.</param>
        /// <returns>True when the object is a key with the same design code, number and keyword.</returns>
        public override bool Equals(object obj) => Equals(obj as SteelDesignCommandKey);

        /// <summary>Computes a hash from the immutable command identity.</summary>
        /// <returns>A hash derived from the design code, command number and ordinal keyword.</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                return (((int)DesignCode * 397) ^ CommandNumber) * 397 ^ StringComparer.Ordinal.GetHashCode(Keyword);
            }
        }
    }
}
