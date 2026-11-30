using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Models.Output;
using StaadPro.Interop.Services.Interop;
using static StaadPro.Interop.Services.Output.OutputQueryReader;

namespace StaadPro.Interop.Services.Output
{
    internal sealed class PlateCutLineReader
    {
        private const string NativeMethod = "GetResultantForceAlongLineForPlateList";
        private const int MaxPlateOccurrences = 100_000;
        private const int ComponentCount = 6;
        private const double CoordinateTolerance = 1e-9;
        private readonly OutputQueryReader queries;

        internal PlateCutLineReader(OutputQueryReader queries)
        {
            this.queries = queries;
        }

        internal PlateCutLineResult Read(IEnumerable<Plate> plateList, int loadCaseId,
            Point3D startPoint, Point3D endPoint, bool transformForceToGlobal)
        {
            if (plateList == null)
                throw new ArgumentNullException(nameof(plateList));
            Positive(loadCaseId, nameof(loadCaseId));
            ValidatePoint(startPoint, nameof(startPoint));
            ValidatePoint(endPoint, nameof(endPoint));
            if (AreCoincident(startPoint, endPoint))
                throw new ArgumentException("Cut-line endpoints must be more than 1e-9 base length units apart.", nameof(endPoint));

            List<int> plateIds = CapturePlateIds(plateList);
            return queries.WithBinding(output =>
                ReadNative((object)output, plateIds, loadCaseId, startPoint, endPoint, transformForceToGlobal));
        }

        private static List<int> CapturePlateIds(IEnumerable<Plate> plateList)
        {
            var ids = new List<int>();
            var seen = new HashSet<int>();
            int occurrences = 0;
            foreach (Plate plate in plateList)
            {
                if (++occurrences > MaxPlateOccurrences)
                    throw new ArgumentException("At most 100,000 plate occurrences are supported.", nameof(plateList));
                if (plate == null)
                    continue;

                int id = plate.Id;
                if (id <= 0)
                    throw new ArgumentException("Every non-null plate must have a positive ID.", nameof(plateList));
                if (seen.Add(id))
                    ids.Add(id);
            }
            if (ids.Count == 0)
                throw new ArgumentException("Supply at least one non-null plate.", nameof(plateList));
            return ids;
        }

        private static PlateCutLineResult ReadNative(object output, List<int> plateIds, int loadCaseId,
            Point3D startPoint, Point3D endPoint, bool transformForceToGlobal)
        {
            object plates = plateIds.ToArray();
            object cases = new[] { loadCaseId };
            object start = new[] { startPoint.X, startPoint.Y, startPoint.Z };
            object end = new[] { endPoint.X, endPoint.Y, endPoint.Z };
            var initial = new double[1, ComponentCount];
            for (int i = 0; i < ComponentCount; i++)
                initial[0, i] = double.NaN;
            object buffer = initial;
            const int defaultSurfaceAxisNode = -1;
            object status = ((dynamic)output).GetResultantForceAlongLineForPlateList(ref plates, plateIds.Count,
                ref cases, ref start, ref end, transformForceToGlobal ? 1 : 0,
                defaultSurfaceAxisNode, defaultSurfaceAxisNode, defaultSurfaceAxisNode, ref buffer);

            bool success = ReadFlag(status, NativeMethod);
            bool? flag = status is bool boolean ? boolean : (bool?)null;
            int? code = flag.HasValue ? (int?)null : NativeValues.ReadInt32(status, NativeMethod + " status");
            var components = success ? new ForceComponents(ReadComponents(buffer)) : null;
            return new PlateCutLineResult(plateIds, loadCaseId, startPoint, endPoint, transformForceToGlobal,
                flag, code, components);
        }

        private static double[] ReadComponents(object buffer)
        {
            if (buffer is Array matrix && matrix.Rank == 2 && matrix.GetType().GetElementType() == typeof(double) &&
                matrix.GetLength(0) == 1 && matrix.GetLength(1) == ComponentCount)
            {
                var values = new double[ComponentCount];
                int row = matrix.GetLowerBound(0);
                int column = matrix.GetLowerBound(1);
                for (int i = 0; i < values.Length; i++)
                    values[i] = ReadNumber(matrix.GetValue(row, column + i), NativeMethod);
                return values;
            }
            return ReadArrayValues(buffer, ComponentCount, NativeMethod);
        }

        private static void ValidatePoint(Point3D point, string parameter)
        {
            if (!IsFinite(point.X) || !IsFinite(point.Y) || !IsFinite(point.Z))
                throw new ArgumentException("Cut-line coordinates must be finite.", parameter);
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private static bool AreCoincident(Point3D start, Point3D end)
        {
            double x = Math.Abs(end.X - start.X);
            double y = Math.Abs(end.Y - start.Y);
            double z = Math.Abs(end.Z - start.Z);
            if (Math.Max(x, Math.Max(y, z)) > CoordinateTolerance)
                return false;
            return Math.Sqrt(x * x + y * y + z * z) <= CoordinateTolerance;
        }
    }
}
