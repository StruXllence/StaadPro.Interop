namespace StaadPro.Interop.Enums
{
    /// <summary>Preserves the reviewed native FoundationSupportDirection codes and compatible main-project vocabulary.</summary>
    public enum FoundationSupportDirection
    {
        /// <summary>X direction.</summary>
        X = 0,
        /// <summary>Y direction.</summary>
        Y = 1,
        /// <summary>Z direction.</summary>
        Z = 2,
        /// <summary>X Only direction; distinct native foundation behavior.</summary>
        XOnly = 3,
        /// <summary>Y Only direction; distinct native foundation behavior.</summary>
        YOnly = 4,
        /// <summary>Z Only direction; distinct native foundation behavior.</summary>
        ZOnly = 5,
        /// <summary>All three global directions for a plate mat. The elastic mat and footing routes accept only values 0 through 5.</summary>
        AllDirections = 6
    }
}
