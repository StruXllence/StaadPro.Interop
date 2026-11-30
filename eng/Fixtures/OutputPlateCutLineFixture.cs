using System;
using System.Linq;
using System.Threading;
using System.Windows.Media.Media3D;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums.Output;
using StaadPro.Interop.Models;

namespace PackageVerification
{
    public static class OutputPlateCutLineFixture
    {
        public sealed class Native
        {
            public object Status = true;
            public bool ReplaceBuffer;
            public object Replacement;
            public int WriteCount = 6;
            public int Calls;
            public int CallingThread;
            public int GlobalFlag;
            public int[] Plates;
            public int[] Cases;
            public double[] Start;
            public double[] End;
            public Action Callback;

            public object GetResultantForceAlongLineForPlateList(ref object plates, int count, ref object cases,
                ref object start, ref object end, int globalFlag, int firstNode, int secondNode, int thirdNode, ref object results)
            {
                if (!(plates is int[] ids) || ids.Length != count || !(cases is int[] loadCases) || loadCases.Length != 1 ||
                    !(start is double[] from) || from.Length != 3 || !(end is double[] to) || to.Length != 3 ||
                    firstNode != -1 || secondNode != -1 || thirdNode != -1 ||
                    !(results is double[,] initial) || initial.GetLength(0) != 1 || initial.GetLength(1) != 6 ||
                    !initial.Cast<double>().All(double.IsNaN))
                    throw new InvalidOperationException("Unexpected cut-line inputs or unwritten result buffer.");

                Calls++;
                CallingThread = Thread.CurrentThread.ManagedThreadId;
                GlobalFlag = globalFlag;
                Plates = (int[])ids.Clone();
                Cases = (int[])loadCases.Clone();
                Start = (double[])from.Clone();
                End = (double[])to.Clone();
                Callback?.Invoke();
                if (ReplaceBuffer)
                    results = Replacement;
                else
                    for (int i = 0; i < WriteCount; i++)
                        initial[0, i] = (i + 1) * (i % 2 == 0 ? 1 : -1);
                return Status;
            }
        }

        internal static void Verify()
        {
            var native = new Native();
            using (var wrapper = new OpenStaadWrapper(new OutputPlateCornerFixture.Root { Output = native }))
            {
                var plates = new[] { new Plate { Id = 17 }, null, new Plate { Id = 18 }, new Plate { Id = 17 } };
                var start = new Point3D(0, 0, 0);
                var end = new Point3D(2, 0, 1);
                var observation = wrapper.Output.QueryPlateCutLineResultant(plates, 3, start, end, true);
                if (!observation.IsSuccessful || observation.NativeBooleanReturn != true ||
                    observation.Components.Fy != -2 || observation.Components.Mz != -6 ||
                    !observation.PlateIds.SequenceEqual(new[] { 17, 18 }) || !observation.UsesGlobalAxes ||
                    native.GlobalFlag != 1 || native.Cases[0] != 3)
                    throw new InvalidOperationException("Installed cut-line query changed.");

                var forces = wrapper.Output.GetResultantForceAlongLineForPlateList(plates, 3, start, end, false);
                if (forces.Fx != 1 || forces.Mx != -4 || native.GlobalFlag != 0 || native.Calls != 2 ||
                    native.CallingThread != Thread.CurrentThread.ManagedThreadId)
                    throw new InvalidOperationException("Installed required cut-line result changed.");

                var task = wrapper.Output.GetResultantForceAlongLineForPlateListAsync(plates, 3, start, end, true);
                if (task.Status != System.Threading.Tasks.TaskStatus.RanToCompletion ||
                    task.GetAwaiter().GetResult().Mz != -6 || native.GlobalFlag != 1 || native.Calls != 3 ||
                    native.CallingThread != Thread.CurrentThread.ManagedThreadId)
                    throw new InvalidOperationException("Installed cut-line task changed.");

                native.Status = 0;
                native.ReplaceBuffer = true;
                native.Replacement = "ignored after rejection";
                var rejected = wrapper.Output.QueryPlateCutLineResultant(plates, 3, start, end, true);
                if (rejected.Status != OutputQueryStatus.NativeFailure || rejected.Components != null || rejected.NativeReturnCode != 0)
                    throw new InvalidOperationException("Installed cut-line rejection changed.");

                var rejectedTask = wrapper.Output.GetResultantForceAlongLineForPlateListAsync(plates, 3, start, end, false);
                if (!rejectedTask.IsFaulted || !(rejectedTask.Exception?.InnerException is InvalidOperationException) ||
                    native.Calls != 5)
                    throw new InvalidOperationException("Installed cut-line rejection must fault the required-result task.");
            }
        }

    }
}
