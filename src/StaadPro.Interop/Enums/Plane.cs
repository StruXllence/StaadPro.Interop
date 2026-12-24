namespace StaadPro.Interop.Enums
{
    /// <summary>Selects the global plane for a structure section view.</summary>
    public enum Plane
    {
        /// <summary>XY section plane. The clipping coordinates are along Z.</summary>
        XY = 0,

        /// <summary>YZ section plane. The clipping coordinates are along X.</summary>
        YZ = 1,

        /// <summary>XZ section plane. The clipping coordinates are along Y.</summary>
        XZ = 2,
    }
}
