using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public sealed class OSOutputPlateResultTaskTests
    {
        private static readonly Point3D Start = new Point3D(0, 2, 0);
        private static readonly Point3D End = new Point3D(3, 2, 4);
        private static Plate[] Plates() => new[] { new Plate { Id = 17 }, null, new Plate { Id = 18 }, new Plate { Id = 17 } };
        private static ILoadCase LoadCase() => new LoadCase(23, "Dead");
        private static OpenStaadWrapper Wrap(object output) =>
            new OpenStaadWrapper(new OutputWorkflowFixture.Root { Output = output });

        [TestCase(false)]
        [TestCase(true)]
        public void CutTaskReadsOnceOnCallerThreadAndReturnsTheSixComponents(bool global)
        {
            var native = new OutputPlateCutLineFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetResultantForceAlongLineForPlateListAsync(Plates(), 23, Start, End, global);
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var forces = task.GetAwaiter().GetResult();
                Assert.That(new[] { forces.Fx, forces.Fy, forces.Fz, forces.Mx, forces.My, forces.Mz },
                    Is.EqualTo(new double[] { 1, -2, 3, -4, 5, -6 }));
                Assert.That(native.Calls, Is.EqualTo(1));
                Assert.That(native.CallingThread, Is.EqualTo(Thread.CurrentThread.ManagedThreadId));
                Assert.That(native.GlobalFlag, Is.EqualTo(global ? 1 : 0));
                Assert.That(native.Plates, Is.EqualTo(new[] { 17, 18 }));
                Assert.That(native.Cases, Is.EqualTo(new[] { 23 }));
                Assert.That(native.Start, Is.EqualTo(new double[] { 0, 2, 0 }));
                Assert.That(native.End, Is.EqualTo(new double[] { 3, 2, 4 }));
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void CutTaskFaultsOnNativeRejection(object status)
        {
            var native = new OutputPlateCutLineFixture.Native { Status = status, WriteCount = 0 };
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetResultantForceAlongLineForPlateListAsync(Plates(), 23, Start, End, false);
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<InvalidOperationException>(() => task.GetAwaiter().GetResult()).Message,
                    Does.Contain("failed to calculate"));
                Assert.That(native.Calls, Is.EqualTo(1));
            }
        }

        [Test]
        public void CutTaskFaultsBeforeDispatchWhenEndpointsCoincide()
        {
            var native = new OutputPlateCutLineFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetResultantForceAlongLineForPlateListAsync(Plates(), 23, Start, Start, false);
                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<ArgumentException>(() => task.GetAwaiter().GetResult());
                Assert.That(native.Calls, Is.Zero);
            }
        }

        [Test]
        public void CutTaskFaultsOnIncompleteNativeSuccess()
        {
            var native = new OutputPlateCutLineFixture.Native { WriteCount = 5 };
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetResultantForceAlongLineForPlateListAsync(Plates(), 23, Start, End, false);
                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => task.GetAwaiter().GetResult());
                Assert.That(native.Calls, Is.EqualTo(1));
            }
        }

        [Test]
        public void CenterTaskReadsOnceOnCallerThreadAndKeepsTheFiveStressesAndIdentities()
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var plate = new Plate { Id = 17 };
                var task = wrapper.Output.GetPlateCenterForcesAsync(LoadCase(), plate);
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                plate.Id = 19;
                native.Arrays["plateForces"].SetValue(99d, 0);
                Assert.That(result.IsSuccessful, Is.True);
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetAllPlateCenterForces" }));
                Assert.That(native.Arguments[0], Is.EqualTo(new[] { 17, 23 }));
                Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
                var data = result.Data;
                Assert.That(new[] { data.Sqx, data.Sqy, data.Sx, data.Sy, data.Sxy },
                    Is.EqualTo(new[] { 1.25, 2.25, 3.25, 4.25, 5.25 }));
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void CenterTaskCompletesWithFailureStatusAndNoDataOnNativeRejection(object status)
        {
            var native = new OutputWorkflowFixture.Native { WriteOutputs = false };
            native.Responses["GetAllPlateCenterForces"] = new Queue<object>(new[] { status });
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterForcesAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.Throws<InvalidOperationException>(() => _ = result.Data);
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [TestCase(true, "loadCase")]
        [TestCase(false, "plate")]
        public void CenterTaskFaultsBeforeDispatchWhenAnInputIsNull(bool missingCase, string parameter)
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterForcesAsync(missingCase ? null : LoadCase(),
                    missingCase ? new Plate { Id = 17 } : null);
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<ArgumentNullException>(() => task.GetAwaiter().GetResult()).ParamName,
                    Is.EqualTo(parameter));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void CenterTaskFaultsOnUnwrittenNativeSuccess()
        {
            var native = new OutputWorkflowFixture.Native { WriteOutputs = false };
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterForcesAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => task.GetAwaiter().GetResult());
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AwaitingEitherTaskRethrowsTheOriginalTransportException(bool cutLine)
        {
            var error = new COMException("Native transport failed.", unchecked((int)0x80010108));
            var cut = new OutputPlateCutLineFixture.Native { Callback = () => throw error };
            var center = new OutputWorkflowFixture.Native { OnCall = _ => throw error };
            using (var wrapper = Wrap(cutLine ? (object)cut : center))
            {
                Task task = Invoke(wrapper.Output, cutLine);
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<COMException>(() => task.GetAwaiter().GetResult()), Is.SameAs(error));
                Assert.That(cut.Calls + center.Calls.Count, Is.EqualTo(1));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EitherTaskFaultsBeforeDispatchWhenOutputBindingWasReplaced(bool cutLine)
        {
            var cut = new OutputPlateCutLineFixture.Native();
            var center = new OutputWorkflowFixture.Native();
            var root = new OutputWorkflowFixture.Root { Output = cutLine ? (object)cut : center };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                IOSOutput previous = wrapper.Output;
                root.Output = new OutputWorkflowFixture.Native();
                wrapper.RefreshComObjects();
                Task task = Invoke(previous, cutLine);
                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => task.GetAwaiter().GetResult());
                Assert.That(cut.Calls + center.Calls.Count, Is.Zero);
            }
        }

        private static Task Invoke(IOSOutput output, bool cutLine) =>
            cutLine
                ? (Task)output.GetResultantForceAlongLineForPlateListAsync(Plates(), 23, Start, End, true)
                : output.GetPlateCenterForcesAsync(LoadCase(), new Plate { Id = 17 });

        [Test]
        public void MomentTaskReturnsCopiedLocalMomentComponentsOnTheCallingApartment()
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterMomentsAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.Result;
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetAllPlateCenterMoments" }));
                Assert.That(native.Arguments[0], Is.EqualTo(new[] { 17, 23 }));
                Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
                Assert.That(result.IsSuccessful, Is.True);
                Assert.That(new[] { result.Data.Mx, result.Data.My, result.Data.Mxy }, Is.EqualTo(new[] { 1.25, 2.25, 3.25 }));
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void MomentTaskReportsNativeRejectionWithoutPublishingUnwrittenValues(object status)
        {
            var native = new OutputWorkflowFixture.Native { WriteOutputs = false };
            native.Responses["GetAllPlateCenterMoments"] = new Queue<object>(new[] { status });
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterMomentsAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                Assert.That(task.Result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.Throws<InvalidOperationException>(() => _ = task.Result.Data);
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void CompositeTaskPreservesCaseMajorOrderAndContinuesAfterOneRejectedComponent()
        {
            var native = new OutputWorkflowFixture.Native();
            native.Responses["GetAllPlateCenterMoments"] = new Queue<object>(new object[] { false, true, true, true });
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterResultsAsync(
                    new[] { LoadCase(), new LoadCase(24, "Live") }, new[] { new Plate { Id = 17 }, new Plate { Id = 17 } });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var batch = task.Result;
                Assert.That(batch.Items.Select(item => item.LoadCaseId), Is.EqualTo(new[] { 23, 23, 24, 24 }));
                Assert.That(batch.Items.Select(item => item.EntityId), Is.All.EqualTo(17));
                Assert.That(batch.Items[0].Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.That(batch.Items[0].Observations, Has.Count.EqualTo(4));
                Assert.That(batch.SucceededCount, Is.EqualTo(3));
                Assert.That(batch.Items[1].Data.Moments.Mxy, Is.EqualTo(3.25));
                Assert.That(native.Calls, Has.Count.EqualTo(16));
                Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));
            }
        }

        [Test]
        public void CompositeTaskFaultsOnValidationAndDoesNotExposeAnIncompleteBatch()
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var cases = new[] { LoadCase() };
                var plates = new[] { new Plate { Id = 17 }, new Plate { Id = 18 } };
                var empty = wrapper.Output.GetPlateCenterResultsAsync(Array.Empty<ILoadCase>(), plates);
                Assert.That(empty.Result.Items, Is.Empty);
                var invalid = wrapper.Output.GetPlateCenterResultsAsync(cases, new[] { plates[0], new Plate { Id = 0 } });
                Assert.That(invalid.IsFaulted, Is.True);
                Assert.Throws<ArgumentOutOfRangeException>(() => invalid.GetAwaiter().GetResult());
                Assert.That(native.Calls, Is.Empty);

                var failure = new COMException("Native read failed.", unchecked((int)0x80010108));
                int momentCalls = 0;
                native.OnCall = operation =>
                {
                    if (operation == "GetAllPlateCenterMoments" && ++momentCalls == 2)
                        throw failure;
                };
                var failed = wrapper.Output.GetPlateCenterResultsAsync(cases, plates);
                Assert.That(failed.IsFaulted, Is.True);
                Assert.That(Assert.Throws<COMException>(() => failed.GetAwaiter().GetResult()), Is.SameAs(failure));
            }
        }

        private static readonly string[] PlateCenterNativeCalls =
        {
            "GetAllPlateCenterForces", "GetAllPlateCenterMoments",
            "GetPlateCenterVonMisesStresses", "GetPlateCenterNormalPrincipalStresses"
        };

        [Test]
        public void SinglePlateTaskCapturesIdentitiesAndReadsEachFamilyOnTheCallingApartment()
        {
            var loadCase = new LoadCase(23, "Dead");
            var plate = new Plate { Id = 17 };
            var native = new OutputWorkflowFixture.Native
            {
                OnCall = operation =>
                {
                    if (operation == PlateCenterNativeCalls[0])
                    {
                        loadCase.Id = 24;
                        loadCase.Title = "Changed";
                        plate.Id = 19;
                    }
                }
            };
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterResultsAsync(loadCase, plate);
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.IsSuccessful, Is.True);
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.That(result.Data.LoadCase.Title, Is.EqualTo("Dead"));
                Assert.That(result.Data.PlateId, Is.EqualTo(17));
                Assert.That(result.Data.Forces.Sqx, Is.EqualTo(1.25));
                Assert.That(result.Data.Moments.Mxy, Is.EqualTo(3.25));
                Assert.That(result.Data.VonMises.Bottom, Is.EqualTo(2.25));
                Assert.That(result.Data.PrincipalStresses, Is.Not.Null);
                Assert.That(result.Observations.Select(item => item.NativeFunction), Is.EqualTo(PlateCenterNativeCalls));
                Assert.That(result.Observations.All(item => item.IsSuccessful), Is.True);
                Assert.That(native.Calls, Is.EqualTo(PlateCenterNativeCalls));
                Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));
                foreach (var args in native.Arguments)
                    Assert.That(args, Is.EqualTo(new[] { 17, 23 }));
            }
        }

        [Test]
        public void SinglePlateTaskKeepsAllObservationsAndUsesTheFirstOrdinaryFailure()
        {
            var native = new OutputWorkflowFixture.Native();
            native.Responses[PlateCenterNativeCalls[1]] = new Queue<object>(new object[] { false });
            native.Responses[PlateCenterNativeCalls[2]] = new Queue<object>(new object[] { 0 });
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterResultsAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.That(result.NativeFunction, Is.EqualTo(PlateCenterNativeCalls[1]));
                Assert.That(result.Observations.Select(item => item.IsSuccessful), Is.EqualTo(new[] { true, false, false, true }));
                Assert.That(native.Calls, Is.EqualTo(PlateCenterNativeCalls));
                Assert.Throws<InvalidOperationException>(() => _ = result.Data);
            }
        }

        [TestCase(true)]
        [TestCase(-1)]
        public void VonMisesTaskPreservesSurfaceOrderAndWrittenZero(object status)
        {
            var native = new OutputWorkflowFixture.Native();
            native.Responses[PlateCenterNativeCalls[2]] = new Queue<object>(new[] { status });
            native.Scalars["top"] = 0d;
            native.Scalars["bottom"] = 19.25d;
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterVonMisesAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.IsSuccessful, Is.True);
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.That(new[] { result.Data.Top, result.Data.Bottom }, Is.EqualTo(new[] { 0d, 19.25d }));
                Assert.That(native.Calls, Is.EqualTo(new[] { PlateCenterNativeCalls[2] }));
                Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void VonMisesTaskCompletesWithFailureAndNoDataForNativeRejection(object status)
        {
            var native = new OutputWorkflowFixture.Native { WriteOutputs = false };
            native.Responses[PlateCenterNativeCalls[2]] = new Queue<object>(new[] { status });
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterVonMisesAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.That(native.Calls, Is.EqualTo(new[] { PlateCenterNativeCalls[2] }));
                Assert.Throws<InvalidOperationException>(() => _ = result.Data);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SinglePlateTasksFaultBeforeNativeCallsForInvalidPlateId(bool composite)
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var invalidPlate = new Plate { Id = 0 };
                Task task = composite
                    ? (Task)wrapper.Output.GetPlateCenterResultsAsync(LoadCase(), invalidPlate)
                    : wrapper.Output.GetPlateCenterVonMisesAsync(LoadCase(), invalidPlate);
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => task.GetAwaiter().GetResult()).ParamName,
                    Is.EqualTo("plate"));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void SinglePlateTaskStopsBeforeLaterFamiliesAndRethrowsTheOriginalTransportError()
        {
            var error = new COMException("Native output unavailable.", unchecked((int)0x80010108));
            var native = new OutputWorkflowFixture.Native
            {
                OnCall = operation =>
                {
                    if (operation == PlateCenterNativeCalls[2])
                        throw error;
                }
            };
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterResultsAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<COMException>(() => task.GetAwaiter().GetResult()), Is.SameAs(error));
                Assert.That(native.Calls, Is.EqualTo(PlateCenterNativeCalls.Take(3)));
            }
        }

        [Test]
        public void VonMisesTaskFaultsWhenNativeSuccessLeavesAValueUnwritten()
        {
            var native = new OutputWorkflowFixture.Native();
            native.Scalars["bottom"] = double.NaN;
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlateCenterVonMisesAsync(LoadCase(), new Plate { Id = 17 });
                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => task.GetAwaiter().GetResult());
                Assert.That(native.Calls, Is.EqualTo(new[] { PlateCenterNativeCalls[2] }));
            }
        }
    }
}
