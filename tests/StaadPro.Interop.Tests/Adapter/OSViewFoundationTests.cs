using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Xml.Linq;
using Microsoft.CSharp.RuntimeBinder;
using NUnit.Framework;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Adapters.Models;
using StaadPro.Interop.Common;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Enums.View;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.View;
using Native = PackageVerification.ViewFoundationFixture.Native;
using Root = PackageVerification.ViewFoundationFixture.Root;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture]
    public class OSViewFoundationTests
    {
        private static readonly string[] Names =
        {
            "ShowFront", "ShowBack", "ShowLeft", "ShowRight", "ShowPlan", "ShowBottom", "ShowIsometric", "RotateUp", "RotateDown", "RotateLeft", "RotateRight", "SpinLeft", "SpinRight",
            "ZoomAll", "ZoomExtentsMainView", "ShowAllMembers", "HideAllMembers", "ShowMember", "ShowMembers", "HideMember", "HideMembers", "HidePlate", "HideSolid", "HideSurface"
        };

        private static IEnumerable<object[]> OrientationVersions
        {
            get
            {
                foreach (string name in Names)
                    foreach (int version in new[] { 24, 25, 26 })
                        yield return new object[] { name, version };
            }
        }

        private static bool IsAngular(string name) => name.StartsWith("Rotate") || name.StartsWith("Spin");

        private static ViewOperationResult Request(IOSView view, string name)
        {
            switch (name)
            {
                case "ShowFront": return view.ShowFront();
                case "ShowBack": return view.ShowBack();
                case "ShowLeft": return view.ShowLeft();
                case "ShowRight": return view.ShowRight();
                case "ShowPlan": return view.ShowPlan();
                case "ShowBottom": return view.ShowBottom();
                case "ShowIsometric": return view.ShowIsometric();
                case "RotateUp": return view.RotateUp(15.0);
                case "RotateDown": return view.RotateDown(15.0);
                case "RotateLeft": return view.RotateLeft(15.0);
                case "RotateRight": return view.RotateRight(15.0);
                case "SpinLeft": return view.SpinLeft(15.0);
                case "SpinRight": return view.SpinRight(15.0);
                case "ZoomAll": return view.ZoomAll();
                case "ZoomExtentsMainView": return view.ZoomExtentsMainView();
                case "ShowAllMembers": return view.ShowAllMembers();
                case "HideAllMembers": return view.HideAllMembers();
                case "ShowMember": return view.ShowMember(new Beam { Id = 17 });
                case "HideMember": return view.HideMember(new Beam { Id = 17 });
                case "ShowMembers": return view.ShowMembers(new[] { new Beam { Id = 17 } });
                case "HideMembers": return view.HideMembers(new[] { new Beam { Id = 17 } });
                case "HidePlate": return view.HidePlate(new Plate { Id = 17 });
                case "HideSolid": return view.HideSolid(17);
                case "HideSurface": return view.HideSurface(17);
                default: throw new ArgumentOutOfRangeException(nameof(name));
            }
        }

        [TestCaseSource(nameof(OrientationVersions))]
        public void OrientationUsesCapturedViewAndCallerThreadWithoutInventedAcknowledgement(string name, int version)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native, Major = version }))
            {
                Assert.That(native.Calls, Is.Empty, "Acquiring the wrapper must not change orientation.");
                var result = Request(wrapper.View, name);
                Assert.That(native.Calls, Is.EqualTo(new[] { name }));
                Assert.That(native.Threads.Single(), Is.EqualTo(Thread.CurrentThread.ManagedThreadId));
                Assert.That(result.NativeFunction, Is.EqualTo(name));
                Assert.That(result.Status, Is.EqualTo(ViewOperationStatus.InvokedWithoutAcknowledgement));
                Assert.That(result.IsSuccessful, Is.False);
                Assert.That(result.NativeReturnCode, Is.Null);
                Assert.That(native.RotationAngles, Is.EqualTo(IsAngular(name) ? new[] { 15.0 } : new double[0]));
                Assert.That(native.ShownMemberIds, Is.EqualTo(name == "ShowMember" ? new[] { 17 } : new int[0]));
            }
        }

        [TestCaseSource(nameof(Names))]
        public void OldViewBindingsRejectReplacementAndDisposalBeforeCallingNative(string name)
        {
            var native = new Native();
            var root = new Root { View = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var old = wrapper.View;
                var replacement = new Native();
                root.View = replacement;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => Request(old, name));
                Assert.That(native.Calls, Is.Empty);
                Assert.That(replacement.Calls, Is.Empty);
                var current = wrapper.View;
                wrapper.Dispose();
                Assert.Throws<InvalidOperationException>(() => Request(current, name));
                Assert.That(replacement.Calls, Is.Empty);
            }
        }

        [TestCaseSource(nameof(Names))]
        public void ReplacementDuringNativeCallThrowsWithoutFallbackOrRetry(string name)
        {
            var native = new Native();
            var replacement = new Native();
            var root = new Root { View = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var api = wrapper.View;
                native.OnCall = () => { root.View = replacement; wrapper.RefreshComObjects(); };
                Assert.Throws<InvalidOperationException>(() => Request(api, name));
                Assert.That(native.Calls, Is.EqualTo(new[] { name }));
                Assert.That(replacement.Calls, Is.Empty);
            }
        }

        [TestCaseSource(nameof(Names))]
        public void DisposalDuringNativeCallThrowsWithoutReturningAReceiptOrRetrying(string name)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                native.OnCall = wrapper.Dispose;
                Assert.Throws<InvalidOperationException>(() => Request(wrapper.View, name));
                Assert.That(native.Calls, Is.EqualTo(new[] { name }));
            }
        }

        [TestCaseSource(nameof(Names))]
        public void OriginalNativeErrorPropagatesWithoutAnotherInstanceOrRetry(string name)
        {
            var error = new COMException("native UI error", unchecked((int)0x80004005));
            var native = new Native { OnCall = () => throw error };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<COMException>(() => Request(wrapper.View, name)), Is.SameAs(error));
                Assert.That(native.Calls, Is.EqualTo(new[] { name }));
            }
        }

        [TestCaseSource(nameof(Names))]
        public void MissingNativeMethodPropagatesBindingError(string name)
        {
            using (var wrapper = new OpenStaadWrapper(new Root { View = new object() }))
                Assert.Throws<RuntimeBinderException>(() => Request(wrapper.View, name));
        }

        [TestCase(true, true)]
        [TestCase(1, true)]
        [TestCase(false, false)]
        [TestCase(0, false)]
        public void ClosesTheActiveWindowOnceAndReturnsTheNativeAcknowledgement(object reply, bool expected)
        {
            var native = new Native { CloseReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(wrapper.View.CloseActiveWindow(), Is.EqualTo(expected));
                Assert.That(native.Calls, Is.EqualTo(new[] { "CloseActiveWindow" }));
            }
        }

        [Test]
        public void RejectsAnInvalidWindowCloseReplyWithoutRetrying()
        {
            var native = new Native { CloseReply = 2 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.View.CloseActiveWindow());
                Assert.That(native.Calls, Is.EqualTo(new[] { "CloseActiveWindow" }));
            }
        }

        [TestCase(0, 0)]
        [TestCase((short)2, 2)]
        [TestCase(4L, 4)]
        public void ReturnsTheNativeWindowCountIncludingZero(object reply, int expected)
        {
            var native = new Native { WindowCountReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(wrapper.View.GetWindowCount(), Is.EqualTo(expected));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetWindowCount" }));
            }
        }

        [TestCase(-1)]
        [TestCase(2147483648L)]
        [TestCase(true)]
        [TestCase("4")]
        public void RejectsInvalidWindowCountsWithoutRetry(object reply)
        {
            var native = new Native { WindowCountReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetWindowCount());
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetWindowCount" }));
            }
        }

        [TestCase(1, "  View \u0394  ", "  View \u0394  ")]
        [TestCase(2, "", "")]
        [TestCase(int.MaxValue, null, "")]
        public void QueriesTheExactWindowIdAndPreservesTitleText(int windowId, string reply, string expected)
        {
            var native = new Native { WindowTitleReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = (OSViewAdapter)wrapper.View;
                Assert.That(view.GetWindowTitle(windowId: windowId), Is.EqualTo(expected));
                Assert.That(native.WindowIds, Is.EqualTo(new[] { windowId }));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetWindowTitle" }));
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void RejectsNonpositiveWindowIdsBeforeNativeAccess(int windowId)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var error = Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.GetWindowTitle(windowId));
                Assert.That(error.ParamName, Is.EqualTo("windowId"));
                Assert.That(native.Calls, Is.Empty);
            }
        }

        [Test]
        public void RejectsAWindowTitleOfAnUnexpectedType()
        {
            var native = new Native { WindowTitleReply = 9 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetWindowTitle(1));
                Assert.That(native.Calls, Is.EqualTo(new[] { "GetWindowTitle" }));
            }
        }

        [TestCase(true, 1)]
        [TestCase(1, 1)]
        [TestCase(false, 0)]
        [TestCase(0, 0)]
        public void ActivatesTheRequestedWindowOnceAndReturnsTheAcknowledgement(object reply, int expected)
        {
            var native = new Native { ActiveWindowReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.SetActiveWindow(windowId: 2), Is.EqualTo(expected));

            Assert.That(native.WindowIds, Is.EqualTo(new[] { 2 }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetActiveWindow" }));
        }

        [Test]
        public void RejectsInvalidActivationInputAndNativeRepliesWithoutRetry()
        {
            var native = new Native { ActiveWindowReply = 2 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.SetActiveWindow(0));
                Assert.That(native.Calls, Is.Empty);
                Assert.Throws<InvalidOperationException>(() => wrapper.View.SetActiveWindow(1));
            }

            Assert.That(native.Calls, Is.EqualTo(new[] { "SetActiveWindow" }));
        }

        [TestCase(true, 1)]
        [TestCase(1, 1)]
        [TestCase(false, 0)]
        [TestCase(0, 0)]
        public void PlacesTheActiveWindowWithTheSuppliedDesktopRectangle(object reply, int expected)
        {
            var native = new Native { WindowPositionReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.SetActiveWindowPositionAndSize(left: 0, top: 24, pxWidth: 640, pxHeight: 480),
                    Is.EqualTo(expected));

            Assert.That(native.Calls, Is.EqualTo(new[] { "SetWindowPosition" }));
            Assert.That(native.WindowPosition, Is.EqualTo(new[] { 0, 24, 640, 480 }));
        }

        [Test]
        public void RejectsInvalidWindowRectanglesAndMalformedReplies()
        {
            var native = new Native { WindowPositionReply = "1" };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => view.SetActiveWindowPositionAndSize(-1, 0, 1, 1)).ParamName, Is.EqualTo("left"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => view.SetActiveWindowPositionAndSize(0, -1, 1, 1)).ParamName, Is.EqualTo("top"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => view.SetActiveWindowPositionAndSize(0, 0, 0, 1)).ParamName, Is.EqualTo("pxWidth"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => view.SetActiveWindowPositionAndSize(0, int.MaxValue, 1, 1)).ParamName, Is.EqualTo("pxHeight"));
                Assert.That(native.Calls, Is.Empty);
                Assert.Throws<InvalidOperationException>(() => view.SetActiveWindowPositionAndSize(0, 0, 1, 1));
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetWindowPosition" }));
        }

        [TestCase(true)]
        [TestCase(1)]
        public void ReadsAcknowledgedDesktopDimensionsInPixelOrder(object reply)
        {
            var native = new Native { DesktopSizeReply = reply, DesktopWidth = 1536, DesktopHeight = 864 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var size = wrapper.View.GetApplicationDesktopSize();
                Assert.That(size.WidthPixels, Is.EqualTo(1536));
                Assert.That(size.HeightPixels, Is.EqualTo(864));
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "GetApplicationDesktopSize" }));
        }

        [TestCase(false, 1280, 720)]
        [TestCase("1", 1280, 720)]
        [TestCase(true, null, 720)]
        [TestCase(true, 1280, null)]
        [TestCase(true, 1280, 0)]
        public void RejectsUnacknowledgedIncompleteOrInvalidDesktopSizes(object reply, int? width, int? height)
        {
            var native = new Native { DesktopSizeReply = reply, DesktopWidth = width, DesktopHeight = height };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetApplicationDesktopSize());

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetApplicationDesktopSize" }));
        }

        [Test]
        public void RequestsASelectionViewOnceOnTheCallingThread()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.CreateNewViewForSelections();

            Assert.That(native.Calls, Is.EqualTo(new[] { "CreateNewViewForSelections" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [TestCase(ViewOptions.ViewInNewWindow, 0)]
        [TestCase(ViewOptions.ViewInActiveWindow, 1)]
        public void CreatesSelectionViewInTheRequestedWindow(ViewOptions option, int nativeCode)
        {
            var native = new Native { SelectionViewReply = true };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.CreateNewViewForSelections(option);

            Assert.That(native.ViewOptionCodes, Is.EqualTo(new[] { nativeCode }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "CreateNewViewForSelectionsEx" }));
        }

        [TestCase(false)]
        [TestCase(2)]
        public void RejectsAnUnconfirmedOptionsAwareSelectionView(object reply)
        {
            var native = new Native { SelectionViewReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() =>
                    wrapper.View.CreateNewViewForSelections(ViewOptions.ViewInActiveWindow));

            Assert.That(native.Calls, Is.EqualTo(new[] { "CreateNewViewForSelectionsEx" }));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(-100)]
        public void OpenViewPreservesTheSavedNameDefaultPlacementAndNativeStatus(int status)
        {
            var native = new Native { OpenViewReply = status };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.OpenView(viewName: "  Framing plan  "), Is.EqualTo(status));

            Assert.That(native.OpenedViewName, Is.EqualTo("  Framing plan  "));
            Assert.That(native.ViewOptionCodes, Is.EqualTo(new[] { 0 }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "OpenView" }));
        }

        [TestCase(false, 2)]
        [TestCase(true, 1)]
        [TestCase(false, 0)]
        [TestCase(true, -1)]
        [TestCase(false, -100)]
        public void SaveViewPreservesTheNameOverwriteOptionAndNativeStatus(bool overwrite, int status)
        {
            var native = new Native { SaveViewReply = status };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.SaveView(viewName: "  Framing plan  ", overwrite: overwrite), Is.EqualTo(status));

            Assert.That(native.SavedViewName, Is.EqualTo("  Framing plan  "));
            Assert.That(native.SaveOverwriteOption, Is.EqualTo(overwrite ? 1 : 0));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SaveView" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(-100)]
        public void RenameActiveViewPreservesTheNameAndNativeStatus(int status)
        {
            var native = new Native { RenameViewReply = (short)status };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.RenameActiveView(newName: "  Detailed framing  "), Is.EqualTo(status));

            Assert.That(native.RenamedViewName, Is.EqualTo("  Detailed framing  "));
            Assert.That(native.Calls, Is.EqualTo(new[] { "RenameView" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void SavedViewUpdatesValidateBothNamesBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.View.SaveView(null, false)).ParamName, Is.EqualTo("viewName"));
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.View.RenameActiveView(null)).ParamName, Is.EqualTo("newName"));
                foreach (string invalidName in new[] { " ", "Frame\0Detail" })
                {
                    Assert.That(Assert.Throws<ArgumentException>(() => wrapper.View.SaveView(invalidName, false)).ParamName, Is.EqualTo("viewName"));
                    Assert.That(Assert.Throws<ArgumentException>(() => wrapper.View.RenameActiveView(invalidName)).ParamName, Is.EqualTo("newName"));
                }
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(2147483648L)]
        public void SavedViewUpdatesRejectMalformedNativeStatuses(object reply)
        {
            var native = new Native { SaveViewReply = reply, RenameViewReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.Throws<InvalidOperationException>(() => wrapper.View.SaveView("Framing plan", false));
                Assert.Throws<InvalidOperationException>(() => wrapper.View.RenameActiveView("Detailed framing"));
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "SaveView", "RenameView" }));
        }

        [Test]
        public void ValidatesViewOptionsAndSavedNamesBeforeNativeDispatch()
        {
            var native = new Native { OpenViewReply = true };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.CreateNewViewForSelections((ViewOptions)2)).ParamName,
                    Is.EqualTo("viewOptions"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.OpenView("Frame", (ViewOptions)2)).ParamName,
                    Is.EqualTo("viewOptions"));
                Assert.Throws<ArgumentNullException>(() => wrapper.View.OpenView(null));
                Assert.Throws<ArgumentException>(() => wrapper.View.OpenView(" "));
                Assert.Throws<ArgumentException>(() => wrapper.View.OpenView("Frame\0Detail"));
                Assert.That(native.Calls, Is.Empty);

                Assert.Throws<InvalidOperationException>(() => wrapper.View.OpenView("Frame", ViewOptions.ViewInActiveWindow));
            }
            Assert.That(native.ViewOptionCodes, Is.EqualTo(new[] { 1 }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "OpenView" }));
        }

        [Test]
        public void DetachAndRefreshDispatchOnceOnTheCallerThread()
        {
            var native = new Native { DetachViewReply = (short)1 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                wrapper.View.DetachActiveView();
                new OSViewAdapter(wrapper).RefreshView();
            }

            Assert.That(native.Calls, Is.EqualTo(new[] { "DetachView", "RefreshView" }));
            int caller = Thread.CurrentThread.ManagedThreadId;
            Assert.That(native.Threads, Is.EqualTo(new[] { caller, caller }));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(true)]
        [TestCase(2147483648L)]
        public void DetachRequiresIntegralSuccessWithoutRetry(object reply)
        {
            var native = new Native { DetachViewReply = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.DetachActiveView());

            Assert.That(native.Calls, Is.EqualTo(new[] { "DetachView" }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DetachOrRefreshDetectsAReplacedBindingDuringDispatch(bool detach)
        {
            var native = new Native();
            var replacement = new Native();
            var root = new Root { View = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var captured = wrapper.View;
                native.OnCall = () =>
                {
                    root.View = replacement;
                    wrapper.RefreshComObjects();
                };

                Assert.Throws<InvalidOperationException>(() =>
                {
                    if (detach) captured.DetachActiveView();
                    else captured.RefreshView();
                });
            }

            Assert.That(native.Calls, Is.EqualTo(new[] { detach ? "DetachView" : "RefreshView" }));
            Assert.That(replacement.Calls, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DetachOrRefreshPropagatesTheNativeException(bool detach)
        {
            var failure = new COMException("View request failed.", unchecked((int)0x80004005));
            var native = new Native { OnCall = () => throw failure };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var thrown = Assert.Throws<COMException>(() =>
                {
                    if (detach) wrapper.View.DetachActiveView();
                    else wrapper.View.RefreshView();
                });
                Assert.That(thrown, Is.SameAs(failure));
            }

            Assert.That(native.Calls, Is.EqualTo(new[] { detach ? "DetachView" : "RefreshView" }));
        }

        [Test]
        public void SurfaceBatchCapturesEveryIdOnceInOrder()
        {
            var native = new Native();
            int enumerations = 0;
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.HideSurfaces(Selection());

            Assert.That(enumerations, Is.EqualTo(1));
            Assert.That(native.HiddenSurfaceIds, Is.EqualTo(new[] { 63, int.MaxValue, 63 }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "HideSurface", "HideSurface", "HideSurface" }));
            Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));

            IEnumerable<int> Selection()
            {
                enumerations++;
                yield return 63;
                yield return int.MaxValue;
                yield return 63;
            }
        }

        [Test]
        public void EntityVisibilityUsesTheGenericNativeRouteAndCapturedId()
        {
            var native = new Native();
            var plate = new Plate { Id = int.MaxValue };
            IEntity record = plate;
            native.OnCall = () => plate.Id = 21;
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                new OSViewAdapter(wrapper).HideEntity(entity: record);

            Assert.That(native.HiddenEntityIds, Is.EqualTo(new[] { int.MaxValue }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "HideEntity" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void SurfaceAndEntityVisibilityValidateBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.View.HideSurfaces(null)).ParamName,
                    Is.EqualTo("surfaceIds"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.HideSurfaces(new[] { 63, -1 })).ParamName,
                    Is.EqualTo("surfaceIds"));
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.View.HideEntity(null)).ParamName,
                    Is.EqualTo("entity"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.HideEntity(new Plate { Id = 0 })).ParamName,
                    Is.EqualTo("entity"));
                wrapper.View.HideSurfaces(Array.Empty<int>());
            }

            Assert.That(native.Calls, Is.Empty);
        }

        [TestCase(EntityType.Node, 1)]
        [TestCase(EntityType.Beam, 2)]
        [TestCase(EntityType.Plate, 3)]
        [TestCase(EntityType.Solid, 4)]
        [TestCase(EntityType.Surface, 5)]
        public void EntitySelectionMapsThePublicTypeAndSnapshotsIdsOnce(EntityType entityType, int typeCode)
        {
            var native = new Native();
            int enumerations = 0;
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.SelectEntities(entityType: entityType, entities: Selection());

            Assert.That(enumerations, Is.EqualTo(1));
            Assert.That(native.SelectedEntityTypeCodes, Is.EqualTo(new[] { typeCode }));
            Assert.That(native.SelectedEntityBatches.Single(), Is.EqualTo(new[] { 29, 17, 29 }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectByItemList" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));

            IEnumerable<IEntity> Selection()
            {
                enumerations++;
                var entity = new Plate();
                foreach (int id in new[] { 29, 17, 29 })
                {
                    entity.Id = id;
                    yield return entity;
                }
            }
        }

        [Test]
        public void EntitySelectionValidatesAllInputsBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                IOSView view = wrapper.View;
                var valid = new Plate { Id = 17 };
                foreach (EntityType unsupported in new[] { EntityType.PhysicalMember, (EntityType)99 })
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SelectEntities(unsupported, new[] { valid })).ParamName, Is.EqualTo("entityType"));
                Assert.That(Assert.Throws<ArgumentNullException>(() =>
                    view.SelectEntities(EntityType.Plate, null)).ParamName, Is.EqualTo("entities"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    view.SelectEntities(EntityType.Plate, new[] { valid, null })).ParamName, Is.EqualTo("entities"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SelectEntities(EntityType.Plate, new[] { valid, new Plate() })).ParamName, Is.EqualTo("entities"));
                view.SelectEntities(EntityType.Plate, Array.Empty<IEntity>());
            }

            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void GroupSelectionPassesTheLiteralNameAndRequiresAcknowledgement()
        {
            var native = new Native { SelectGroupReply = (short)1 };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = new OSViewAdapter(wrapper);
                view.SelectGroup(groupName: "  _Floor Plates  ");
                native.SelectGroupReply = false;
                Assert.Throws<InvalidOperationException>(() => view.SelectGroup("_Missing"));
                native.SelectGroupReply = "true";
                Assert.Throws<InvalidOperationException>(() => view.SelectGroup("_Malformed"));
            }

            Assert.That(native.SelectedGroups, Is.EqualTo(new[] { "  _Floor Plates  ", "_Missing", "_Malformed" }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectGroup", "SelectGroup", "SelectGroup" }));
            Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));
        }

        [Test]
        public void GroupSelectionRejectsInvalidNamesBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.View.SelectGroup(null)).ParamName,
                    Is.EqualTo("groupName"));
                foreach (string invalid in new[] { "", " \t", "_Floor\0Plates" })
                    Assert.That(Assert.Throws<ArgumentException>(() => wrapper.View.SelectGroup(invalid)).ParamName,
                        Is.EqualTo("groupName"));
            }

            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void SurfaceBatchStopsAtTheFirstNativeFailure()
        {
            var native = new Native();
            var error = new COMException("Surface visibility failed.", unchecked((int)0x80004005));
            native.OnCall = () =>
            {
                if (native.Calls.Count == 2)
                    throw error;
            };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(Assert.Throws<COMException>(() => wrapper.View.HideSurfaces(new[] { 63, 71, 79 })), Is.SameAs(error));

            Assert.That(native.HiddenSurfaceIds, Is.EqualTo(new[] { 63, 71 }));
        }

        [Test]
        public void SurfaceBatchStopsAfterBindingReplacement()
        {
            var native = new Native();
            var replacement = new Native();
            var root = new Root { View = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                native.OnCall = () =>
                {
                    root.View = replacement;
                    wrapper.RefreshComObjects();
                };
                Assert.Throws<InvalidOperationException>(() => wrapper.View.HideSurfaces(new[] { 63, 71 }));
            }

            Assert.That(native.HiddenSurfaceIds, Is.EqualTo(new[] { 63 }));
            Assert.That(replacement.Calls, Is.Empty);
        }

        [Test]
        public void EntityVisibilityRejectsAReplacedBindingBeforeDispatch()
        {
            var native = new Native();
            var replacement = new Native();
            var root = new Root { View = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var captured = wrapper.View;
                root.View = replacement;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => captured.HideEntity(new Plate { Id = 17 }));
            }

            Assert.That(native.Calls, Is.Empty);
            Assert.That(replacement.Calls, Is.Empty);
        }

        [Test]
        public void HidesEachCapturedSolidInOrderOnTheCallingThread()
        {
            var native = new Native();
            int enumerations = 0;
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.HideSolids(Selection());

            Assert.That(enumerations, Is.EqualTo(1));
            Assert.That(native.HiddenSolidIds, Is.EqualTo(new[] { 14, int.MaxValue, 14 }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "HideSolid", "HideSolid", "HideSolid" }));
            Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));

            IEnumerable<int> Selection()
            {
                enumerations++;
                yield return 14;
                yield return int.MaxValue;
                yield return 14;
            }
        }

        [Test]
        public void ValidatesAllSolidIdsBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.View.HideSolids(null)).ParamName,
                    Is.EqualTo("solidIds"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.HideSolids(new[] { 14, 0 })).ParamName,
                    Is.EqualTo("solidIds"));
                wrapper.View.HideSolids(Array.Empty<int>());
            }

            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void StopsHidingSolidsWhenTheBindingIsDisposedDuringDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                native.OnCall = wrapper.Dispose;
                Assert.Throws<InvalidOperationException>(() => wrapper.View.HideSolids(new[] { 14, 27 }));
            }

            Assert.That(native.HiddenSolidIds, Is.EqualTo(new[] { 14 }));
        }

        [Test]
        public void HidesPlatesOncePerCapturedIdInInputOrder()
        {
            var native = new Native();
            int enumerations = 0;
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.HidePlates(Selection());

            Assert.That(enumerations, Is.EqualTo(1));
            Assert.That(native.HiddenPlateIds, Is.EqualTo(new[] { 17, 29, 17 }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "HidePlate", "HidePlate", "HidePlate" }));
            Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));

            IEnumerable<Plate> Selection()
            {
                enumerations++;
                var plate = new Plate { Id = 17 };
                yield return plate;
                plate.Id = 29;
                yield return plate;
                plate.Id = 17;
                yield return plate;
            }
        }

        [Test]
        public void ValidatesTheCompletePlateSelectionBeforeNativeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var valid = new Plate { Id = 17 };
                Assert.That(Assert.Throws<ArgumentNullException>(() => wrapper.View.HidePlates(null)).ParamName, Is.EqualTo("plates"));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    wrapper.View.HidePlates(new[] { valid, null })).ParamName, Is.EqualTo("plates"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    wrapper.View.HidePlates(new[] { valid, new Plate() })).ParamName, Is.EqualTo("plates"));
                wrapper.View.HidePlates(Array.Empty<Plate>());
            }

            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void StopsHidingPlatesAtTheFirstNativeError()
        {
            var native = new Native();
            var failure = new COMException("The graphical view rejected the request.");
            native.OnCall = () =>
            {
                if (native.Calls.Count == 2)
                    throw failure;
            };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var plates = new[] { new Plate { Id = 17 }, new Plate { Id = 29 }, new Plate { Id = 31 } };
                Assert.That(Assert.Throws<COMException>(() => wrapper.View.HidePlates(plates)), Is.SameAs(failure));
            }

            Assert.That(native.HiddenPlateIds, Is.EqualTo(new[] { 17, 29 }));
        }

        [Test]
        public void StopsThePlateBatchAfterTheViewBindingIsDisposed()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                native.OnCall = wrapper.Dispose;
                var plates = new[] { new Plate { Id = 17 }, new Plate { Id = 29 } };
                Assert.Throws<InvalidOperationException>(() => wrapper.View.HidePlates(plates));
            }

            Assert.That(native.HiddenPlateIds, Is.EqualTo(new[] { 17 }));
        }

        [TestCase(EntityType.Node, 1)]
        [TestCase(EntityType.Beam, 2)]
        [TestCase(EntityType.Plate, 3)]
        [TestCase(EntityType.Solid, 4)]
        [TestCase(EntityType.Surface, 5)]
        public void InvertsSelectionWithTheDocumentedAnalyticalTypeCode(EntityType type, int nativeType)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.SelectInverse(entityType: type);

            Assert.That(native.InverseSelectionTypeCodes, Is.EqualTo(new[] { nativeType }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectInverse" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void RejectsUnknownInverseSelectionTypesBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.SelectInverse((EntityType)int.MaxValue)).ParamName,
                    Is.EqualTo("entityType"));

            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void PropagatesInverseSelectionFailureWithoutRetry()
        {
            var native = new Native();
            var failure = new COMException("Native inverse selection failed.");
            native.OnCall = () => throw failure;
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(Assert.Throws<COMException>(() => wrapper.View.SelectInverse(EntityType.Beam)), Is.SameAs(failure));

            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectInverse" }));
        }

        [TestCase(GlobalAxis.X, "X")]
        [TestCase(GlobalAxis.Y, "Y")]
        [TestCase(GlobalAxis.Z, "Z")]
        public void ParallelSelectionSendsTheNativeAxisString(GlobalAxis axis, string label)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.SelectMembersParallelTo(globalAxis: axis);

            Assert.That(native.ParallelSelectionAxes, Is.EqualTo(new[] { label }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectMembersParallelTo" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [TestCase(EntityType.Beam, 1)]
        [TestCase(EntityType.Plate, 2)]
        [TestCase(EntityType.Solid, 3)]
        public void ConnectedSelectionSendsTheNativeTypeAndMemberNumber(EntityType entityType, int code)
        {
            var native = new Native();
            var beam = new Beam { Id = 17 };
            native.OnCall = () => beam.Id = 29;
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                new OSViewAdapter(wrapper).SelectEntitiesConnectedToMember(entityType: entityType, beam: beam);

            Assert.That(native.ConnectedSelectionTypes, Is.EqualTo(new[] { code }));
            Assert.That(native.ConnectedSelectionMembers, Is.EqualTo(new[] { 17 }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectEntitiesConnectedToMember" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void ParallelAndConnectedSelectionRejectInvalidArgumentsBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                IOSView view = wrapper.View;
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SelectMembersParallelTo((GlobalAxis)3)).ParamName, Is.EqualTo("globalAxis"));
                foreach (EntityType invalid in new[] { EntityType.Node, EntityType.Surface, EntityType.PhysicalMember, (EntityType)99 })
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SelectEntitiesConnectedToMember(invalid, new Beam { Id = 17 })).ParamName, Is.EqualTo("entityType"));
                Assert.That(Assert.Throws<ArgumentNullException>(() =>
                    view.SelectEntitiesConnectedToMember(EntityType.Beam, null)).ParamName, Is.EqualTo("beam"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SelectEntitiesConnectedToMember(EntityType.Beam, new Beam())).ParamName, Is.EqualTo("beam"));
            }

            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void ConnectedSelectionPropagatesNativeFailuresWithoutRetry()
        {
            var failure = new COMException("Selection failed.", unchecked((int)0x80004005));
            var native = new Native { OnCall = () => throw failure };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.View.SelectEntitiesConnectedToMember(EntityType.Solid, new Beam { Id = 17 })), Is.SameAs(failure));

            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectEntitiesConnectedToMember" }));
        }

        [TestCase(EntityType.Beam, 1)]
        [TestCase(EntityType.Plate, 2)]
        [TestCase(EntityType.Solid, 3)]
        public void SelectsConnectedEntitiesUsingNodeAndPlateIds(EntityType entityType, int code)
        {
            var native = new Native();
            var node = new Node { Id = 31 };
            var plate = new Plate { Id = int.MaxValue };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                native.OnCall = () => node.Id = 11;
                wrapper.View.SelectEntitiesConnectedToNode(entityType: entityType, node: node);
                native.OnCall = () => plate.Id = 12;
                new OSViewAdapter(wrapper).SelectEntitiesConnectedToPlate(entityType: entityType, plate: plate);
            }

            Assert.That(native.ConnectedSelectionTypes, Is.EqualTo(new[] { code, code }));
            Assert.That(native.ConnectedSelectionNodes, Is.EqualTo(new[] { 31 }));
            Assert.That(native.ConnectedSelectionPlates, Is.EqualTo(new[] { int.MaxValue }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectEntitiesConnectedToNode", "SelectEntitiesConnectedToPlate" }));
            Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));
        }

        [TestCase(EntityType.Node)]
        [TestCase(EntityType.Surface)]
        [TestCase(EntityType.PhysicalMember)]
        [TestCase((EntityType)(-1))]
        public void RejectsUnsupportedTargetsForNodeAndPlateSelection(EntityType entityType)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    wrapper.View.SelectEntitiesConnectedToNode(entityType, new Node { Id = 31 })).ParamName, Is.EqualTo("entityType"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    wrapper.View.SelectEntitiesConnectedToPlate(entityType, new Plate { Id = 42 })).ParamName, Is.EqualTo("entityType"));
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void RejectsMissingNodeAndPlateIdentitiesBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                IOSView view = wrapper.View;
                Assert.That(Assert.Throws<ArgumentNullException>(() =>
                    view.SelectEntitiesConnectedToNode(EntityType.Beam, null)).ParamName, Is.EqualTo("node"));
                Assert.That(Assert.Throws<ArgumentNullException>(() =>
                    view.SelectEntitiesConnectedToPlate(EntityType.Beam, null)).ParamName, Is.EqualTo("plate"));
                foreach (int id in new[] { 0, -1 })
                {
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SelectEntitiesConnectedToNode(EntityType.Beam, new Node { Id = id })).ParamName, Is.EqualTo("node"));
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SelectEntitiesConnectedToPlate(EntityType.Beam, new Plate { Id = id })).ParamName, Is.EqualTo("plate"));
                }
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void ConnectedNodeAndPlateSelectionRequiresTheCapturedView()
        {
            var native = new Native();
            var replacement = new Native();
            var root = new Root { View = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                IOSView view = wrapper.View;
                root.View = replacement;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() =>
                    view.SelectEntitiesConnectedToNode(EntityType.Beam, new Node { Id = 31 }));
                Assert.Throws<InvalidOperationException>(() =>
                    view.SelectEntitiesConnectedToPlate(EntityType.Beam, new Plate { Id = 42 }));
            }
            Assert.That(native.Calls, Is.Empty);
            Assert.That(replacement.Calls, Is.Empty);
        }

        [Test]
        public void ConnectedNodeAndPlateSelectionPropagatesNativeFailuresWithoutRetry()
        {
            var failure = new COMException("Selection failed.", unchecked((int)0x80004005));
            var native = new Native { OnCall = () => throw failure };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.View.SelectEntitiesConnectedToNode(EntityType.Beam, new Node { Id = 31 })), Is.SameAs(failure));
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.View.SelectEntitiesConnectedToPlate(EntityType.Solid, new Plate { Id = 42 })), Is.SameAs(failure));
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectEntitiesConnectedToNode", "SelectEntitiesConnectedToPlate" }));
        }

        [TestCase(EntityType.Beam, 1)]
        [TestCase(EntityType.Plate, 2)]
        [TestCase(EntityType.Solid, 3)]
        public void SendsTheNativeConnectedSelectionCodeAndSolidNumber(EntityType entityType, int code)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                new OSViewAdapter(wrapper).SelectEntitiesConnectedToSolid(entityType: entityType, solidId: int.MaxValue);

            Assert.That(native.ConnectedSelectionTypes, Is.EqualTo(new[] { code }));
            Assert.That(native.ConnectedSelectionSolids, Is.EqualTo(new[] { int.MaxValue }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectEntitiesConnectedToSolid" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [TestCase(AnnotationType.AxialDiagram, DiagramValueDisplayMode.EndValues, true, 0, 1)]
        [TestCase(AnnotationType.TorsionDiagram, DiagramValueDisplayMode.MaxAbsoluteValues, false, 1, 2)]
        [TestCase(AnnotationType.MomentDiagram, DiagramValueDisplayMode.MidSpanValues, true, 2, 3)]
        [TestCase(AnnotationType.ShearDiagram, DiagramValueDisplayMode.EndValues, false, 3, 1)]
        [TestCase(AnnotationType.StressDiagram, DiagramValueDisplayMode.MaxAbsoluteValues, true, 4, 2)]
        [TestCase(AnnotationType.DisplacementDiagram, DiagramValueDisplayMode.MidSpanValues, false, 5, 3)]
        public void PassesTheDiagramPlacementAndBooleanRefreshFlag(AnnotationType annotationType,
            DiagramValueDisplayMode displayMode, bool refreshView, int diagram, int placement)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.SetBeamAnnotationMode(annotationType: annotationType, displayMode: displayMode, refreshView: refreshView);

            Assert.That(native.BeamAnnotations, Is.EqualTo(new[] { (diagram, placement, refreshView) }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetBeamAnnotationMode" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void RejectsInvalidSolidAndBeamAnnotationArgumentsBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                foreach (EntityType type in new[] { EntityType.Node, EntityType.Surface, EntityType.PhysicalMember, (EntityType)99 })
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SelectEntitiesConnectedToSolid(type, 73)).ParamName, Is.EqualTo("entityType"));
                foreach (int id in new[] { 0, -1 })
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SelectEntitiesConnectedToSolid(EntityType.Solid, id)).ParamName, Is.EqualTo("solidId"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SetBeamAnnotationMode((AnnotationType)6, DiagramValueDisplayMode.EndValues, true)).ParamName,
                    Is.EqualTo("annotationType"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SetBeamAnnotationMode(AnnotationType.MomentDiagram, (DiagramValueDisplayMode)0, false)).ParamName,
                    Is.EqualTo("displayMode"));
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void SolidSelectionAndBeamAnnotationRejectAReplacedView()
        {
            var original = new Native();
            var replacement = new Native();
            var root = new Root { View = original };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var captured = wrapper.View;
                root.View = replacement;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => captured.SelectEntitiesConnectedToSolid(EntityType.Plate, 73));
                Assert.Throws<InvalidOperationException>(() =>
                    captured.SetBeamAnnotationMode(AnnotationType.MomentDiagram, DiagramValueDisplayMode.EndValues, true));
            }
            Assert.That(original.Calls, Is.Empty);
            Assert.That(replacement.Calls, Is.Empty);
        }

        [Test]
        public void SolidSelectionAndBeamAnnotationPropagateNativeFailuresWithoutRetry()
        {
            var failure = new COMException("View request failed.");
            var native = new Native { OnCall = () => throw failure };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.View.SelectEntitiesConnectedToSolid(EntityType.Plate, 73)), Is.SameAs(failure));
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.View.SetBeamAnnotationMode(AnnotationType.MomentDiagram, DiagramValueDisplayMode.EndValues, true)),
                    Is.SameAs(failure));
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectEntitiesConnectedToSolid", "SetBeamAnnotationMode" }));
        }

        [TestCase(NodeAnnotationType.XDisplacement, true, 1)]
        [TestCase(NodeAnnotationType.YDisplacement, false, 2)]
        [TestCase(NodeAnnotationType.ZDisplacement, true, 3)]
        [TestCase(NodeAnnotationType.ResultantDisplacement, false, 4)]
        public void RequestsTheNodeDisplacementAnnotation(NodeAnnotationType annotationType, bool refresh, int code)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.SetNodeAnnotationMode(nodeAnnotationType: annotationType, refresh: refresh);

            Assert.That(native.Calls, Is.EqualTo(new[] { "SetNodeAnnotationMode" }));
            Assert.That(native.NodeAnnotations, Is.EqualTo(new[] { (code, refresh) }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [TestCase(ReactionAnnotationType.XReaction, true, 1)]
        [TestCase(ReactionAnnotationType.YReaction, false, 2)]
        [TestCase(ReactionAnnotationType.ZReaction, true, 3)]
        [TestCase(ReactionAnnotationType.XRotation, false, 4)]
        [TestCase(ReactionAnnotationType.YRotation, true, 5)]
        [TestCase(ReactionAnnotationType.ZRotation, false, 6)]
        [TestCase(ReactionAnnotationType.ReactionValueOnly, true, 7)]
        public void RequestsTheSupportReactionAnnotation(ReactionAnnotationType annotationType, bool refresh, int code)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                new OSViewAdapter(wrapper).SetReactionAnnotationMode(reactionAnnotationType: annotationType, refresh: refresh);

            Assert.That(native.Calls, Is.EqualTo(new[] { "SetReactionAnnotationMode" }));
            Assert.That(native.ReactionAnnotations, Is.EqualTo(new[] { (code, refresh) }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void RejectsUndefinedNodeAndReactionModesBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                foreach (int code in new[] { -1, 0, 5 })
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        wrapper.View.SetNodeAnnotationMode((NodeAnnotationType)code, true)).ParamName,
                        Is.EqualTo("nodeAnnotationType"));

                foreach (int code in new[] { -1, 0, 8 })
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        wrapper.View.SetReactionAnnotationMode((ReactionAnnotationType)code, false)).ParamName,
                        Is.EqualTo("reactionAnnotationType"));
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void NodeAndReactionAnnotationsRejectAReplacedView()
        {
            var original = new Native();
            var replacement = new Native();
            var root = new Root { View = original };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var captured = wrapper.View;
                root.View = replacement;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() =>
                    captured.SetNodeAnnotationMode(NodeAnnotationType.XDisplacement, true));
                Assert.Throws<InvalidOperationException>(() =>
                    captured.SetReactionAnnotationMode(ReactionAnnotationType.XReaction, false));
            }
            Assert.That(original.Calls, Is.Empty);
            Assert.That(replacement.Calls, Is.Empty);
        }

        [Test]
        public void NodeAndReactionAnnotationsPropagateNativeFailuresWithoutRetry()
        {
            var failure = new COMException("Annotation request failed.");
            var native = new Native { OnCall = () => throw failure };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.View.SetNodeAnnotationMode(NodeAnnotationType.XDisplacement, true)), Is.SameAs(failure));
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.View.SetReactionAnnotationMode(ReactionAnnotationType.XReaction, false)), Is.SameAs(failure));
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetNodeAnnotationMode", "SetReactionAnnotationMode" }));
        }

        [TestCase(24, 18, 21, 30)]
        [TestCase(25, 18, 21, 30)]
        [TestCase(26, 17, 20, 29)]
        public void TranslatesVersionedDiagramModesAndPreservesTheFlags(int version, int pipingCode, int plateCode, int deckCode)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native, Major = version }))
            {
                var view = new OSViewAdapter(wrapper);
                view.SetDiagramMode(DiagramType.FillPlatesAndSolids, showLabel: true, refreshView: false);
                view.SetDiagramMode(DiagramType.HidePiping, showLabel: false, refreshView: true);
                view.SetDiagramMode(DiagramType.PlateStress, showLabel: true, refreshView: true);
                view.SetDiagramMode(DiagramType.DeckVehicles, showLabel: false, refreshView: false);
            }

            Assert.That(native.DiagramModes, Is.EqualTo(new[]
            {
                (15, true, false), (pipingCode, false, true), (plateCode, true, true), (deckCode, false, false)
            }));
            Assert.That(native.Calls, Is.All.EqualTo("SetDiagramMode"));
            Assert.That(native.Threads, Is.All.EqualTo(Thread.CurrentThread.ManagedThreadId));
        }

        [TestCase(0)]
        [TestCase(27)]
        public void UsesSharedDiagramCodesAndRejectsVersionedCodesOnUnrecognizedReleases(int version)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native, Major = version }))
            {
                wrapper.View.SetDiagramMode(DiagramType.Displacement, showLabel: true, refreshView: false);
                Assert.Throws<NotSupportedException>(() =>
                    wrapper.View.SetDiagramMode(DiagramType.HidePiping, showLabel: true, refreshView: false));
            }

            Assert.That(native.DiagramModes, Is.EqualTo(new[] { (1, true, false) }));
        }

        [Test]
        public void RejectsUndefinedDiagramTypesBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                foreach (int code in new[] { -1, 17, 31 })
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        wrapper.View.SetDiagramMode((DiagramType)code, false, false)).ParamName, Is.EqualTo("diagramType"));
            }

            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void RejectsDiagramRequestsOnAReplacedView()
        {
            var original = new Native();
            var replacement = new Native();
            var root = new Root { View = original, Major = 25 };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var captured = wrapper.View;
                root.View = replacement;
                root.Major = 26;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => captured.SetDiagramMode(DiagramType.HidePiping, true, true));
                wrapper.View.SetDiagramMode(DiagramType.HidePiping, true, true);
            }

            Assert.That(original.Calls, Is.Empty);
            Assert.That(replacement.DiagramModes, Is.EqualTo(new[] { (17, true, true) }));
        }

        [Test]
        public void PropagatesDiagramModeFailureWithoutRetry()
        {
            var failure = new COMException("Diagram mode could not be changed.");
            var native = new Native { OnCall = () => throw failure };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.View.SetDiagramMode(DiagramType.Displacement, true, true)), Is.SameAs(failure));

            Assert.That(native.Calls, Is.EqualTo(new[] { "SetDiagramMode" }));
        }

        [TestCase(UtilizationRatioType.None, ColorMode.BasicColored, false, 0)]
        [TestCase(UtilizationRatioType.ActualRatio, ColorMode.DetailedColored, true, 1)]
        [TestCase(UtilizationRatioType.NormalizedRatio, ColorMode.BasicColored, true, -2)]
        [TestCase(UtilizationRatioType.NormalizedRatio, ColorMode.DetailedColored, false, -1)]
        [TestCase(UtilizationRatioType.ActualRatio, ColorMode.BasicColored, false, -100)]
        [TestCase(UtilizationRatioType.ActualRatio, ColorMode.DetailedColored, false, -8040)]
        public void SetsDesignResultsWithInt32FlagsAndPreservesStatus(UtilizationRatioType ratio,
            ColorMode color, bool showValues, int status)
        {
            var native = new Native { DesignResultStatus = (short)status };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.SetDesignResults(urType: ratio, colorMode: color, showValues: showValues),
                    Is.EqualTo(status));

            Assert.That(native.DesignResults, Is.EqualTo(new[] { ((int)ratio, (int)color, showValues ? 1 : 0) }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetDesignResults" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [TestCase(LabelType.NodeNumber, true, 0)]
        [TestCase(LabelType.PlateElementOrientation, false, 14)]
        [TestCase(LabelType.DiagramInfo, true, 21)]
        public void SetsTheRequestedLabelCodeAndBooleanVisibility(LabelType type, bool visible, int code)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                new OSViewAdapter(wrapper).SetLabel(labelType: type, showLabel: visible);

            Assert.That(native.Labels, Is.EqualTo(new[] { (code, visible) }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetLabel" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void RejectsInvalidDesignDisplayAndLabelCodesBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SetDesignResults((UtilizationRatioType)(-1), ColorMode.BasicColored, false)).ParamName, Is.EqualTo("urType"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SetDesignResults(UtilizationRatioType.ActualRatio, (ColorMode)2, true)).ParamName, Is.EqualTo("colorMode"));
                foreach (int code in new[] { -1, 22 })
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SetLabel((LabelType)code, false)).ParamName, Is.EqualTo("labelType"));
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [TestCase(true)]
        [TestCase("1")]
        [TestCase(long.MaxValue)]
        public void RejectsMalformedDesignDisplayStatusWithoutRetry(object reply)
        {
            var native = new Native { DesignResultStatus = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() =>
                    wrapper.View.SetDesignResults(UtilizationRatioType.NormalizedRatio, ColorMode.DetailedColored, true));

            Assert.That(native.Calls, Is.EqualTo(new[] { "SetDesignResults" }));
        }

        [Test]
        public void DesignAndLabelRequestsRequireTheCapturedView()
        {
            var native = new Native();
            var replacement = new Native();
            var root = new Root { View = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var view = wrapper.View;
                root.View = replacement;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() =>
                    view.SetDesignResults(UtilizationRatioType.None, ColorMode.BasicColored, false));
                Assert.Throws<InvalidOperationException>(() => view.SetLabel(LabelType.DiagramInfo, true));
            }
            Assert.That(native.Calls, Is.Empty);
            Assert.That(replacement.Calls, Is.Empty);
        }

        [Test]
        public void DesignAndLabelRequestsPropagateNativeFailuresWithoutRetry()
        {
            var error = new COMException("View display request failed.");
            var native = new Native { OnCall = () => throw error };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                Assert.That(Assert.Throws<COMException>(() =>
                    view.SetDesignResults(UtilizationRatioType.None, ColorMode.BasicColored, false)), Is.SameAs(error));
                Assert.That(Assert.Throws<COMException>(() => view.SetLabel(LabelType.DiagramInfo, true)), Is.SameAs(error));
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetDesignResults", "SetLabel" }));
        }

        [Test]
        public void MatchesTheSectionAndScaleContractInTheInstalledFixture() =>
            PackageVerification.ViewFoundationFixture.VerifySectionViewAndScaleCount();

        [TestCase(Plane.XY, 0)]
        [TestCase(Plane.YZ, 1)]
        [TestCase(Plane.XZ, 2)]
        public void ClipsAlongTheRequestedPlaneAndPreservesEqualSignedLimits(Plane plane, int code)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                new OSViewAdapter(wrapper).SetSectionView(plane: plane, minValue: -4.25, maxValue: -4.25);

            Assert.That(native.Sections, Is.EqualTo(new[] { (code, -4.25, -4.25) }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetSectionView" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void RejectsUndefinedPlanesAndInvalidSectionBoundsBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SetSectionView((Plane)3, 0.0, 1.0)).ParamName, Is.EqualTo("plane"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    view.SetSectionView(Plane.YZ, 1.0, 0.0)).ParamName, Is.EqualTo("maxValue"));
                foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
                {
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SetSectionView(Plane.XY, invalid, 1.0)).ParamName, Is.EqualTo("minValue"));
                    Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                        view.SetSectionView(Plane.XY, 0.0, invalid)).ParamName, Is.EqualTo("maxValue"));
                }
            }
            Assert.That(native.Calls, Is.Empty);
        }

        [TestCase(1)]
        [TestCase(0)]
        [TestCase(-100)]
        public void PreservesNativeCountsAndFailureValues(int result)
        {
            var native = new Native { ScaleCountResult = result };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(wrapper.View.GetScaleCount(), Is.EqualTo(result));

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetScaleCount" }));
        }

        [TestCase(true)]
        [TestCase("14")]
        [TestCase(14.0)]
        [TestCase((long)int.MaxValue + 1)]
        public void RejectsMalformedScaleCountsWithoutRetry(object reply)
        {
            var native = new Native { ScaleCountResult = reply };
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.Throws<InvalidOperationException>(() => wrapper.View.GetScaleCount());

            Assert.That(native.Calls, Is.EqualTo(new[] { "GetScaleCount" }));
        }

        [Test]
        public void SectionAndScaleRequestsUseTheCapturedViewAndPropagateNativeFailures()
        {
            var error = new COMException("View request failed.");
            var native = new Native { OnCall = () => throw error };
            var replacement = new Native();
            var root = new Root { View = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var view = wrapper.View;
                Assert.That(Assert.Throws<COMException>(() => view.SetSectionView(Plane.XZ, 0.0, 1.0)), Is.SameAs(error));
                Assert.That(Assert.Throws<COMException>(() => view.GetScaleCount()), Is.SameAs(error));
                root.View = replacement;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => view.SetSectionView(Plane.XZ, 0.0, 1.0));
                Assert.Throws<InvalidOperationException>(() => view.GetScaleCount());
            }
            Assert.That(native.Calls, Is.EqualTo(new[] { "SetSectionView", "GetScaleCount" }));
            Assert.That(replacement.Calls, Is.Empty);
        }

        [TestCase(MissingAttribute.Property, 1)]
        [TestCase(MissingAttribute.ElasticModulus, 2)]
        [TestCase(MissingAttribute.MaterialDensity, 3)]
        [TestCase(MissingAttribute.ThermalExpansionCoefficient, 4)]
        [TestCase(MissingAttribute.PoissonRatio, 5)]
        public void SelectsByTheDocumentedMissingAttributeCode(MissingAttribute attribute, int nativeCode)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                wrapper.View.SelectByMissingAttribute(missingAttribute: attribute);

            Assert.That(native.MissingAttributeCodes, Is.EqualTo(new[] { nativeCode }));
            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectByMissingAttribute" }));
            Assert.That(native.Threads, Is.EqualTo(new[] { Thread.CurrentThread.ManagedThreadId }));
        }

        [Test]
        public void RejectsUnknownMissingAttributesBeforeDispatch()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.SelectByMissingAttribute((MissingAttribute)0)).ParamName,
                    Is.EqualTo("missingAttribute"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.SelectByMissingAttribute((MissingAttribute)6)).ParamName,
                    Is.EqualTo("missingAttribute"));
            }

            Assert.That(native.Calls, Is.Empty);
        }

        [Test]
        public void PropagatesMissingAttributeSelectionFailureWithoutRetry()
        {
            var native = new Native();
            var failure = new COMException("Native attribute selection failed.");
            native.OnCall = () => throw failure;
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
                Assert.That(Assert.Throws<COMException>(() => wrapper.View.SelectByMissingAttribute(MissingAttribute.Property)), Is.SameAs(failure));

            Assert.That(native.Calls, Is.EqualTo(new[] { "SelectByMissingAttribute" }));
        }

        [TestCaseSource(nameof(Names))]
        public void OrientationHasMatchingCompleteComparativeXmlAndNamedReturnType(string name)
        {
            var methods = typeof(IOSView).GetMethods().Where(m => m.ReturnType == typeof(ViewOperationResult)).ToArray();
            Assert.That(methods.Select(m => m.Name), Is.EquivalentTo(Names));
            Assert.That(methods.Single(m => m.Name == name).ReturnType, Is.EqualTo(typeof(ViewOperationResult)));
            var parameters = methods.Single(m => m.Name == name).GetParameters();
            if (IsAngular(name))
            {
                Assert.That(parameters.Length, Is.EqualTo(1));
                Assert.That(parameters[0].ParameterType, Is.EqualTo(typeof(double)));
                Assert.That(parameters[0].Name, Is.EqualTo(name == "RotateUp" ? "angleDegrees" : "angle"));
                Assert.That(parameters[0].ParameterType.IsByRef, Is.False);
            }
            else if (name == "ShowMember" || name == "HideMember")
            {
                Assert.That(parameters.Length, Is.EqualTo(1));
                Assert.That(parameters[0].ParameterType, Is.EqualTo(typeof(Beam)));
                Assert.That(parameters[0].Name, Is.EqualTo("beam"));
                Assert.That(parameters[0].ParameterType.IsByRef, Is.False);
                Assert.That(parameters[0].IsOptional, Is.False);
            }
            else if (name == "ShowMembers" || name == "HideMembers")
            {
                Assert.That(parameters.Length, Is.EqualTo(1));
                Assert.That(parameters[0].ParameterType, Is.EqualTo(typeof(IEnumerable<Beam>)));
                Assert.That(parameters[0].Name, Is.EqualTo("beams"));
                Assert.That(parameters[0].IsOptional, Is.False);
            }
            else if (name == "HidePlate" || name == "HideSolid" || name == "HideSurface")
            {
                Assert.That(parameters.Length, Is.EqualTo(1));
                Assert.That(parameters[0].ParameterType, Is.EqualTo(name == "HidePlate" ? typeof(Plate) : typeof(int)));
                Assert.That(parameters[0].Name, Is.EqualTo(name == "HidePlate" ? "plate" : name == "HideSolid" ? "solidId" : "surfaceId"));
                Assert.That(parameters[0].IsOptional || parameters[0].ParameterType.IsByRef, Is.False);
            }
            else
                Assert.That(parameters, Is.Empty);
            var xml = XDocument.Load(Path.ChangeExtension(typeof(IOSView).Assembly.Location, ".xml"));
            string suffix = IsAngular(name) ? "(System.Double)" : (name == "ShowMember" || name == "HideMember") ? "(StaadPro.Interop.Entities.Beam)" : (name == "ShowMembers" || name == "HideMembers") ? "(System.Collections.Generic.IEnumerable{StaadPro.Interop.Entities.Beam})" : name == "HidePlate" ? "(StaadPro.Interop.Entities.Plate)" : (name == "HideSolid" || name == "HideSurface") ? "(System.Int32)" : string.Empty;
            var contract = xml.Descendants("member").Single(m => (string)m.Attribute("name") == "M:" + typeof(IOSView).FullName + "." + name + suffix);
            var adapter = xml.Descendants("member").Single(m => (string)m.Attribute("name") == "M:" + typeof(OSViewAdapter).FullName + "." + name + suffix);
            Assert.That(contract.Elements().Select(x => x.ToString()), Is.EqualTo(adapter.Elements().Select(x => x.ToString())));
            foreach (string tag in new[] { "summary", "returns", "remarks", "example" })
                Assert.That(contract.Element(tag)?.Value, Is.Not.Null.And.Not.Empty);
            Assert.That(contract.Element("remarks").Value, Does.Contain("Unlike").Or.Contain("unlike"));
            Assert.That(contract.Descendants("exception").Count(), Is.EqualTo(IsAngular(name) ? 4 : (name == "ShowMember" || name == "HideMember") ? 5 : (name == "ShowMembers" || name == "HideMembers") ? 6 : name == "HidePlate" ? 5 : (name == "HideSolid" || name == "HideSurface") ? 4 : 3));
            Assert.That(contract.Descendants().Attributes("cref").Any(a => a.Value.StartsWith("!:")), Is.False);
            Assert.That(contract.Descendants("code").Single().Value, Does.Contain("view." + name + "(" + (IsAngular(name) ? (name == "RotateUp" ? "angleDegrees" : "angle") : (name == "ShowMember" || name == "HideMember") ? "beam" : (name == "ShowMembers" || name == "HideMembers") ? "beams" : name == "HidePlate" ? "plate" : name == "HideSolid" ? "solidId" : name == "HideSurface" ? "surfaceId" : "") + ")"));
            Assert.That(contract.Elements("param").Select(p => (string)p.Attribute("name")),
                Is.EqualTo(IsAngular(name) ? new[] { name == "RotateUp" ? "angleDegrees" : "angle" } : (name == "ShowMember" || name == "HideMember") ? new[] { "beam" } : (name == "ShowMembers" || name == "HideMembers") ? new[] { "beams" } : name == "HidePlate" ? new[] { "plate" } : name == "HideSolid" ? new[] { "solidId" } : name == "HideSurface" ? new[] { "surfaceId" } : new string[0]));
            if (IsAngular(name))
                Assert.That(contract.Element("param").Value, Does.Contain("degrees").And.Contain("negative").And.Contain("Zero"));
        }

        [TestCase(0.0)]
        [TestCase(15.25)]
        [TestCase(-15.25)]
        [TestCase(360.0)]
        [TestCase(-720.0)]
        [TestCase(double.Epsilon)]
        [TestCase(double.MaxValue)]
        [TestCase(double.MinValue)]
        public void RotationPreservesFiniteSignedDegreesWithoutNormalization(double angleDegrees)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var adapter = (OSViewAdapter)wrapper.View;
                var result = adapter.RotateUp(angleDegrees);
                Assert.That(native.Calls, Is.EqualTo(new[] { "RotateUp" }));
                Assert.That(native.RotationAngles.Single(), Is.EqualTo(angleDegrees));
                Assert.That(BitConverter.DoubleToInt64Bits(native.RotationAngles.Single()),
                    Is.EqualTo(BitConverter.DoubleToInt64Bits(angleDegrees)));
                Assert.That(result.Status, Is.EqualTo(ViewOperationStatus.InvokedWithoutAcknowledgement));
            }
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void RotationRejectsNonfiniteDegreesBeforeNativeDispatch(double angleDegrees)
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                var error = Assert.Throws<ArgumentOutOfRangeException>(() => wrapper.View.RotateUp(angleDegrees));
                Assert.That(error.ParamName, Is.EqualTo("angleDegrees"));
                Assert.That(native.Calls, Is.Empty);
                Assert.That(native.RotationAngles, Is.Empty);
            }
        }

        [Test]
        public void RepeatedRotationsRemainSeparateRequestsAndPreserveNegativeZero()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { View = native }))
            {
                double negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
                foreach (double angle in new[] { 15.0, -15.0, negativeZero })
                    wrapper.View.RotateUp(angle);

                Assert.That(native.Calls, Is.EqualTo(new[] { "RotateUp", "RotateUp", "RotateUp" }));
                Assert.That(native.RotationAngles, Is.EqualTo(new[] { 15.0, -15.0, negativeZero }));
                Assert.That(BitConverter.DoubleToInt64Bits(native.RotationAngles[2]), Is.EqualTo(long.MinValue));
            }
        }

        [Test]
        public void NullViewBindingsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new OSViewAdapter(null));
            using (var wrapper = new OpenStaadWrapper(new Root()))
                Assert.Throws<ArgumentNullException>(() => new OSViewAdapter(wrapper));
        }
    }
}
