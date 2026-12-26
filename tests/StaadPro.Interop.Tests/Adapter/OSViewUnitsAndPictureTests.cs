using System;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models;
using Native = PackageVerification.ViewFoundationFixture.Native;
using Root = PackageVerification.ViewFoundationFixture.Root;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class OSViewUnitsAndPictureTests
    {
        [Test]
        public void UnitAndPictureCallsPreserveTheNativeContract() =>
            PackageVerification.ViewFoundationFixture.VerifyUnitsAndPicture();

        [Test]
        public void SendsNoUnitWithEmptyText()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.SetUnitsForActiveView(QuantityType.NoUnit, string.Empty);

            Assert.That(native.UnitQuantity, Is.EqualTo(-1));
            Assert.That(native.UnitText, Is.Empty);
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetUnits" }));
        }

        [Test]
        public void InvalidUnitsAreRejectedBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SetUnitsForActiveView((QuantityType)21, "cm")).ParamName, Is.EqualTo("quantityType"));
                Assert.That(Assert.Throws<ArgumentNullException>(() =>
                    view.SetUnitsForActiveView(QuantityType.Dimension, null)).ParamName, Is.EqualTo("unitString"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    view.SetUnitsForActiveView(QuantityType.Dimension, " ")).ParamName, Is.EqualTo("unitString"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    view.SetUnitsForActiveView(QuantityType.Dimension, "c\0m")).ParamName, Is.EqualTo("unitString"));
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void AcceptsAnIntegralSuccessAcknowledgement()
        {
            var native = new Native { PictureCopyStatus = (short)1 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var result = wrapper.View.CopyPicture();
                Assert.That(result.Succeeded, Is.True);
                Assert.That(result.WidthPixels, Is.EqualTo(900));
                Assert.That(result.HeightPixels, Is.EqualTo(620));
            }
        }

        [TestCase(900, null)]
        [TestCase(0, 620)]
        [TestCase(900, -1)]
        public void AcknowledgedCopyRequiresBothPositiveDimensions(int? width, int? height)
        {
            var native = new Native { PictureWidth = width, PictureHeight = height };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.CopyPicture());

            Assert.That(native.Calls, Is.EqualTo(new[] { "CopyPicture" }));
        }

        [TestCase(null)]
        [TestCase("1")]
        [TestCase(-1)]
        public void RejectsUndocumentedCopyAcknowledgements(object reply)
        {
            var native = new Native { PictureCopyStatus = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.CopyPicture());
        }
    }
}
