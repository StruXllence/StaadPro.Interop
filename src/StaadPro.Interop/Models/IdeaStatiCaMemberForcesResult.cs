using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using StaadPro.Interop.Enums;

namespace StaadPro.Interop.Models
{
    /// <summary>Identifies the end of an IDEA StatiCa Connection member.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum IdeaConnectionEnd
    {
        /// <summary>The member's beginning.</summary>
        Begin = 0,

        /// <summary>The member's end.</summary>
        End = 1
    }

    /// <summary>Identifies the convention used to display or export IDEA StatiCa forces.</summary>
    public enum IdeaStatiCaExcelForceSystem
    {
        /// <summary>Internal forces according to the structural-model convention.</summary>
        StructuralInternalForces = 0,

        /// <summary>Applied load effects according to the Connection convention.</summary>
        ConnectionLoadEffects = 1
    }

    /// <summary>Identifies which analytical actions an IDEA StatiCa row represents.</summary>
    public enum IdeaStatiCaJointForceContributionKind
    {
        /// <summary>Actions from one analytical member end.</summary>
        MemberEnd = 0,

        /// <summary>Member end and allocated corner actions from the connected-plate selection.</summary>
        MemberEndWithSharedEdgePlates = 1,

        /// <summary>Plate actions assigned to a nearby member.</summary>
        PlateTransferredToProximityMember = 2,

        /// <summary>Plate actions expressed directly at the global joint.</summary>
        PlateOnlyGlobal = 3
    }

    /// <summary>Represents six IDEA member-local force resultants in kN and kN-m.</summary>
    /// <remarks>The containing result identifies whether the components are internal forces or Connection load effects.</remarks>
    public sealed class IdeaStatiCaInternalForces
    {
        /// <summary>Initializes all components to zero.</summary>
        public IdeaStatiCaInternalForces() { }

        /// <summary>Creates a component record for a single convention and member end.</summary>
        /// <param name="n">Axial force in kN.</param>
        /// <param name="vy">Local Y shear force in kN.</param>
        /// <param name="vz">Local Z shear force in kN.</param>
        /// <param name="mx">Local X torsional moment in kN-m.</param>
        /// <param name="my">Local Y bending moment in kN-m.</param>
        /// <param name="mz">Local Z bending moment in kN-m.</param>
        public IdeaStatiCaInternalForces(double n, double vy, double vz, double mx, double my, double mz)
        {
            N = n;
            Vy = vy;
            Vz = vz;
            Mx = mx;
            My = my;
            Mz = mz;
        }

        /// <summary>Gets or sets the axial force in kN.</summary>
        public double N { get; set; }
        /// <summary>Gets or sets the local Y shear force in kN.</summary>
        public double Vy { get; set; }
        /// <summary>Gets or sets the local Z shear force in kN.</summary>
        public double Vz { get; set; }
        /// <summary>Gets or sets the local X torsional moment in kN-m.</summary>
        public double Mx { get; set; }
        /// <summary>Gets or sets the local Y bending moment in kN-m.</summary>
        public double My { get; set; }
        /// <summary>Gets or sets the local Z bending moment in kN-m.</summary>
        public double Mz { get; set; }
    }

    /// <summary>Describes one plate-corner action assigned to an analytical member.</summary>
    public sealed class IdeaStatiCaPlateForceContribution
    {
        /// <summary>Gets or sets the analytical plate number.</summary>
        public int PlateId { get; set; }
        /// <summary>Gets or sets the analytical member number receiving the action.</summary>
        public int AssignedMemberId { get; set; }
        /// <summary>Gets or sets the fraction of the reported plate action assigned to the member.</summary>
        public double AllocationFactor { get; set; }
        /// <summary>Gets or sets the original global plate-corner action at the joint in STAAD units.</summary>
        public Forces RawGlobalActionsAtJoint { get; set; }
        /// <summary>Gets or sets the allocated global action at the joint in STAAD units.</summary>
        public Forces AllocatedGlobalActionsAtJoint { get; set; }
        /// <summary>Gets or sets the allocated action in STAAD member-local axes at the joint.</summary>
        public Forces AllocatedMemberLocalActionsAtJoint { get; set; }
        /// <summary>Gets the basis and reference point of the source action.</summary>
        public string SourceCoordinateSystem => "STAAD global XYZ at joint";
        /// <summary>Gets the basis and reference point of the local allocated action.</summary>
        public string TargetCoordinateSystem => "STAAD member local XYZ at joint";
    }

    /// <summary>Contains the member-end action, joint transfer and IDEA conversion for a single analyzed STAAD load case.</summary>
    /// <remarks>Returned rows and force records are detached and editable. STAAD components retain their
    /// base units. IDEA components use kN and kN-m. Check the reported basis and end conventions against the intended connection mapping.</remarks>
    public sealed class IdeaStatiCaMemberForcesResult
    {
        /// <summary>Creates an empty record with empty plate contribution lists.</summary>
        public IdeaStatiCaMemberForcesResult()
        {
            ConnectedPlateIds = Array.Empty<int>();
            PlateContributions = Array.Empty<IdeaStatiCaPlateForceContribution>();
        }

        /// <summary>Gets or sets the native analytical incidence joint number.</summary>
        public int JointId { get; set; }
        /// <summary>Gets or sets the native analyzed load case number.</summary>
        public int LoadCaseId { get; set; }
        /// <summary>Gets or sets the case title or the fallback LC label.</summary>
        public string LoadCaseName { get; set; }
        /// <summary>Gets or sets the native analytical member number.</summary>
        public int MemberId { get; set; }
        /// <summary>Gets or sets the default M label or an application-supplied IDEA member name.</summary>
        public string IdeaMemberName { get; set; }
        /// <summary>Gets or sets the STAAD incidence end used for extraction and sign conversion.</summary>
        public MemberEnd MemberEnd { get; set; }
        /// <summary>Gets or sets the analytical origin of the row's actions.</summary>
        public IdeaStatiCaJointForceContributionKind ContributionKind { get; set; }
        /// <summary>Gets or sets the description of how actions were assigned.</summary>
        public string AllocationReason { get; set; }
        /// <summary>Gets or sets an optional, explicit display label for the IDEA load position.</summary>
        public string PositionOverride { get; set; }
        /// <summary>Gets whether the row is associated with a positive member ID.</summary>
        public bool HasPhysicalMember => MemberId > 0 && ContributionKind != IdeaStatiCaJointForceContributionKind.PlateOnlyGlobal;

        /// <summary>Gets or sets native member-local actions at the offset member face.</summary>
        public Forces StaadMemberEndActions { get; set; }
        /// <summary>Gets or sets direct native global actions at the offset member face.</summary>
        public Forces StaadMemberEndActionsGlobal { get; set; }
        /// <summary>Gets or sets the global actions reconstructed by rotating the native local action about the same face.</summary>
        public Forces StaadMemberEndActionsGlobalFromLocal { get; set; }
        /// <summary>Gets or sets reconstructed minus direct global actions at the face, in STAAD base units.</summary>
        public Forces MemberLocalToGlobalResidual { get; set; }
        /// <summary>Gets or sets global member actions at the joint after the offset moment transfer.</summary>
        public Forces StaadMemberEndActionsAtJointGlobal { get; set; }
        /// <summary>Gets or sets allocated global plate-corner actions at the joint.</summary>
        public Forces PlateCornerActionsAtJointGlobal { get; set; }
        /// <summary>Gets or sets the combined action in the STAAD member-local axes at the offset face.</summary>
        public Forces CombinedStaadMemberEndActions { get; set; }
        /// <summary>Gets or sets the combined global action acting at the offset member face.</summary>
        public Forces CombinedStaadMemberEndActionsAtMemberEndGlobal { get; set; }
        /// <summary>Gets or sets the combined global action acting at the joint.</summary>
        public Forces CombinedStaadMemberEndActionsGlobal { get; set; }
        /// <summary>Gets or sets the global joint action before any explicit equilibrium closure.</summary>
        public Forces RawCombinedStaadMemberEndActionsGlobal { get; set; }
        /// <summary>Gets or sets explicit global equilibrium closure applied at the joint.</summary>
        public Forces EquilibriumClosureActionsAtJointGlobal { get; set; }

        /// <summary>Gets or sets the unit local X basis vector in global XYZ.</summary>
        public Vector3D MemberLocalXInGlobal { get; set; }
        /// <summary>Gets or sets the unit local Y basis vector in global XYZ.</summary>
        public Vector3D MemberLocalYInGlobal { get; set; }
        /// <summary>Gets or sets the unit local Z basis vector in global XYZ.</summary>
        public Vector3D MemberLocalZInGlobal { get; set; }
        /// <summary>Gets or sets the observed member beta angle in degrees.</summary>
        public double MemberBetaAngle { get; set; }
        /// <summary>Gets or sets the global vector from the incidence joint to the selected member face in STAAD base length units.</summary>
        public Vector3D GlobalMemberEndOffset { get; set; }
        /// <summary>Gets or sets the STAAD base force unit label, kN or kip.</summary>
        public string SourceForceUnit { get; set; }
        /// <summary>Gets or sets the STAAD base length unit label, m or in.</summary>
        public string SourceLengthUnit { get; set; }
        /// <summary>Gets the basis and reference point used by the global joint action fields.</summary>
        public string GlobalCoordinateSystem => "STAAD global XYZ at joint";
        /// <summary>Gets the basis and reference point used by local actions transferred to the joint.</summary>
        public string LocalCoordinateSystem => "STAAD member local XYZ at joint";
        /// <summary>Gets or sets the converted structural internal forces in kN and kN-m.</summary>
        public IdeaStatiCaInternalForces InternalForces { get; set; }
        /// <summary>Gets or sets the Connection-convention load effects in kN and kN-m for the source incidence end.</summary>
        public IdeaStatiCaInternalForces ConnectionLoadEffects { get; set; }
        /// <summary>Gets or sets the action after inverse conversion minus the original member-local action, in kN and kN-m.</summary>
        public Forces IdeaExportRoundTripResidualMemberLocal { get; set; }
        /// <summary>Gets or sets the plate numbers contributing to the row. Empty for a member-end-only query.</summary>
        public IReadOnlyList<int> ConnectedPlateIds { get; set; }
        /// <summary>Gets or sets the audited plate contributions. Empty for a member-end-only query.</summary>
        public IReadOnlyList<IdeaStatiCaPlateForceContribution> PlateContributions { get; set; }

        /// <summary>Gets the remote cut boundary opposite the STAAD joint incidence end.</summary>
        public IdeaConnectionEnd IdeaLoadPosition => MemberEnd == Enums.MemberEnd.Start ? IdeaConnectionEnd.End : IdeaConnectionEnd.Begin;
        /// <summary>Gets the explicit position label if supplied, otherwise the remote cut boundary label.</summary>
        public string Position => string.IsNullOrWhiteSpace(PositionOverride) ? IdeaLoadPosition.ToString() : PositionOverride;

        /// <summary>Gets the stored action in the requested IDEA force convention.</summary>
        /// <param name="forceSystem">Selects structural internal forces or Connection load effects.</param>
        /// <returns>The editable force record in the selected convention.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The selected convention is undefined.</exception>
        public IdeaStatiCaInternalForces GetForces(IdeaStatiCaExcelForceSystem forceSystem)
        {
            switch (forceSystem)
            {
                case IdeaStatiCaExcelForceSystem.StructuralInternalForces: return InternalForces;
                case IdeaStatiCaExcelForceSystem.ConnectionLoadEffects: return ConnectionLoadEffects;
                default: throw new ArgumentOutOfRangeException(nameof(forceSystem));
            }
        }
    }
}
