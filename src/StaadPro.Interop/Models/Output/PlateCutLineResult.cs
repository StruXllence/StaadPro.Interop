using System.Collections.Generic;
using System.Windows.Media.Media3D;
using StaadPro.Interop.Enums.Output;

namespace StaadPro.Interop.Models.Output
{
    /// <summary>Contains a captured plate cut-line request and its acknowledged native outcome.</summary>
    /// <remarks>The result owns its plate IDs and any force and moment components. Native rejection preserves the request and leaves the components null.</remarks>
    public sealed class PlateCutLineResult
    {
        internal PlateCutLineResult(List<int> plateIds, int loadCaseId, Point3D startPoint, Point3D endPoint,
            bool usesGlobalAxes, bool? nativeBooleanReturn, int? nativeReturnCode, ForceComponents components)
        {
            PlateIds = plateIds.AsReadOnly();
            LoadCaseId = loadCaseId;
            StartPoint = startPoint;
            EndPoint = endPoint;
            UsesGlobalAxes = usesGlobalAxes;
            NativeBooleanReturn = nativeBooleanReturn;
            NativeReturnCode = nativeReturnCode;
            Components = components;
        }

        /// <summary>Gets the distinct native plate IDs in the order of their first occurrence in the request.</summary>
        public IReadOnlyList<int> PlateIds { get; }

        /// <summary>Gets the single positive load-case or combination ID passed to OpenSTAAD.</summary>
        public int LoadCaseId { get; }

        /// <summary>Gets the supplied start point in global coordinates and native base length units.</summary>
        public Point3D StartPoint { get; }

        /// <summary>Gets the supplied end point in global coordinates and native base length units.</summary>
        public Point3D EndPoint { get; }

        /// <summary>Indicates whether the caller requested global XYZ axes. False requests native cut-line local axes.</summary>
        public bool UsesGlobalAxes { get; }

        /// <summary>Gets success when six finite components were read, or native failure when OpenSTAAD rejected the cut.</summary>
        public OutputQueryStatus Status => IsSuccessful ? OutputQueryStatus.Success : OutputQueryStatus.NativeFailure;

        /// <summary>Indicates whether OpenSTAAD acknowledged success and supplied a qualified resultant.</summary>
        public bool IsSuccessful => Components != null;

        /// <summary>Gets the original acknowledgement when supplied as a Boolean, or null for an integral acknowledgement.</summary>
        public bool? NativeBooleanReturn { get; }

        /// <summary>Gets the original integral acknowledgement, or null when the native acknowledgement is a Boolean.</summary>
        public int? NativeReturnCode { get; }

        /// <summary>Gets the copied force and moment components in the requested axes and native units, or null on native rejection.</summary>
        public ForceComponents Components { get; }
    }
}
