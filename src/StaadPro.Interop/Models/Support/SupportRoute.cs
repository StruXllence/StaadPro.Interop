namespace StaadPro.Interop.Models.Support
{
    /// <summary>Identifies the workflow selected for a sliding support.</summary>
    public enum SupportRoute
    {
        /// <summary>Solve and verify candidate static contact states.</summary>
        StaticContactStates = 0,

        /// <summary>Use a multilinear spring for first-order static analysis.</summary>
        MultilinearStatic = 1,

        /// <summary>Screen the model under an assumed fixed contact state.</summary>
        FixedStateScreening = 2,

        /// <summary>Use a solver that models the required contact behavior directly.</summary>
        ContactSolver = 3
    }
}
