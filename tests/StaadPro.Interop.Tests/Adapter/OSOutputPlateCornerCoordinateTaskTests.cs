using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Adapters.Models;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Output;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public sealed class OSOutputPlateCornerCoordinateTaskTests
    {
        private static Plate CreatePlate() =>
            new Plate(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));

        private static Task<OutputQueryResult<PlateCornerMemberForces>> Read(
            IOSOutput output, Plate plate, Node corner, Node direction) =>
            output.GetPlateCornerForcesInMemberLocalCoordinatesAsync(
                loadCase: new LoadCase(1, "Coordinates"), plate: plate,
                cornerNode: corner, otherMemberNode: direction);

        private static Task<OutputQueryResult<PlateCornerMemberForces>> Transform(
            IOSOutput output, PlateCornerForces source, Node direction)
        {
#pragma warning disable CS0618
            return output.TransformPlateCornerForcesToMemberLocalPlateResultAsync(
                plateCornerForces: source, otherMemberNode: direction);
#pragma warning restore CS0618
        }

        [Test]
        public void ReadHydratesTheCanonicalCornerAndProjectsOnceOnTheCallingApartment()
        {
            var root = new OutputPlateCornerFixture.Root();
            var geometry = (OutputPlateCornerFixture.Geometry)root.Geometry;
            var native = (OutputPlateCornerFixture.Native)root.Output;
            int caller = Thread.CurrentThread.ManagedThreadId;
            geometry.OnCall = () => Assert.That(Thread.CurrentThread.ManagedThreadId, Is.EqualTo(caller));
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var task = Read(wrapper.Output, new Plate { Id = 17 },
                    new Node(2, 99, 99, 99), new Node(1, 0, 0, 0));

                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.Success));
                Assert.That(result.ManagedOperation, Is.EqualTo("GetPlateCornerForcesInMemberLocalCoordinates"));
                Assert.That(result.NativeFunction, Is.EqualTo("GetPlateCornerForces"));
                Assert.That(result.NativeBooleanReturn, Is.True);

                var data = result.Data;
                Assert.That(data.Key, Is.EqualTo(new PlateCornerForcesKey(1, 17, 2, LoadCaseType.PrimaryLoad)));
                Assert.That(data.Source.LoadCase.Title, Is.EqualTo("Coordinates"));
                Assert.That(data.ReferencePoint, Is.EqualTo(new Point3D(2, 0, 0)));
                Assert.That(data.MemberId, Is.Null);
                Assert.That(data.MemberEnd, Is.Null);
                Assert.That(data.BetaAngleDegrees, Is.Zero);
                Assert.That(data.XAxis, Is.EqualTo(new Vector3D(-1, 0, 0)));
                Assert.That(data.Components.ForceVector, Is.EqualTo(new Vector3D(-1.25, 2.25, -3.25)));
                Assert.That(data.Components.MomentVector, Is.EqualTo(new Vector3D(-4.25, 5.25, -6.25)));
                Assert.That(data.Source.Components.ForceVector, Is.EqualTo(new Vector3D(1.25, 2.25, 3.25)));
                Assert.That(data.Source.Components.MomentVector, Is.EqualTo(new Vector3D(4.25, 5.25, 6.25)));
                Assert.That(geometry.IncidenceCalls, Is.EqualTo(1));
                Assert.That(geometry.CoordinateCalls, Is.EqualTo(4));
                Assert.That(native.Calls.Single(), Is.EqualTo(new object[] { 17, 2, 1 }));
                Assert.That(native.Threads.Single(), Is.EqualTo(caller));
                Assert.That(((OutputPlateCornerFixture.Load)root.Load).Calls, Is.Empty);
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void ReadPreservesAnOrdinaryNativeRejectionWithoutExposingData(object nativeStatus)
        {
            var root = new OutputPlateCornerFixture.Root();
            var native = (OutputPlateCornerFixture.Native)root.Output;
            native.Status = nativeStatus;
            native.ReplaceArray = _ => "Rejected output";
            var plate = CreatePlate();
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var task = Read(wrapper.Output, plate, plate.B, plate.A);

                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.That(result.NativeFunction, Is.EqualTo("GetPlateCornerForces"));
                Assert.That(result.NativeBooleanReturn, Is.EqualTo(nativeStatus is bool ? (bool?)false : null));
                Assert.That(result.NativeReturnCode, Is.EqualTo(nativeStatus is int ? (int?)0 : null));
                Assert.That(result.CornerNodeId, Is.EqualTo(2));
                Assert.Throws<InvalidOperationException>(() => { _ = result.Data; });
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void ReadPreservesNotFoundWhenIncidenceFailsBeforeTheForceCall()
        {
            var root = new OutputPlateCornerFixture.Root();
            var geometry = (OutputPlateCornerFixture.Geometry)root.Geometry;
            geometry.IncidenceStatus = -4001;
            var plate = CreatePlate();
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var task = Read(wrapper.Output, new Plate { Id = 17 }, plate.B, plate.A);

                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.NotFound));
                Assert.That(result.NativeFunction, Is.EqualTo("GetPlateIncidence"));
                Assert.That(result.NativeReturnCode, Is.EqualTo(-4001));
                Assert.That(geometry.IncidenceCalls, Is.EqualTo(1));
                Assert.That(geometry.CoordinateCalls, Is.Zero);
                Assert.That(((OutputPlateCornerFixture.Native)root.Output).Calls, Is.Empty);
            }
        }

        [Test]
        public void ReadFaultsWithTheOriginalNativeTransportException()
        {
            var root = new OutputPlateCornerFixture.Root();
            var native = (OutputPlateCornerFixture.Native)root.Output;
            var failure = new COMException("Force read failed.", unchecked((int)0x800706BA));
            native.OnCall = () => throw failure;
            var plate = CreatePlate();
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var task = Read(wrapper.Output, plate, plate.B, plate.A);

                Assert.That(task.IsFaulted, Is.True);
                Assert.That(Assert.Throws<COMException>(() => task.GetAwaiter().GetResult()), Is.SameAs(failure));
                Assert.That(native.Calls, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void ReadFaultsForACoincidentDirectionBeforeDispatch()
        {
            var root = new OutputPlateCornerFixture.Root();
            var plate = CreatePlate();
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var task = Read(wrapper.Output, plate, plate.B, new Node(99, 2, 0, 0));

                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<ArgumentException>(() => task.GetAwaiter().GetResult());
                AssertNoReads(root);
            }
        }

        [Test]
        public void CompatibilityTransformReusesTheGlobalSourceWithoutAnotherNativeRead()
        {
            var origin = new OutputPlateCornerFixture.Root();
            var target = new OutputPlateCornerFixture.Root();
            var plate = CreatePlate();
            PlateCornerMemberForces captured;
            using (var original = new OpenStaadWrapper(origin))
                captured = Read(original.Output, plate, plate.B, plate.A).GetAwaiter().GetResult().Data;

            using (var wrapper = new OpenStaadWrapper(target))
            {
                var task = Transform(wrapper.Output, captured.Source, plate.A);

                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                var result = task.GetAwaiter().GetResult();
                var preferred = wrapper.Output.TransformPlateCornerForcesToMemberLocalAsync(captured.Source, plate.A)
                    .GetAwaiter().GetResult();

                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.Success));
                Assert.That(result.ManagedOperation, Is.EqualTo(preferred.ManagedOperation));
                Assert.That(result.NativeBooleanReturn, Is.Null);
                Assert.That(result.NativeReturnCode, Is.Null);
                Assert.That(result.Observations, Is.Empty);
                Assert.That(result.Data.Source, Is.SameAs(captured.Source));
                Assert.That(result.Data.ReferencePoint, Is.EqualTo(captured.ReferencePoint));
                Assert.That(result.Data.Key, Is.EqualTo(captured.Key));
                Assert.That(result.Data.XAxis, Is.EqualTo(preferred.Data.XAxis));
                Assert.That(result.Data.Components.ForceVector, Is.EqualTo(captured.Components.ForceVector));
                Assert.That(result.Data.Components.MomentVector, Is.EqualTo(captured.Components.MomentVector));
                Assert.That(result.Data.Components.ForceVector, Is.EqualTo(preferred.Data.Components.ForceVector));
                Assert.That(result.Data.Components.MomentVector, Is.EqualTo(preferred.Data.Components.MomentVector));
                Assert.That(((OutputPlateCornerFixture.Native)origin.Output).Calls, Has.Count.EqualTo(1));
                AssertNoReads(target);
            }
        }

        [Test]
        public void CompatibilityTransformFaultsForAMissingPacket()
        {
            var root = new OutputPlateCornerFixture.Root();
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var task = Transform(wrapper.Output, null, CreatePlate().B);

                Assert.That(task.IsFaulted, Is.True);
                var error = Assert.Throws<ArgumentNullException>(() => task.GetAwaiter().GetResult());
                Assert.That(error.ParamName, Is.EqualTo("plateCornerForces"));
                AssertNoReads(root);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InvalidBindingFaultsTheTaskWithoutAnotherNativeRead(bool transform)
        {
            var root = new OutputPlateCornerFixture.Root();
            var initialNative = (OutputPlateCornerFixture.Native)root.Output;
            var plate = CreatePlate();
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var oldOutput = wrapper.Output;
                var source = oldOutput.GetPlateCornerForces(new LoadCase(1), plate, plate.B).Data;
                root.Output = new OutputPlateCornerFixture.Native();
                wrapper.RefreshComObjects();

                var stale = transform ? Transform(oldOutput, source, plate.A) : Read(oldOutput, plate, plate.B, plate.A);
                Assert.That(stale.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => stale.GetAwaiter().GetResult());

                var currentOutput = wrapper.Output;
                wrapper.Dispose();
                var disposed = transform ? Transform(currentOutput, source, plate.A) : Read(currentOutput, plate, plate.B, plate.A);
                Assert.That(disposed.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => disposed.GetAwaiter().GetResult());

                Assert.That(initialNative.Calls, Has.Count.EqualTo(1));
                AssertNoReads(root);
            }
        }

        [TestCase(typeof(IOSOutput))]
        [TestCase(typeof(OSOutputAdapter))]
        public void CompatibilityTransformRetainsAnObsoleteWarningOnBothPublicSurfaces(Type surface)
        {
            var method = surface.GetMethod("TransformPlateCornerForcesToMemberLocalPlateResultAsync",
                new[] { typeof(PlateCornerForces), typeof(Node) });
            Assert.That(method, Is.Not.Null);
            var obsolete = (ObsoleteAttribute)Attribute.GetCustomAttribute(method, typeof(ObsoleteAttribute));

            Assert.That(obsolete, Is.Not.Null);
            Assert.That(obsolete.IsError, Is.False);
            Assert.That(obsolete.Message, Does.Contain("TransformPlateCornerForcesToMemberLocalAsync"));
        }

        private static void AssertNoReads(OutputPlateCornerFixture.Root root)
        {
            var geometry = (OutputPlateCornerFixture.Geometry)root.Geometry;
            Assert.That(geometry.IncidenceCalls, Is.Zero);
            Assert.That(geometry.CoordinateCalls, Is.Zero);
            Assert.That(((OutputPlateCornerFixture.Native)root.Output).Calls, Is.Empty);
            Assert.That(((OutputPlateCornerFixture.Load)root.Load).Calls, Is.Empty);
        }
    }
}
