namespace StaadPro.Interop.Interfaces
{
    /// <summary>Identifies a support definition for model assignment or creation.</summary>
    public interface ISupport
    {
        /// <summary>Gets the positive native ID of an existing or created definition, or zero for a pending creation request.</summary>
        int Id { get; }
    }
}
