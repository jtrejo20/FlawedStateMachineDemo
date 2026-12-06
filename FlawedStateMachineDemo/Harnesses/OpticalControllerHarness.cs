namespace FlawedStateMachineDemo.Harnesses
{
    public sealed record ExecutionResult(bool Completed, string? Fault,
                                             byte? PixelValue, int CommandsExecuted)
    {
        public static ExecutionResult Malformed(string message) =>
            new(
                Completed: false,
                Fault: message,
                PixelValue: null,
                CommandsExecuted: 0);

        public static ExecutionResult TargetFault(
            Exception exception,
            int commandsExecuted,
            byte? pixelValue) =>
            new(
                Completed: false,
                Fault: exception.Message,
                PixelValue: pixelValue,
                CommandsExecuted: commandsExecuted);

        public static ExecutionResult Success(
            byte? pixelValue,
            int commandsExecuted) =>
            new(
                Completed: true,
                Fault: null,
                PixelValue: pixelValue,
                CommandsExecuted: commandsExecuted);

    }
    public sealed class OpticalControllerHarness
    {
        public ExecutionResult Execute(byte[] input)
        {
            return null;
        }
    }
}
