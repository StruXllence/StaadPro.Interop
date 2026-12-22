namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies the absent attribute that OpenSTAAD uses to select analytical entities.</summary>
    public enum MissingAttribute
    {
        /// <summary>Selects entities without an assigned property.</summary>
        Property = 1,

        /// <summary>Selects entities without a modulus of elasticity.</summary>
        ElasticModulus = 2,

        /// <summary>Selects entities without a material density.</summary>
        MaterialDensity = 3,

        /// <summary>Selects entities without a coefficient of thermal expansion.</summary>
        ThermalExpansionCoefficient = 4,

        /// <summary>Selects entities without a Poisson ratio.</summary>
        PoissonRatio = 5
    }
}
