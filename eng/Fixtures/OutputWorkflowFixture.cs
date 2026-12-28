using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;
namespace PackageVerification
{
    // Managed automation fixture only. It qualifies dispatch and owned-data behavior, not live COM.
    public static class OutputWorkflowFixture
    {
        internal static void VerifyPlateCenterForcesTask()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { Output = native }))
            {
                var loadCase = new LoadCase(3, "Dead");
                var plate = new Plate { Id = 17 };
                var task = wrapper.Output.GetPlateCenterForcesAsync(loadCase, plate);
                if (task.Status != TaskStatus.RanToCompletion)
                    throw new InvalidOperationException("Installed plate-center task is not complete.");
                var result = task.GetAwaiter().GetResult();
                if (!result.IsSuccessful || result.EntityId != 17 || result.LoadCaseId != 3 ||
                    result.Data.Sqx != 1.25 || result.Data.Sxy != 5.25 ||
                    native.Calls.Count != 1 || native.Threads[0] != Thread.CurrentThread.ManagedThreadId)
                    throw new InvalidOperationException("Installed plate-center task returned a different observation.");

                native.Responses["GetAllPlateCenterForces"] = new Queue<object>(new object[] { false });
                native.WriteOutputs = false;
                var rejected = wrapper.Output.GetPlateCenterForcesAsync(loadCase, plate);
                if (rejected.Status != TaskStatus.RanToCompletion ||
                    rejected.GetAwaiter().GetResult().Status != OutputQueryStatus.NativeFailure)
                    throw new InvalidOperationException("Installed plate-center rejection must complete with NativeFailure.");
            }
        }

        internal static void VerifySinglePlateCenterTasks()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new Root { Output = native }))
            {
                var loadCase = new LoadCase(3, "Dead");
                var plate = new Plate { Id = 17 };
                var composite = wrapper.Output.GetPlateCenterResultsAsync(loadCase, plate);
                if (composite.Status != TaskStatus.RanToCompletion || !composite.Result.IsSuccessful ||
                    composite.Result.Observations.Count != 4 || composite.Result.Data.VonMises.Bottom != 2.25 ||
                    composite.Result.EntityId != 17 || composite.Result.LoadCaseId != 3 ||
                    native.Threads.Any(thread => thread != Thread.CurrentThread.ManagedThreadId))
                    throw new InvalidOperationException("Installed single-plate composite task changed data or apartment.");

                native.Calls.Clear();
                var surface = wrapper.Output.GetPlateCenterVonMisesAsync(loadCase, plate);
                if (surface.Status != TaskStatus.RanToCompletion || !surface.Result.IsSuccessful ||
                    surface.Result.Data.Top != 1.25 || surface.Result.Data.Bottom != 2.25 ||
                    !native.Calls.SequenceEqual(new[] { "GetPlateCenterVonMisesStresses" }))
                    throw new InvalidOperationException("Installed von Mises stress task changed surface order or dispatch.");

                native.Responses["GetPlateCenterVonMisesStresses"] = new Queue<object>(new object[] { 0 });
                var failed = wrapper.Output.GetPlateCenterVonMisesAsync(loadCase, plate);
                if (failed.Status != TaskStatus.RanToCompletion || failed.Result.Status != OutputQueryStatus.NativeFailure)
                    throw new InvalidOperationException("Installed von Mises stress rejection must complete with NativeFailure.");
            }
        }

        internal static void VerifyGoverningMember()
        {
            var native = new Native();
            native.Ratios[17] = 0.75;
            native.Ratios[18] = 1.125;
            var firstBeam = new Beam { Id = 17, UtilizationRatio = 0.5 };
            var criticalBeam = new Beam { Id = 18, UtilizationRatio = 0.25 };
            var firstMember = new Member { Beams = { firstBeam } };
            var criticalMember = new Member { Beams = { firstBeam, criticalBeam } };
            var tiedMember = new Member { Beams = { criticalBeam } };
            var result = new PhysicalMemberIdentificationResult
            {
                Members = { null, new Member(), firstMember, criticalMember, tiedMember }
            };
            using (var wrapper = new OpenStaadWrapper(new Root { Output = native }))
            {
                var output = wrapper.Output;
                if (!ReferenceEquals(output.GetGoverningMember(result, ratiosPopulated: true), firstMember) ||
                    native.Calls.Count != 0)
                    throw new InvalidOperationException("The cached ranking did not preserve order or made a native query.");

                native.Responses["GetMemberSteelDesignRatio"] = new Queue<object>(new object[] { true, false });
                bool rejected = false;
                try { output.GetGoverningMember(result); }
                catch (InvalidOperationException error) when (error.Message.Contains("analytical member"))
                { rejected = true; }
                if (!rejected || firstBeam.UtilizationRatio != 0.5 || criticalBeam.UtilizationRatio != 0.25)
                    throw new InvalidOperationException("An unavailable result did not leave all supplied ratio caches intact.");

                native.Responses.Clear();
                native.Calls.Clear();
                if (!ReferenceEquals(output.GetGoverningMember(result), criticalMember) ||
                    native.Calls.Count != 2 || native.Calls.Any(call => call != "GetMemberSteelDesignRatio") ||
                    firstBeam.UtilizationRatio != 0.75 || criticalBeam.UtilizationRatio != 1.125)
                    throw new InvalidOperationException("The native ranking did not preserve shared members, updated ratios or tie order.");
            }
        }

        public sealed class Root
        {
            public object Output { get; set; } = new Native();
            public object Geometry { get; set; } = new Geometry();
            public object Property { get; set; } = new Property();
            public object Load { get; set; } = new Load();
            public int Major = 26;
            public object GetApplicationVersion(ref object major, ref object update, ref object revision, ref object build)
            {
                major = Major;
                update = 0;
                revision = 0;
                build = 340;
                return Major + ".0.0.340";
            }
        }
        public sealed class Native : OutputAdvancedFixture.Native
        {
            private void Fill(ref object values, string role)
            {
                if (!(values is double[] a) || a.Any(x => !double.IsNaN(x)))
                    throw new InvalidOperationException("Expected unwritten double buffer.");
                if (!WriteOutputs)
                    return;
                if (ReplaceArray != null)
                {
                    values = ReplaceArray(role, a);
                    return;
                }
                for (int i = 0; i < a.Length; i++)
                    a[i] = i + 1.25;
                Arrays[role] = a;
            }
            public Dictionary<int, double> Ratios { get; } = new Dictionary<int, double>();
            public object GetMemberSteelDesignRatio(int member, ref object ratio)
            {
                var r = R(nameof(GetMemberSteelDesignRatio), true, member);
                if (WriteOutputs)
                    ratio = S("ratio", Ratios.TryGetValue(member, out double value) ? value : 0.75);
                return r;
            }
            public object GetMemberEndForces(int member, int end, int loadCase, ref object values, int axes)
            {
                var r = R(nameof(GetMemberEndForces), true, member, end, loadCase, axes);
                Fill(ref values, "endForces");
                return r;
            }
            public object GetSupportReactions(int node, int loadCase, ref object values)
            {
                var r = R(nameof(GetSupportReactions), true, node, loadCase);
                Fill(ref values, "reactions");
                return r;
            }
            public object GetPlateStressAtPoint(int plate, int loadCase, ref object point, ref object facing, ref object values)
            {
                var response = R(nameof(GetPlateStressAtPoint), true, plate, loadCase, point, facing);
                Fill(ref values, "platePointStress");
                return response;
            }
            public object GetStaticCheckResult(int loadCase, ref object loads, ref object reactions)
            {
                var r = R(nameof(GetStaticCheckResult), true, loadCase);
                Fill(ref loads, "loads");
                Fill(ref reactions, "reactions");
                return r;
            }
            public object GetAllPlateCenterForces(int plate, int loadCase, ref object values)
            {
                var r = R(nameof(GetAllPlateCenterForces), true, plate, loadCase);
                Fill(ref values, "plateForces");
                return r;
            }
            public object GetAllPlateCenterMoments(int plate, int loadCase, ref object values)
            {
                var r = R(nameof(GetAllPlateCenterMoments), true, plate, loadCase);
                Fill(ref values, "plateMoments");
                return r;
            }
            public object GetPlateCenterVonMisesStresses(int plate, int loadCase, ref object top, ref object bottom)
            {
                var r = R(nameof(GetPlateCenterVonMisesStresses), true, plate, loadCase);
                if (WriteOutputs)
                {
                    top = S("top", 1.25);
                    bottom = S("bottom", 2.25);
                }
                return r;
            }
            public object GetPlateCenterNormalPrincipalStresses(int plate, int loadCase, ref object a, ref object b, ref object c, ref object d)
            {
                var r = R(nameof(GetPlateCenterNormalPrincipalStresses), true, plate, loadCase);
                if (WriteOutputs)
                {
                    a = 1.25;
                    b = 2.25;
                    c = 3.25;
                    d = 4.25;
                }
                return r;
            }
        }
        public sealed class Property
        {
            public object Status = 0;
            public double X = 0, Y = 2, Z = 0;
            public int Calls;
            public Action OnCall;
            public object GetMemberGlobalOffSet(int id, int end, ref object x, ref object y, ref object z)
            {
                Calls++;
                OnCall?.Invoke();
                x = X;
                y = Y;
                z = Z;
                return Status;
            }
        }
        public sealed class Geometry
        {
            public object Status = 0;
            public bool WriteOutputs = true, WriteCoordinates = true;
            public int Calls;
            public Action OnCall;
            public object GetMemberIncidence(int id, ref object start, ref object end)
            {
                Calls++;
                OnCall?.Invoke();
                if (WriteOutputs)
                {
                    start = 1;
                    end = 2;
                }
                return Status;
            }
            public void GetNodeCoordinates(int id, ref object x, ref object y, ref object z)
            {
                Calls++;
                OnCall?.Invoke();
                if (WriteOutputs && WriteCoordinates)
                {
                    x = id == 1 ? 0.0 : 2.0;
                    y = 0.0;
                    z = 0.0;
                }
            }
        }
        public sealed class Load
        {
            public int Calls;
            public Action OnCall;
            public object GetPrimaryLoadCaseCount()
            {
                Calls++;
                OnCall?.Invoke();
                return 1;
            }
            public object GetPrimaryLoadCaseNumbers(ref object values)
            {
                Calls++;
                ((int[])values)[0] = 1;
                return true;
            }
            public object GetLoadCaseTitle(int id)
            {
                Calls++;
                return "Dead";
            }
            public object GetLoadType(int id)
            {
                Calls++;
                return 0;
            }
            public object GetLoadCombinationCaseCount()
            {
                Calls++;
                return 0;
            }
        }
    }
}
