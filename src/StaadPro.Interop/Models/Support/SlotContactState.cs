namespace StaadPro.Interop.Models.Support
{
    /// <summary>Identifies the assumed contact state of a sliding support.</summary>
    public enum SlotContactState
    {
        /// <summary>Neither travel stop is engaged.</summary>
        Open = 0,

        /// <summary>The stop on the negative axis side is engaged.</summary>
        Negative = 1,

        /// <summary>The stop on the positive axis side is engaged.</summary>
        Positive = 2
    }
}
