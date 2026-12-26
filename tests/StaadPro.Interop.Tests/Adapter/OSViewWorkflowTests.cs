using System;
using System.Threading;
using NUnit.Framework;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models;
using Native = PackageVerification.ViewFoundationFixture.Native;
using Root = PackageVerification.ViewFoundationFixture.Root;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public sealed class OSViewWorkflowTests
    {
        [Test]
        public void WorkflowRequestsUseTheSetterCodeTable() =>
            PackageVerification.ViewFoundationFixture.VerifyWorkflowModes();

        [TestCase(0, InterfaceMode.Modeling)]
        [TestCase(1, InterfaceMode.PostProcessing)]
        [TestCase(2, InterfaceMode.InteractiveDesign)]
        [TestCase(4, InterfaceMode.Piping)]
        [TestCase(5, InterfaceMode.BEAVA)]
        [TestCase(7, (InterfaceMode)7)]
        public void PreservesIntegralInterfaceModes(int code, InterfaceMode expected)
        {
            var native = new Native { InterfaceModeResult = (short)code };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.GetInterfaceMode(), Is.EqualTo(expected));

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetInterfaceMode" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [TestCase(WorkflowMode.PreProcessorOrModeling, 0, (short)1, 1)]
        [TestCase(WorkflowMode.PhysicalModeling, 1, false, 0)]
        [TestCase(WorkflowMode.AdvancedSlabDesign, 10, 0, 0)]
        [TestCase(WorkflowMode.ChineseSteelDesign, 13, true, 1)]
        public void SendsTheSelectedWorkflowAndPreservesItsAcknowledgement(WorkflowMode mode, int code, object reply, int expected)
        {
            var native = new Native { WorkflowStatus = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.SetWorkflowMode(mode), Is.EqualTo(expected));

            Assert.That(native.RequestedWorkflow, Is.EqualTo(code));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetInterfaceMode" }));
        }

        [TestCase(-1)]
        [TestCase(4)]
        [TestCase(8)]
        public void RejectsUndefinedWorkflowModesBeforeDispatch(int code)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    wrapper.View.SetWorkflowMode((WorkflowMode)code)).ParamName, Is.EqualTo("workflowMode"));

            Assert.That(native.Calls, Is.Empty);
        }

        [TestCase("1")]
        [TestCase(1.1)]
        [TestCase(long.MaxValue)]
        public void RejectsMalformedNativeResults(object reply)
        {
            var native = new Native { InterfaceModeResult = reply, WorkflowStatus = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetInterfaceMode());
                Assert.Throws<InvalidOperationException>(() => wrapper.View.SetWorkflowMode(WorkflowMode.Piping));
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "GetInterfaceMode", "SetInterfaceMode" }));
        }

        [Test]
        public void UsesTheCapturedViewBinding()
        {
            var prior = new Native();
            var replacement = new Native();
            var root = new Root { View = prior };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var view = wrapper.View;
                root.View = replacement;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => view.GetInterfaceMode());
                Assert.Throws<InvalidOperationException>(() => view.SetWorkflowMode(WorkflowMode.Piping));
            }
            Assert.That(prior.Calls, Is.Empty);
            Assert.That(replacement.Calls, Is.Empty);
        }
    }
}
