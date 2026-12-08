namespace StaadPro.Interop.Models.Support
{
    /// <summary>Identifies the load direction resisted by a zero-clearance translational spring.</summary>
    public enum OneWaySpringBehavior
    {
        /// <summary>Generates a spring that resists compression.</summary>
        CompressionOnly = 0,

        /// <summary>Generates a spring that resists tension.</summary>
        TensionOnly = 1
    }
}
