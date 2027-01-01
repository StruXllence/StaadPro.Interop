using System;
using System.Windows.Media.Media3D;
using StaadPro.Interop.Enums;
namespace StaadPro.Interop.Services.Output.Coordinates
{
    // Shared pure basis convention; no identity, COM call, native-orientation claim or unit conversion.
    internal sealed class MemberResultFrame
    {
        internal Vector3D X
        {
            get; private set;
        }
        internal Vector3D Y
        {
            get; private set;
        }
        internal Vector3D Z
        {
            get; private set;
        }
        internal double Beta
        {
            get; private set;
        }
        internal static void Finite(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException("A coordinate or derived component is nonfinite.");
        }
        internal static void Finite(Vector3D v)
        {
            Finite(v.X);
            Finite(v.Y);
            Finite(v.Z);
        }
        internal static void Finite(Point3D p)
        {
            Finite(p.X);
            Finite(p.Y);
            Finite(p.Z);
        }
        internal static MemberResultFrame Create(Point3D start, Point3D end, double beta, GlobalVerticalAxis verticalAxis = GlobalVerticalAxis.Y)
        {
            Finite(start);
            Finite(end);
            Finite(beta);
            var x = end - start;
            Finite(x);
            if (double.IsInfinity(x.Length) || x.Length <= 1e-9)
                throw new ArgumentException("A finite noncoincident member direction is required.");
            x.Normalize();
            var globalY = new Vector3D(0, 1, 0);
            var globalZ = new Vector3D(0, 0, 1);
            bool zUp = verticalAxis == GlobalVerticalAxis.Z;
            Vector3D up = zUp ? globalZ : globalY;
            bool verticalMember = Math.Abs(Vector3D.DotProduct(x, up)) >= 1 - 1e-9;
            Vector3D reference = verticalMember ? (zUp ? globalY : globalZ) : up;
            Vector3D projected = reference - Vector3D.DotProduct(reference, x) * x;
            projected.Normalize();
            bool referenceIsLocalY = zUp ? verticalMember : !verticalMember;
            Vector3D y = referenceIsLocalY ? projected : Vector3D.CrossProduct(projected, x);
            Vector3D z = referenceIsLocalY ? Vector3D.CrossProduct(x, projected) : projected;
            y.Normalize();
            z.Normalize();
            var rotation = Matrix3D.Identity;
            rotation.Rotate(new Quaternion(x, beta % 360));
            y = rotation.Transform(y);
            z = rotation.Transform(z);
            Finite(y);
            Finite(z);
            return new MemberResultFrame { X = x, Y = y, Z = z, Beta = beta };
        }
        internal Vector3D ToLocal(Vector3D vector)
        {
            Finite(vector);
            var result = new Vector3D(Vector3D.DotProduct(vector, X), Vector3D.DotProduct(vector, Y), Vector3D.DotProduct(vector, Z));
            Finite(result);
            return result;
        }
    }
}
