using System.ComponentModel;

namespace StaadPro.Interop.Enums
{
    /// <summary>Selects the image format for an active STAAD.Pro view export.</summary>
    public enum ImageExportType
    {
        /// <summary>Windows bitmap (.bmp).</summary>
        [Description("Bitmap")]
        Bitmap = 0,

        /// <summary>JPEG image (.jpg).</summary>
        [Description("JPEG/JPG")]
        JPEG = 1,

        /// <summary>Targa image (.tga).</summary>
        [Description("TGA")]
        TGA = 2,

        /// <summary>TIFF image (.tif).</summary>
        [Description("TIFF")]
        TIFF = 3
    }
}
