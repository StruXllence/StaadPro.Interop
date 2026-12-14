using StaadPro.Interop.Enums.SteelDesignCommands;

namespace StaadPro.Interop.Models.Commands
{
    /// <summary>Describes one documented steel design command identifier from the embedded catalog.</summary>
    public sealed class SteelDesignCommandDescriptor
    {
        internal SteelDesignCommandDescriptor(SteelDesignCommandKey key, string designCodeDisplayName,
            string commandGroup, int sourceTable, string catalogVersion, string provenance)
        {
            Key = key;
            DesignCodeDisplayName = designCodeDisplayName;
            CommandGroup = commandGroup;
            SourceTable = sourceTable;
            CatalogVersion = catalogVersion;
            Provenance = provenance;
        }

        /// <summary>Gets the exact design code, native command number and documented keyword.</summary>
        public SteelDesignCommandKey Key { get; }

        /// <summary>Gets the documented display name of the design code.</summary>
        public string DesignCodeDisplayName { get; }

        /// <summary>Gets the command-table group name, which can apply to multiple code editions.</summary>
        public string CommandGroup { get; }

        /// <summary>Gets the source table identifier within the command group.</summary>
        public int SourceTable { get; }

        /// <summary>Gets the catalog status for the entry.</summary>
        /// <remarks>The installed edition may differ from the embedded catalog. Command operands and assignments require separate qualification.</remarks>
        public SteelDesignCatalogSupportStatus SupportStatus => SteelDesignCatalogSupportStatus.Provisional;

        /// <summary>Gets the edition and revision of the embedded catalog.</summary>
        public string CatalogVersion { get; }

        /// <summary>Gets the source table reference and the fingerprint of the reference help page.</summary>
        public string Provenance { get; }
    }

    /// <summary>Indicates how the command identifier was qualified.</summary>
    public enum SteelDesignCatalogSupportStatus
    {
        /// <summary>The identifier is listed in the reference catalog. Live support and operand schema require confirmation.</summary>
        Provisional = 1
    }
}
