using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Selects where STAAD.Pro displays a graphical view.</summary>
    public enum ViewOptions
    {
        /// <summary>Creates a new window for the view. The native code is zero.</summary>
        [Description("Create New Window for the View")]
        ViewInNewWindow = 0,

        /// <summary>Displays the view in the active window. The native code is one.</summary>
        [Description("Display View in the Active Window")]
        ViewInActiveWindow = 1
    }
}
