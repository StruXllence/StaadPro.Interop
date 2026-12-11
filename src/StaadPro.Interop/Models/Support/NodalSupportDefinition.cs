namespace StaadPro.Interop.Models.Support
{
    /// <summary>Contains the native definition reference and restraint observation for one supported node.</summary>
    public sealed class NodalSupportDefinition
    {
        internal NodalSupportDefinition(int id, SupportInformation information)
        {
            Id = id;
            Information = information;
        }

        /// <summary>Gets the positive native support definition reference, which other nodes may share.</summary>
        public int Id { get; }

        /// <summary>Gets the node number, support type and six restraint observations in native support axes and units.</summary>
        public SupportInformation Information { get; }
    }
}
