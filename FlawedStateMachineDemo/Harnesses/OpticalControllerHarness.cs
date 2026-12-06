namespace FlawedStateMachineDemo.Harnesses
{
    public sealed record ExecutionResult(bool Completed, string? Fault,
                                             byte? PixelValue, int CommandsExecuted);
    public sealed class OpticalControllerHarness
    {
        public ExecutionResult Execute(byte[] input)
        {
            return null;
        }
    }
}
