using System;
using StaadPro.Interop.Enums.SteelDesignCommands;

namespace StaadPro.Interop.Models.Commands
{
    /// <summary>Identifies an operand's position within its value family.</summary>
    public abstract class SteelDesignOperand
    {
        /// <summary>Captures the position within one operand family.</summary>
        /// <param name="slotIndex">The zero-based position within that family.</param>
        /// <exception cref="ArgumentOutOfRangeException">The slot index is negative.</exception>
        protected SteelDesignOperand(int slotIndex)
        {
            if (slotIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            SlotIndex = slotIndex;
        }

        /// <summary>Gets the zero-based operand position within its own family.</summary>
        public int SlotIndex { get; }
    }

    /// <summary>Holds a positional integer operand.</summary>
    public class SteelDesignIntegerOperand : SteelDesignOperand
    {
        /// <summary>Captures an integer operand.</summary>
        /// <param name="slotIndex">The zero-based slot among integer operands.</param>
        /// <param name="value">The literal integer supplied by the caller.</param>
        /// <exception cref="ArgumentOutOfRangeException">The slot index is negative.</exception>
        public SteelDesignIntegerOperand(int slotIndex, int value) : base(slotIndex) => Value = value;

        /// <summary>Gets the supplied integer.</summary>
        public int Value { get; }
    }

    /// <summary>Holds a positional floating-point operand and its input-unit context.</summary>
    public class SteelDesignFloatOperand : SteelDesignOperand
    {
        /// <summary>Captures a floating-point operand for later validation.</summary>
        /// <param name="slotIndex">The zero-based slot among floating-point operands.</param>
        /// <param name="value">The literal floating-point value. Validation requires a finite number.</param>
        /// <param name="unitDimension">The quantity represented by the value.</param>
        /// <param name="unitContext">Optional input-unit text for this operand. A request-level context can supply it for dimensional values.</param>
        /// <exception cref="ArgumentOutOfRangeException">The slot index is negative.</exception>
        public SteelDesignFloatOperand(int slotIndex, double value,
            SteelDesignUnitDimension unitDimension = SteelDesignUnitDimension.Dimensionless, string unitContext = null)
            : base(slotIndex)
        {
            Value = value;
            UnitDimension = unitDimension;
            UnitContext = unitContext;
        }

        /// <summary>Gets the literal value in the supplied input units.</summary>
        public double Value { get; }

        /// <summary>Gets the supplied unit dimension.</summary>
        public SteelDesignUnitDimension UnitDimension { get; }

        /// <summary>Gets the operand-specific input-unit context, if supplied.</summary>
        public string UnitContext { get; }
    }

    /// <summary>Holds a positional string operand.</summary>
    public sealed class SteelDesignStringOperand : SteelDesignOperand
    {
        /// <summary>Captures a string operand for later validation.</summary>
        /// <param name="slotIndex">The zero-based slot among string operands.</param>
        /// <param name="value">The literal string. Validation requires nonblank text without control characters.</param>
        /// <exception cref="ArgumentOutOfRangeException">The slot index is negative.</exception>
        public SteelDesignStringOperand(int slotIndex, string value) : base(slotIndex) => Value = value;

        /// <summary>Gets the original supplied text.</summary>
        public string Value { get; }
    }
}
