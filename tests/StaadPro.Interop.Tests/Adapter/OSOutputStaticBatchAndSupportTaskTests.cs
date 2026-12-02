using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public sealed class OSOutputStaticBatchAndSupportTaskTests
    {
        private const string StaticCheck = "GetStaticCheckResult";
        private const string Reactions = "GetSupportReactions";

        [Test]
        public void StaticBatchKeepsOrderDuplicatesAndRejectedCases()
        {
            var native = new OutputWorkflowFixture.Native();
            native.Responses[StaticCheck] = new Queue<object>(new object[] { true, false, true });
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetStaticCheckResultsAsync(new[] { 5, 2, 5 });
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var batch = task.GetAwaiter().GetResult();
                Assert.That(batch.Items.Select(item => item.LoadCaseId), Is.EqualTo(new[] { 5, 2, 5 }));
                Assert.That(batch.Items.Select(item => item.Status),
                    Is.EqualTo(new[] { OutputQueryStatus.Success, OutputQueryStatus.NativeFailure, OutputQueryStatus.Success }));
                Assert.That(batch.SucceededCount, Is.EqualTo(2));
                Assert.That(batch.Items[2].Data.Reactions.Mz, Is.EqualTo(6.25));
                Assert.That(native.Arguments.Select(item => item[0]), Is.EqualTo(new[] { 5, 2, 5 }));
                Assert.That(native.Calls, Is.All.EqualTo(StaticCheck));
                Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));
            }
        }

        [Test]
        public void StaticBatchConsumesItsSelectionOnceAndRejectsBadIdsBeforeDispatch()
        {
            int attempted = 0;
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var empty = wrapper.Output.GetStaticCheckResultsAsync(Array.Empty<int>()).GetAwaiter().GetResult();
                Assert.That(empty.IsSuccessful, Is.True);
                Assert.That(empty.Items, Is.Empty);
                var task = wrapper.Output.GetStaticCheckResultsAsync(InvalidCases());
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => task.GetAwaiter().GetResult()).ParamName,
                    Is.EqualTo("loadCaseIds"));
                Assert.That(attempted, Is.EqualTo(1));
                Assert.That(native.Calls, Is.Empty);
            }

            IEnumerable<int> InvalidCases()
            {
                attempted++;
                yield return 5;
                yield return 0;
            }
        }

        [Test]
        public void SupportTaskNegatesAllSixComponentsAndPreservesIdentifiers()
        {
            var native = new OutputWorkflowFixture.Native();
            native.ReplaceArray = (role, buffer) => new[] { 2d, -3, 4, -5, 6, -7 };
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetSupportForcesAsync(supportId: 17, loadCaseId: 5);
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.IsSuccessful, Is.True);
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.LoadCaseId, Is.EqualTo(5));
                Assert.That(result.Observations.Single().NativeFunction, Is.EqualTo(Reactions));
                var data = result.Data;
                Assert.That(new[] { data.Fx, data.Fy, data.Fz, data.Mx, data.My, data.Mz },
                    Is.EqualTo(new[] { -2d, 3, -4, 5, -6, 7 }));
                Assert.That(native.Calls, Is.EqualTo(new[] { Reactions }));
                Assert.That(native.Arguments.Single(), Is.EqualTo(new[] { 17, 5 }));
                Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void SupportTaskPreservesOrdinaryNativeFailureWithoutData(object status)
        {
            var native = new OutputWorkflowFixture.Native { WriteOutputs = false };
            native.Responses[Reactions] = new Queue<object>(new[] { status });
            using (var wrapper = Wrap(native))
            {
                var task = wrapper.Output.GetSupportForcesAsync(17, 5);
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                Assert.That(task.Result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.That(task.Result.EntityId, Is.EqualTo(17));
                Assert.That(task.Result.LoadCaseId, Is.EqualTo(5));
                Assert.Throws<InvalidOperationException>(() => _ = task.Result.Data);
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void SupportTaskValidatesPublicNamesBeforeCallingOpenStaad()
        {
            var native = new OutputWorkflowFixture.Native();
            using (var wrapper = Wrap(native))
            {
                var invalidSupport = wrapper.Output.GetSupportForcesAsync(0, 5);
                var invalidCase = wrapper.Output.GetSupportForcesAsync(17, 0);
                Assert.That(invalidSupport.IsFaulted && invalidCase.IsFaulted, Is.True);
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => invalidSupport.GetAwaiter().GetResult()).ParamName,
                    Is.EqualTo("supportId"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => invalidCase.GetAwaiter().GetResult()).ParamName,
                    Is.EqualTo("loadCaseId"));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IncompleteNativeSuccessFaultsTheTask(bool staticBatch)
        {
            var native = new OutputWorkflowFixture.Native { ReplaceArray = (_, buffer) => new double[5] };
            using (var wrapper = Wrap(native))
            {
                Task task = Invoke(wrapper.Output, staticBatch);
                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => task.GetAwaiter().GetResult());
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AwaitRethrowsOriginalTransportErrorAndStopsRemainingReads(bool staticBatch)
        {
            var error = new COMException("Transport failure.", unchecked((int)0x80010108));
            int count = 0;
            var native = new OutputWorkflowFixture.Native
            {
                OnCall = _ =>
                {
                    if (++count == (staticBatch ? 2 : 1)) throw error;
                }
            };
            using (var wrapper = Wrap(native))
            {
                Task task = Invoke(wrapper.Output, staticBatch);
                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<COMException>(() => task.GetAwaiter().GetResult()), Is.SameAs(error));
                Assert.That(native.Calls, Has.Count.EqualTo(staticBatch ? 2 : 1));
            }
        }

        private static Task Invoke(IOSOutput output, bool staticBatch) => staticBatch
            ? (Task)output.GetStaticCheckResultsAsync(new[] { 5, 2, 5 })
            : output.GetSupportForcesAsync(17, 5);

        private static OpenStaadWrapper Wrap(object output) =>
            new OpenStaadWrapper(new OutputWorkflowFixture.Root { Output = output });
    }
}
