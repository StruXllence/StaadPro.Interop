namespace StaadPro.Interop.Enums.SteelDesignCommands
{
    /// <summary>Identifies the quantity described by a floating-point steel design operand.</summary>
    public enum SteelDesignUnitDimension
    {
        /// <summary>A value without physical units.</summary>
        Dimensionless,
        /// <summary>A length in the caller's specified input units.</summary>
        Length,
        /// <summary>A stress in the caller's specified input units.</summary>
        Stress,
        /// <summary>A force in the caller's specified input units.</summary>
        Force,
        /// <summary>A moment in the caller's specified input units.</summary>
        Moment,
        /// <summary>A quantity whose dimension has not been established.</summary>
        Unspecified
    }
}
