namespace StaadPro.Interop.Models.View
{
    /// <summary>Reports the pixel dimensions of the STAAD.Pro application desktop.</summary>
    /// <remarks>These dimensions describe the area that contains STAAD.Pro child windows. They represent its size when queried.</remarks>
    public sealed class ApplicationDesktopSize
    {
        internal ApplicationDesktopSize(int widthPixels, int heightPixels)
        {
            WidthPixels = widthPixels;
            HeightPixels = heightPixels;
        }

        /// <summary>Gets the positive horizontal size in pixels.</summary>
        public int WidthPixels { get; }

        /// <summary>Gets the positive vertical size in pixels.</summary>
        public int HeightPixels { get; }
    }
}
