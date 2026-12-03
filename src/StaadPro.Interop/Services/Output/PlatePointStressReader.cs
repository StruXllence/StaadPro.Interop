using System;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Models;
using StaadPro.Interop.Services.Interop;

namespace StaadPro.Interop.Services.Output
{
    internal static class PlatePointStressReader
    {
        internal static PlateStressResult Read(object output, int pId, int lcId, Node stressPoint, Node facingPoint)
        {
            if (pId <= 0)
                throw new ArgumentOutOfRangeException(nameof(pId));
            if (lcId <= 0)
                throw new ArgumentOutOfRangeException(nameof(lcId));

            object pointArgument = CapturePoint(stressPoint, nameof(stressPoint));
            object facingArgument = CapturePoint(facingPoint, nameof(facingPoint));
            var initial = new double[PlateStressResult.ComponentCount];
            for (int index = 0; index < initial.Length; index++)
                initial[index] = double.NaN;

            object buffer = initial;
            object status = ((dynamic)output).GetPlateStressAtPoint(pId, lcId, ref pointArgument, ref facingArgument, ref buffer);
            if (!NativeValues.ReadBoolean(status, "plate point stress success"))
                throw new InvalidOperationException("OpenSTAAD could not retrieve plate stress at the supplied point.");

            if (!(buffer is Array array) || array.Rank != 1 || array.Length != initial.Length ||
                array.GetType().GetElementType() != typeof(double))
                throw new InvalidOperationException("Successful plate point stress requires a one-dimensional array of exactly 32 Doubles.");

            int lowerBound = array.GetLowerBound(0);
            var values = new double[initial.Length];
            for (int index = 0; index < values.Length; index++)
            {
                double value = (double)array.GetValue(lowerBound + index);
                if (double.IsNaN(value) || double.IsInfinity(value))
                    throw new InvalidOperationException($"OpenSTAAD plate point stress component {index} is unwritten or nonfinite.");
                values[index] = value;
            }
            return new PlateStressResult(values);
        }

        private static double[] CapturePoint(Node node, string parameterName)
        {
            if (node == null)
                throw new ArgumentNullException(parameterName);

            var point = new[] { node.X, node.Y, node.Z };
            foreach (double coordinate in point)
                if (double.IsNaN(coordinate) || double.IsInfinity(coordinate))
                    throw new ArgumentException("Point coordinates must be finite.", parameterName);
            return point;
        }
    }
}
