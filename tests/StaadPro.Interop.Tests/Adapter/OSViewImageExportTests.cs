using System;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models;
using Native = PackageVerification.ViewFoundationFixture.Native;
using Root = PackageVerification.ViewFoundationFixture.Root;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class OSViewImageExportTests
    {
        [Test]
        public void BothOverloadsUseTheNativeExportContract() =>
            PackageVerification.ViewFoundationFixture.VerifyImageExport();

        [TestCase(ImageExportType.Bitmap, "Frame.bmp", 0)]
        [TestCase(ImageExportType.JPEG, "Frame.jpeg", 1)]
        [TestCase(ImageExportType.TGA, "Frame.tga", 2)]
        [TestCase(ImageExportType.TIFF, "Frame.tif", 3)]
        public void MapsTheSelectedFormatAndPreservesTheNativeError(ImageExportType format, string fileName, int expected)
        {
            var native = new Native { ExportReply = -100 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.ExportActiveView(@"X:\Destination", fileName, format), Is.EqualTo(-100));

            Assert.That(native.ExportName, Is.EqualTo("Frame"));
            Assert.That(native.ExportFormat, Is.EqualTo(expected));
            Assert.That(native.Calls, Is.EqualTo(new[] { "ExportView" }));
        }

        [Test]
        public void InvalidPathsAndFormatsAreRejectedBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                Assert.That(Assert.Throws<ArgumentNullException>(() =>
                    view.ExportActiveView(null, ImageExportType.JPEG)).ParamName, Is.EqualTo("filePath"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    view.ExportActiveView(@"exports\frame.jpg", ImageExportType.JPEG)).ParamName, Is.EqualTo("filePath"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    view.ExportActiveView(@"C:frame.jpg", ImageExportType.JPEG)).ParamName, Is.EqualTo("filePath"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    view.ExportActiveView(@"C:\Exports\", ImageExportType.JPEG)).ParamName, Is.EqualTo("filePath"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    view.ExportActiveView(@"C:\Exports", @"sub\frame.jpg", ImageExportType.JPEG)).ParamName, Is.EqualTo("fileName"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    view.ExportActiveView(@"C:\Exports\frame.tif", ImageExportType.JPEG)).ParamName, Is.EqualTo("filePath"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.ExportActiveView(@"C:\Exports\frame", (ImageExportType)4)).ParamName, Is.EqualTo("imageExportType"));
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void RejectsMalformedNativeStatus()
        {
            var native = new Native { ExportReply = "1" };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() =>
                    wrapper.View.ExportActiveView(@"C:\Exports", "Frame", ImageExportType.JPEG));
        }
    }
}
