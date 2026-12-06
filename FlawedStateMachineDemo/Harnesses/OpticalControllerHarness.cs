using FlawedStateMachineDemo.Models;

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
            var controller = new OpticalControllerStateMachine();

            if (input.Length % 4 != 0)
                return ExecutionResult.Malformed("Input length is not command-aligned");

            for (var offset = 0; offset < input.Length; offset += 4)
            {
                try
                {
                    controller.ExecuteCommand(input[offset..(offset + 4)]);
                }
                catch(Exception exception)
                {
                    return ExecutionResult.TargetFault(exception, 
                                                       offset / 4, 
                                                       controller.PixelValue);
                }
            }
            return ExecutionResult.Success(controller.PixelValue, input.Length / 4);
        }
    }
}
