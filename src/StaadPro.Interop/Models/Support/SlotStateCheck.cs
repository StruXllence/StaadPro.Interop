namespace StaadPro.Interop.Models.Support
{
    /// <summary>Reports the admissibility of one supplied sliding-support result.</summary>
    public sealed class SlotStateCheck
    {
        internal SlotStateCheck(bool isAdmissible, SlotContactState suggestedState, string message)
        {
            IsAdmissible = isAdmissible;
            SuggestedState = suggestedState;
            Message = message;
        }

        /// <summary>Gets whether the supplied result satisfies the assumed state's conditions.</summary>
        public bool IsAdmissible { get; }

        /// <summary>Gets the state indicated by the check. Inspect the criterion when a rejected result retains its original state.</summary>
        public SlotContactState SuggestedState { get; }

        /// <summary>Gets the criterion used to explain the result.</summary>
        public string Message { get; }
    }
}
