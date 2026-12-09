namespace StaadPro.Interop.Models.Support
{
    /// <summary>Identifies the intended analysis for a sliding-support model.</summary>
    public enum SlotAnalysisKind
    {
        /// <summary>First-order static analysis.</summary>
        FirstOrderStatic = 0,

        /// <summary>Static P-Delta analysis.</summary>
        PDeltaStatic = 1,

        /// <summary>Geometrically nonlinear static analysis.</summary>
        GeometricNonlinearStatic = 2,

        /// <summary>Direct static analysis.</summary>
        DirectStatic = 3,

        /// <summary>Static analysis of explicit moving-load positions.</summary>
        MovingLoadStatic = 4,

        /// <summary>Linear dynamic analysis.</summary>
        LinearDynamic = 5,

        /// <summary>Nonlinear dynamic analysis.</summary>
        NonlinearDynamic = 6,

        /// <summary>Eigenvalue buckling analysis.</summary>
        Buckling = 7
    }
}
