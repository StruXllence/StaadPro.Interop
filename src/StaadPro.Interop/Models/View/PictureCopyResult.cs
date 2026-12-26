namespace StaadPro.Interop.Models.View
{
    /// <summary>Reports the outcome and pixel dimensions of an OpenSTAAD view copy.</summary>
    public sealed class PictureCopyResult
    {
        internal PictureCopyResult(bool succeeded, int widthPixels, int heightPixels)
        {
            Succeeded = succeeded;
            WidthPixels = widthPixels;
            HeightPixels = heightPixels;
        }

        /// <summary>Gets whether OpenSTAAD acknowledged the copy to the clipboard.</summary>
        public bool Succeeded { get; }

        /// <summary>Gets the horizontal image size in pixels, or zero when OpenSTAAD rejected the copy.</summary>
        public int WidthPixels { get; }

        /// <summary>Gets the vertical image size in pixels, or zero when OpenSTAAD rejected the copy.</summary>
        public int HeightPixels { get; }
    }
}
