using System;
using StaadPro.Interop.Interfaces;

namespace StaadPro.Interop.Models.Support
{
    /// <summary>Holds the ID of an existing OpenSTAAD support definition.</summary>
    /// <remarks>Constructing a reference performs no native call. Supply an ID from the current STAAD model.</remarks>
    public sealed class SupportReference : ISupport
    {
        /// <summary>Creates a reference to the specified support definition.</summary>
        /// <param name="id">Positive support definition ID in the model being edited.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="id"/> is nonpositive.</exception>
        public SupportReference(int id)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            Id = id;
        }

        /// <summary>Gets the positive definition ID passed to OpenSTAAD when assigning the support.</summary>
        public int Id { get; }
    }
}
