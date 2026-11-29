using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Output;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public sealed class OSOutputPlateCornerTransformTaskTests
    {
        private static Plate CreatePlate() =>
            new Plate(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));

        private static PlateCornerForces CaptureSource(IOSOutput output, Plate plate) =>
            output.GetPlateCornerForces(new LoadCase(1, "Detached case", LoadCaseType.ReferenceLoad), plate, plate.B).Data;

        private static Task<OutputQueryResult<PlateCornerMemberForces>> StartTransform(
            IOSOutput output, bool realMember, PlateCornerForces source, Plate plate) =>
            realMember
                ? output.TransformPlateCornerForcesToMemberLocalAsync(plateCornerForces: source,
                    member: new Beam(18, plate.A, plate.B) { BetaAngle = 90 })
                : output.TransformPlateCornerForcesToMemberLocalAsync(plateCornerForces: source, otherMemberNode: plate.A);

        [TestCase(false)]
        [TestCase(true)]
        public void DetachedTransformCompletesWithOriginalPacketAndQualifiedFrameWithoutNativeDispatch(bool realMember)
        {
            var origin = new OutputPlateCornerFixture.Root();
            var target = new OutputPlateCornerFixture.Root();
            var plate = CreatePlate();
            PlateCornerForces source;
            using (var original = new OpenStaadWrapper(origin))
                source = CaptureSource(original.Output, plate);

            using (var wrapper = new OpenStaadWrapper(target))
            {
                var task = StartTransform(wrapper.Output, realMember, source, plate);
                Assert.That(task.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                plate.A.Y = 10;
                var result = task.GetAwaiter().GetResult();

                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.Success));
                Assert.That(result.ManagedOperation, Is.EqualTo("TransformPlateCornerForcesToMemberLocal"));
                Assert.That(result.EntityId, Is.EqualTo(17));
                Assert.That(result.CornerNodeId, Is.EqualTo(2));
                Assert.That(result.LoadCaseId, Is.EqualTo(1));
                Assert.That(result.LoadCaseType, Is.EqualTo(LoadCaseType.ReferenceLoad));
                Assert.That(result.NativeReturnCode, Is.Null);
                Assert.That(result.NativeBooleanReturn, Is.Null);
                Assert.That(result.Observations, Is.Empty);

                var data = result.Data;
                Assert.That(data.Source, Is.SameAs(source));
                Assert.That(data.Source.LoadCase.Title, Is.EqualTo("Detached case"));
                Assert.That(data.Key, Is.EqualTo(source.Key));
                Assert.That(data.ReferencePoint, Is.EqualTo(new Point3D(2, 0, 0)));
                Assert.That(data.MemberId, Is.EqualTo(realMember ? (int?)18 : null));
                Assert.That(data.MemberEnd, Is.EqualTo(realMember ? (MemberEnd?)MemberEnd.End : null));
                Assert.That(data.BetaAngleDegrees, Is.EqualTo(realMember ? 90d : 0d));
                Assert.That(data.XAxis, Is.EqualTo(realMember ? new Vector3D(1, 0, 0) : new Vector3D(-1, 0, 0)));
                var expectedForce = realMember ? new Vector3D(1.25, 3.25, -2.25) : new Vector3D(-1.25, 2.25, -3.25);
                var expectedMoment = realMember ? new Vector3D(4.25, 6.25, -5.25) : new Vector3D(-4.25, 5.25, -6.25);
                Assert.That((data.Components.ForceVector - expectedForce).Length, Is.LessThan(1e-12));
                Assert.That((data.Components.MomentVector - expectedMoment).Length, Is.LessThan(1e-12));
                AssertNoReads(target);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingPacketFaultsTheReturnedTask(bool realMember)
        {
            var root = new OutputPlateCornerFixture.Root();
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var task = StartTransform(wrapper.Output, realMember, null, CreatePlate());

                Assert.That(task.IsFaulted, Is.True);
                var exception = Assert.Throws<ArgumentNullException>(() => task.GetAwaiter().GetResult());
                Assert.That(exception.ParamName, Is.EqualTo("plateCornerForces"));
                AssertNoReads(root);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CoincidentDirectionOrMismatchedMemberEndFaultsWithoutFurtherReads(bool realMember)
        {
            var origin = new OutputPlateCornerFixture.Root();
            var target = new OutputPlateCornerFixture.Root();
            var plate = CreatePlate();
            using (var original = new OpenStaadWrapper(origin))
            using (var wrapper = new OpenStaadWrapper(target))
            {
                var source = CaptureSource(original.Output, plate);
                var task = realMember
                    ? wrapper.Output.TransformPlateCornerForcesToMemberLocalAsync(source,
                        new Beam(18, plate.A, new Node(2, 2, 0.01, 0)))
                    : wrapper.Output.TransformPlateCornerForcesToMemberLocalAsync(source, new Node(99, 2, 0, 0));

                Assert.That(task.IsFaulted, Is.True);
                Assert.Throws<ArgumentException>(() => task.GetAwaiter().GetResult());
                AssertNoReads(target);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReplacedOrDisposedOutputBindingFaultsWithoutNativeDispatch(bool realMember)
        {
            var root = new OutputPlateCornerFixture.Root();
            var oldNative = (OutputPlateCornerFixture.Native)root.Output;
            var plate = CreatePlate();
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var oldOutput = wrapper.Output;
                var source = CaptureSource(oldOutput, plate);
                root.Output = new OutputPlateCornerFixture.Native();
                wrapper.RefreshComObjects();

                var stale = StartTransform(oldOutput, realMember, source, plate);
                Assert.That(stale.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => stale.GetAwaiter().GetResult());

                var current = wrapper.Output;
                wrapper.Dispose();
                var disposed = StartTransform(current, realMember, source, plate);
                Assert.That(disposed.IsFaulted, Is.True);
                Assert.Throws<InvalidOperationException>(() => disposed.GetAwaiter().GetResult());

                Assert.That(oldNative.Calls, Has.Count.EqualTo(1));
                AssertNoReads(root);
            }
        }

        private static void AssertNoReads(OutputPlateCornerFixture.Root root)
        {
            Assert.That(((OutputPlateCornerFixture.Native)root.Output).Calls, Is.Empty);
            var geometry = (OutputPlateCornerFixture.Geometry)root.Geometry;
            Assert.That(geometry.IncidenceCalls, Is.Zero);
            Assert.That(geometry.CoordinateCalls, Is.Zero);
            Assert.That(((OutputPlateCornerFixture.Load)root.Load).Calls, Is.Empty);
        }
    }
}
