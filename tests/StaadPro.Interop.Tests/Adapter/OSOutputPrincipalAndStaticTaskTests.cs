using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public sealed class OSOutputPrincipalAndStaticTaskTests
    {
        private const string StressCall = "GetPlateCenterNormalPrincipalStresses";
        private const string StaticCall = "GetStaticCheckResult";

        [Test]
        public void PrincipalStressTaskKeepsFaceOrderOnTheCallingApartment()
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetPlatePrincipalStressesAsync(new LoadCase(23, "Dead"), new Plate { Id = 17 });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.That(result.IsSuccessful, Is.True);
                var data = result.Data;
                Assert.That(new[] { data.MaximumTop, data.MinimumTop, data.MaximumBottom, data.MinimumBottom },
                    Is.EqualTo(new[] { 1.25, 2.25, 3.25, 4.25 }));
                Assert.That(native.Calls, Is.EqualTo(new[] { StressCall }));
                Assert.That(native.Arguments[0], Is.EqualTo(new[] { 17, 23 }));
                Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
            }
        }

        [Test]
        public void StaticTaskCopiesEachBufferIndependentlyAndKeepsSignsAndOrder()
        {
            var native = new OutputWorkflowFixture.Native
            {
                ReplaceArray = (role, buffer) => role == "loads"
                    ? new[] { 1d, -2, 3, -4, 5, -6 }
                    : new[] { -11d, 12, -13, 14, -15, 16 }
            };
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetStaticCheckResultAsync(23);
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.IsSuccessful, Is.True);
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.That(result.EntityId, Is.Null);
                var l = result.Data.Forces;
                var r = result.Data.Reactions;
                Assert.That(new[] { l.Fx, l.Fy, l.Fz, l.Mx, l.My, l.Mz }, Is.EqualTo(new[] { 1d, -2, 3, -4, 5, -6 }));
                Assert.That(new[] { r.Fx, r.Fy, r.Fz, r.Mx, r.My, r.Mz }, Is.EqualTo(new[] { -11d, 12, -13, 14, -15, 16 }));
                Assert.That(native.Calls, Is.EqualTo(new[] { StaticCall }));
                Assert.That(native.Arguments[0], Is.EqualTo(new[] { 23 }));
                Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void BothTasksCompleteWithNativeFailureWhenOpenStaadRejectsTheRequest(object status)
        {
            var native = new OutputWorkflowFixture.Native { WriteOutputs = false };
            native.Responses[StressCall] = new Queue<object>(new[] { status });
            native.Responses[StaticCall] = new Queue<object>(new[] { status });
            using (var wrapper = Wrap(native))
            {
                var principal = wrapper.Output.GetPlatePrincipalStressesAsync(new LoadCase(23, "Dead"), new Plate { Id = 17 });
                var totals = wrapper.Output.GetStaticCheckResultAsync(23);
                Assert.That(principal.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                Assert.That(totals.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                Assert.That(principal.Result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.That(totals.Result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.Throws<InvalidOperationException>(() => _ = principal.Result.Data);
                Assert.Throws<InvalidOperationException>(() => _ = totals.Result.Data);
                Assert.That(native.Calls, Is.EqualTo(new[] { StressCall, StaticCall }));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IncompleteNativeSuccessFaultsTheTask(bool principal)
        {
            var native = new OutputWorkflowFixture.Native();
            if (principal) native.WriteOutputs = false;
            else native.ReplaceArray = (role, buffer) => role == "reactions" ? new double[5] : new double[6];
            using (var wrapper = Wrap(native))
            {
                Task task = Read(wrapper.Output, principal, 23);
                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => task.GetAwaiter().GetResult());
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InvalidCaseIdFaultsBeforeDispatch(bool principal)
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                Task task = Read(wrapper.Output, principal, 0);
                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<ArgumentOutOfRangeException>(() => task.GetAwaiter().GetResult());
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AwaitRethrowsTheOriginalTransportFailure(bool principal)
        {
            var error = new COMException("OpenSTAAD disconnected.", unchecked((int)0x80010108));
            var native = new OutputWorkflowFixture.Native { OnCall = _ => throw error };
            using (var wrapper = Wrap(native))
            {
                Task task = Read(wrapper.Output, principal, 23);
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<COMException>(() => task.GetAwaiter().GetResult()), Is.SameAs(error));
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        private static OpenStaadWrapper Wrap(object output) =>
            new OpenStaadWrapper(new OutputWorkflowFixture.Root { Output = output });

        private static Task Read(IOSOutput output, bool principal, int caseId) =>
            principal
                ? (Task)output.GetPlatePrincipalStressesAsync(new LoadCase(caseId, "Dead"), new Plate { Id = 17 })
                : output.GetStaticCheckResultAsync(caseId);
    }
}
