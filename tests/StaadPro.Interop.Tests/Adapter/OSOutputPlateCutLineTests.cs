using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media.Media3D;
using NUnit.Framework;
using PackageVerification;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Tests.Adapter
{
    [TestFixture, Apartment(ApartmentState.STA)]
    public sealed class OSOutputPlateCutLineTests
    {
        private static readonly Point3D Start = new Point3D(0, 2, 0);
        private static readonly Point3D End = new Point3D(3, 2, 4);
        private static readonly double[] Components = { 1, -2, 3, -4, 5, -6 };
        private static Plate PlateWithId(int id) => new Plate { Id = id };

        [TestCase(false)]
        [TestCase(true)]
        public void QueryCapturesOneRequestAndPreservesGlobalFlagAndComponentOrder(bool global)
        {
            var native = new OutputPlateCutLineFixture.Native();
            var root = new OutputPlateCornerFixture.Root { Output = native };
            var first = PlateWithId(18);
            var second = PlateWithId(17);
            int enumerations = 0;
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var result = wrapper.Output.QueryPlateCutLineResultant(Plates(), 23, Start, End, global);
                first.Id = 100;
                native.Plates[1] = 99;
                Assert.That(enumerations, Is.EqualTo(1));
                Assert.That(native.Calls, Is.EqualTo(1));
                Assert.That(native.CallingThread, Is.EqualTo(Thread.CurrentThread.ManagedThreadId));
                Assert.That(native.Cases, Is.EqualTo(new[] { 23 }));
                Assert.That(native.Start, Is.EqualTo(new[] { 0d, 2d, 0d }));
                Assert.That(native.End, Is.EqualTo(new[] { 3d, 2d, 4d }));
                Assert.That(native.GlobalFlag, Is.EqualTo(global ? 1 : 0));
                Assert.That(result.PlateIds, Is.EqualTo(new[] { 18, 17 }));
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.That(result.StartPoint, Is.EqualTo(Start));
                Assert.That(result.EndPoint, Is.EqualTo(End));
                Assert.That(result.UsesGlobalAxes, Is.EqualTo(global));
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.Success));
                Assert.That(result.NativeBooleanReturn, Is.True);
                Assert.That(result.NativeReturnCode, Is.Null);
                Assert.That(result.Components.ForceVector, Is.EqualTo(new Vector3D(1, -2, 3)));
                Assert.That(result.Components.MomentVector, Is.EqualTo(new Vector3D(-4, 5, -6)));
                var geometry = (OutputPlateCornerFixture.Geometry)root.Geometry;
                Assert.That(geometry.IncidenceCalls + geometry.CoordinateCalls, Is.Zero);
                Assert.That(((OutputPlateCornerFixture.Load)root.Load).Calls, Is.Empty);
            }

            IEnumerable<Plate> Plates()
            {
                enumerations++;
                yield return first;
                yield return null;
                yield return second;
                yield return PlateWithId(first.Id);
            }
        }

        [TestCase(1, 1)]
        [TestCase(2, -1)]
        public void CopiesNonZeroBasedArraysForBothResultForms(int rank, int code)
        {
            Array buffer = rank == 1
                ? Array.CreateInstance(typeof(double), new[] { 6 }, new[] { -3 })
                : Array.CreateInstance(typeof(double), new[] { 1, 6 }, new[] { 3, -3 });
            for (int i = 0; i < Components.Length; i++)
            {
                if (rank == 1) buffer.SetValue(Components[i], i - 3);
                else buffer.SetValue(Components[i], 3, i - 3);
            }
            var native = new OutputPlateCutLineFixture.Native { Status = code, ReplaceBuffer = true, Replacement = buffer };
            using (var wrapper = new OpenStaadWrapper(new OutputPlateCornerFixture.Root { Output = native }))
            {
                Plate[] plates = { PlateWithId(17) };
                var snapshot = wrapper.Output.QueryPlateCutLineResultant(plates, 1, Start, End, true);
                var forces = wrapper.Output.GetResultantForceAlongLineForPlateList(plates, 1, Start, End, true);
                if (rank == 1) buffer.SetValue(100d, -3);
                else buffer.SetValue(100d, 3, -3);
                Assert.That(snapshot.NativeReturnCode, Is.EqualTo(code));
                Assert.That(snapshot.NativeBooleanReturn, Is.Null);
                Assert.That(new[] { forces.Fx, forces.Fy, forces.Fz, forces.Mx, forces.My, forces.Mz }, Is.EqualTo(Components));
                forces.Fx = -100;
                Assert.That(snapshot.Components.Fx, Is.EqualTo(1));
                Assert.That(native.Calls, Is.EqualTo(2));
            }
        }

        [TestCase(false)]
        [TestCase(0)]
        public void NativeRejectionPreservesRequestAndOmitsComponents(object status)
        {
            var native = new OutputPlateCutLineFixture.Native { Status = status, ReplaceBuffer = true, Replacement = "ignored" };
            using (var wrapper = new OpenStaadWrapper(new OutputPlateCornerFixture.Root { Output = native }))
            {
                Plate[] plates = { PlateWithId(17) };
                var result = wrapper.Output.QueryPlateCutLineResultant(plates, 23, Start, End, false);
                Assert.That(result.IsSuccessful, Is.False);
                Assert.That(result.Status, Is.EqualTo(OutputQueryStatus.NativeFailure));
                Assert.That(result.NativeBooleanReturn, Is.EqualTo(status is bool ? (bool?)false : null));
                Assert.That(result.NativeReturnCode, Is.EqualTo(status is int ? (int?)0 : null));
                Assert.That(result.Components, Is.Null);
                Assert.That(result.PlateIds, Is.EqualTo(new[] { 17 }));
                Assert.That(result.LoadCaseId, Is.EqualTo(23));
                Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Output.GetResultantForceAlongLineForPlateList(plates, 23, Start, End, false));
                Assert.That(native.Calls, Is.EqualTo(2));
            }
        }

        [TestCase(null)]
        [TestCase("true")]
        [TestCase(2)]
        public void RejectsUnsupportedAcknowledgements(object status)
        {
            var native = new OutputPlateCutLineFixture.Native { Status = status };
            using (var wrapper = new OpenStaadWrapper(new OutputPlateCornerFixture.Root { Output = native }))
                Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Output.QueryPlateCutLineResultant(new[] { PlateWithId(17) }, 1, Start, End, false));
        }

        [Test]
        public void RejectsUnwrittenAndMalformedSuccessfulBuffers()
        {
            var native = new OutputPlateCutLineFixture.Native { WriteCount = 5 };
            using (var wrapper = new OpenStaadWrapper(new OutputPlateCornerFixture.Root { Output = native }))
            {
                Plate[] plates = { PlateWithId(17) };
                void Read() => wrapper.Output.QueryPlateCutLineResultant(plates, 1, Start, End, false);
                Assert.Throws<InvalidOperationException>(Read);
                native.ReplaceBuffer = true;
                foreach (object invalid in new object[]
                {
                    new double[6, 1], new double[2, 6], new float[6], new double[5],
                    new[] { 0d, 0d, 0d, 0d, 0d, double.PositiveInfinity }, null
                })
                {
                    native.Replacement = invalid;
                    Assert.Throws<InvalidOperationException>(Read);
                }
            }
        }

        [Test]
        public void ValidatesArgumentsAndBoundsEnumerationBeforeDispatch()
        {
            var native = new OutputPlateCutLineFixture.Native();
            using (var wrapper = new OpenStaadWrapper(new OutputPlateCornerFixture.Root { Output = native }))
            {
                var output = wrapper.Output;
                var plate = PlateWithId(17);
                var plates = new[] { plate };
                Assert.That(Assert.Throws<ArgumentNullException>(() =>
                    output.QueryPlateCutLineResultant(null, 1, Start, End, true)).ParamName, Is.EqualTo("plateList"));
                Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() =>
                    output.QueryPlateCutLineResultant(plates, 0, Start, End, true)).ParamName, Is.EqualTo("loadCaseId"));
                Assert.Throws<ArgumentException>(() => output.QueryPlateCutLineResultant(new Plate[] { null }, 1, Start, End, true));
                Assert.Throws<ArgumentException>(() =>
                    output.QueryPlateCutLineResultant(new[] { plate, PlateWithId(0) }, 1, Start, End, true));
                Assert.Throws<ArgumentException>(() => output.QueryPlateCutLineResultant(plates, 1, Start, Start, true));
                Assert.Throws<ArgumentException>(() =>
                    output.QueryPlateCutLineResultant(plates, 1, Start, new Point3D(5e-10, 2, 0), true));
                Assert.That(Assert.Throws<ArgumentException>(() =>
                    output.QueryPlateCutLineResultant(plates, 1, new Point3D(double.NaN, 0, 0), End, true)).ParamName,
                    Is.EqualTo("startPoint"));
                Assert.Throws<ArgumentException>(() =>
                    output.QueryPlateCutLineResultant(Enumerable.Repeat(plate, 100_001), 1, Start, End, true));
                Assert.That(native.Calls, Is.Zero);
            }
        }

        [Test]
        public void TransportFailurePropagatesFromBothResultForms()
        {
            var failure = new COMException("Native communication failed.", unchecked((int)0x800706BA));
            var native = new OutputPlateCutLineFixture.Native { Callback = () => throw failure };
            using (var wrapper = new OpenStaadWrapper(new OutputPlateCornerFixture.Root { Output = native }))
            {
                var plates = new[] { PlateWithId(17) };
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.Output.QueryPlateCutLineResultant(plates, 1, Start, End, true)), Is.SameAs(failure));
                Assert.That(Assert.Throws<COMException>(() =>
                    wrapper.Output.GetResultantForceAlongLineForPlateList(plates, 1, Start, End, true)), Is.SameAs(failure));
                Assert.That(native.Calls, Is.EqualTo(2));
            }
        }

        [Test]
        public void ReplacedAndDisposedBindingsRejectTheCall()
        {
            var native = new OutputPlateCutLineFixture.Native();
            var next = new OutputPlateCutLineFixture.Native();
            var root = new OutputPlateCornerFixture.Root { Output = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                var plates = new[] { PlateWithId(17) };
                var previous = wrapper.Output;
                root.Output = next;
                wrapper.RefreshComObjects();
                Assert.Throws<InvalidOperationException>(() => previous.QueryPlateCutLineResultant(plates, 1, Start, End, true));
                var current = wrapper.Output;
                wrapper.Dispose();
                Assert.Throws<InvalidOperationException>(() =>
                    current.GetResultantForceAlongLineForPlateList(plates, 1, Start, End, true));
                Assert.That(native.Calls + next.Calls, Is.Zero);
            }
        }

        [Test]
        public void QueryChecksTheOutputBindingAgainBeforeReturningNativeData()
        {
            var native = new OutputPlateCutLineFixture.Native();
            var root = new OutputPlateCornerFixture.Root { Output = native };
            using (var wrapper = new OpenStaadWrapper(root))
            {
                native.Callback = () =>
                {
                    root.Output = new OutputPlateCutLineFixture.Native();
                    wrapper.RefreshComObjects();
                };
                Assert.Throws<InvalidOperationException>(() =>
                    wrapper.Output.QueryPlateCutLineResultant(new[] { PlateWithId(17) }, 1, Start, End, true));
                Assert.That(native.Calls, Is.EqualTo(1));
            }
        }
    }
}
