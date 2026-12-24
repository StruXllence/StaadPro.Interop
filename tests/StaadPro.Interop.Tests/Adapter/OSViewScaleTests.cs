using System;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using StaadPro.Interop.Models;
using Native = PackageVerification.ViewFoundationFixture.Native;
using Root = PackageVerification.ViewFoundationFixture.Root;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class OSViewScaleTests
    {
        [Test]
        public void MapsTheNativeScaleOrderAcrossThePublicEntryPoints() =>
            PackageVerification.ViewFoundationFixture.VerifyScaleQueries();

        [TestCase(0, 0.25)]
        [TestCase(13, 13.25)]
        public void ReadsTheScaleIdsAtBothEnds(int id, double expected)
        {
            var native = new Native { SingleScaleStatus = (short)1 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.GetScaleValueByType(scaleTypeId: id), Is.EqualTo(expected));

            Assert.That(native.ScaleIds, Is.EqualTo(new[] { id }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [TestCase(-1)]
        [TestCase(14)]
        public void RejectsUnknownScaleIdsBeforeDispatch(int id)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    wrapper.View.GetScaleValueByType(id)).ParamName, Is.EqualTo("scaleTypeId"));

            Assert.That(native.Calls, Is.Empty);
        }

        [TestCase(false, true, 0.0)]
        [TestCase(0, true, 0.0)]
        [TestCase(true, false, 0.0)]
        [TestCase(true, true, double.PositiveInfinity)]
        [TestCase("1", true, 0.0)]
        public void ChecksBothTheSingleScaleAcknowledgementAndValue(object status, bool writes, double value)
        {
            var native = new Native { SingleScaleStatus = status, WriteSingleScale = writes, SingleScaleOverride = value };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetScaleValueByType(6));

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetScaleValueByType" }));
        }

        [TestCase(0)]
        [TestCase(13)]
        [TestCase(15)]
        public void RejectsUnknownScaleLayoutsBeforeReadingTheValues(int count)
        {
            var native = new Native { ScaleCountResult = count };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetScaleValues());

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetScaleCount" }));
        }

        [TestCase(-1, true)]
        [TestCase(0, true)]
        [TestCase(1, false)]
        [TestCase(true, true)]
        public void RejectsFailedReadsAndUnwrittenArrays(object status, bool writes)
        {
            var native = new Native { ScaleArrayStatus = status, WriteScaleArray = writes };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetScaleValues());

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetScaleCount", "GetScaleValues" }));
        }

        [Test]
        public void ReadsAReplacedArrayByItsLogicalOrderAndDetachesTheResult()
        {
            var buffer = Array.CreateInstance(typeof(double), new[] { 14 }, new[] { 3 });
            var expected = Enumerable.Range(1, 14).Select(i => (double)i).ToArray();
            for (int i = 0; i < expected.Length; i++)
                buffer.SetValue(expected[i], i + 3);
            var native = new Native { ScaleArrayReplacement = buffer };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Scales result = wrapper.View.GetScaleValues();
                buffer.SetValue(0.0, 9);
                Assert.That(result.ToArray(), Is.EqualTo(expected));
                Assert.That(result.ResultsBendingZ, Is.EqualTo(7.0));
            }
        }

        [Test]
        public void RejectsReplacedArraysWithTheWrongShapeOrElementType()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                foreach (Array malformed in new Array[] { new double[13], new double[2, 7], new float[14] })
                {
                    native.ScaleArrayReplacement = malformed;
                    Assert.Throws<InvalidOperationException>(() => wrapper.View.GetScaleValues());
                }
            }
        }

        [Test]
        public void BuildsAndRoundTripsAnIndependentCompleteValueModel()
        {
            double[] input = Enumerable.Range(1, 14).Select(i => (double)i).ToArray();
            Scales scales = Scales.FromArray(input);
            Assert.That(scales.ToArray(), Is.EqualTo(input));
            input[6] = -1.0;
            Assert.That(scales.ResultsBendingZ, Is.EqualTo(7.0));
            Assert.Throws<ArgumentNullException>(() => Scales.FromArray(null));
            Assert.Throws<ArgumentException>(() => Scales.FromArray(new double[13]));
        }
    }
}
