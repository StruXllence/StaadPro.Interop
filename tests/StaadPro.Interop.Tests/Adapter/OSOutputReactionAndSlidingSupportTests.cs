using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Support;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public sealed class OSOutputReactionAndSlidingSupportTests
    {
        [Test]
        public void ReactionTaskKeepsNativeSignsAndCompletesOnTheCallingApartment()
        {
            var expectedComponents = new[] { 2d, -3, 4, -5, 6, -7 };
            var native = new OutputWorkflowFixture.Native { ReplaceArray = (_, buffer) => expectedComponents };
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetSupportReactionsAsync(17, 5);
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.LoadCaseId, Is.EqualTo(5));
                var data = result.Data;
                Assert.That(new[] { data.Fx, data.Fy, data.Fz, data.Mx, data.My, data.Mz }, Is.EqualTo(expectedComponents));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetSupportReactions" }));
                Assert.That(native.Arguments[0], Is.EqualTo(new[] { 17, 5 }));
                Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void ReactionRejectionReturnsFailureWithoutExposingUnwrittenData(object nativeStatus)
        {
            var native = new OutputWorkflowFixture.Native { WriteOutputs = false };
            native.Responses["GetSupportReactions"] = new Queue<object>(new[] { nativeStatus });
            using (var wrapper = Wrap(native))
            {
                var result = wrapper.Output.GetSupportReactionsAsync(17, 5).GetAwaiter().GetResult();
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.Throws<InvalidOperationException>(() => _ = result.Data);
            }
        }

        [TestCase(0, 5, "supportId")]
        [TestCase(17, 0, "loadCaseId")]
        public void InvalidIdentifiersFaultWithoutDispatch(int support, int loadCase, string parameterName)
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetSupportReactionsAsync(support, loadCase);
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => task.GetAwaiter().GetResult()).ParamName,
                    Is.EqualTo(parameterName));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void MalformedSuccessAndNativeTransportExceptionsFaultTheTask()
        {
            var native = new OutputWorkflowFixture.Native { ReplaceArray = (_, buffer) => new double[5] };
            using (var wrapper = Wrap(native))
            {
                var output = wrapper.Output;
                var malformed = output.GetSupportReactionsAsync(17, 5);
                Assert.Throws<InvalidOperationException>(() => malformed.GetAwaiter().GetResult());
                var failure = new COMException("Disconnected.", unchecked((int)0x80010108));
                native.OnCall = _ => throw failure;
                var disconnected = output.GetSupportReactionsAsync(17, 5);
                Assert.That(Assert.Throws<COMException>(() => disconnected.GetAwaiter().GetResult()), Is.SameAs(failure));
                Assert.That(native.Calls, Has.Count.EqualTo(2));
            }
        }

        [TestCase(GlobalAxis.X, 0)]
        [TestCase(GlobalAxis.Y, 1)]
        [TestCase(GlobalAxis.Z, 2)]
        public void ReleasesOnlyTheRequestedTranslationAndRemovesOnlyItsSpring(GlobalAxis axis, int index)
        {
            var original = CreateFixedBut();
            var sliding = original.WithReleasedTranslation(axis);
            var expectedRelease = new[] { 0d, 0, 0, 1, 0, 1 };
            var expectedSprings = new[] { 11d, 12, 13, 14, 15, 16 };
            expectedRelease[index] = 1;
            expectedSprings[index] = 0;

            Assert.That(sliding.ToReleaseFlags().ToDoubleArray(), Is.EqualTo(expectedRelease));
            Assert.That(sliding.ToSpringConstants().ToArray(), Is.EqualTo(expectedSprings));
            Assert.That(original.ToReleaseFlags().ToDoubleArray(), Is.EqualTo(new[] { 0d, 0, 0, 1, 0, 1 }));
            Assert.That(original.ToSpringConstants().ToArray(), Is.EqualTo(new[] { 11d, 12, 13, 14, 15, 16 }));

            var copy = sliding.ToSpringConstants();
            copy.KFx = 80;
            Assert.That(sliding.ToSpringConstants().ToArray(), Is.EqualTo(expectedSprings));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void RejectsUnsupportedAxes(int axis)
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => CreateFixedBut().WithReleasedTranslation((GlobalAxis)axis)).ParamName,
                Is.EqualTo("slidingAxis"));
        }

        private static FixedButSupportDefinition CreateFixedBut() =>
            new FixedButSupportDefinition(new Releases { Mx = true, Mz = true },
                new Springs { KFx = 11, KFy = 12, KFz = 13, KMx = 14, KMy = 15, KMz = 16 });

        private static OpenStaadWrapper Wrap(object output) =>
            new OpenStaadWrapper(new OutputWorkflowFixture.Root { Output = output });
    }
}
