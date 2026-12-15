namespace StaadPro.Interop.Enums.SteelDesignCommands
{
    /// <summary>Identifies the caller's intended target category for a steel design command.</summary>
    public enum SteelDesignAssignmentTargetKind
    {
        /// <summary>No target category is recorded.</summary>
        Unspecified,
        /// <summary>The IDs represent analytical members.</summary>
        Members,
        /// <summary>The IDs represent physical members.</summary>
        PhysicalMembers,
        /// <summary>The IDs represent groups.</summary>
        Groups
    }
}
