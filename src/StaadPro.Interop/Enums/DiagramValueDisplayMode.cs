using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies where STAAD.Pro obtains the values shown on a beam result diagram.</summary>
    public enum DiagramValueDisplayMode
    {
        /// <summary>Displays the diagram value at each beam end.</summary>
        [Description("Values at Ends")]
        EndValues = 1,
        /// <summary>Displays the value with the greatest absolute magnitude.</summary>
        [Description("Maximum Absolute Values")]
        MaxAbsoluteValues = 2,
        /// <summary>Displays the diagram value at beam mid-span.</summary>
        [Description("Values at Mid-span")]
        MidSpanValues = 3
    }
}
