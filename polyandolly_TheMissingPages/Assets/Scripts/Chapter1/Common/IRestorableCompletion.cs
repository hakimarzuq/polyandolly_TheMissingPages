namespace Chapter1.Common
{
    /// <summary>
    /// Interface for puzzle components that can restore their completed state
    /// immediately when resuming from a later checkpoint (without animations or audio cues).
    /// </summary>
    public interface IRestorableCompletion
    {
        void RestoreCompletedState();
    }
}
