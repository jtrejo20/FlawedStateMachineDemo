using FlawedStateMachineDemo.Models;

namespace FlawedStateMachineDemo.Harnesses
{
    public sealed record ExecutionResult(bool Completed, 
                                         ControllerState State, 
                                         OpCode OpCode,
                                         string? Fault,
                                         Type? FaultType,
                                         byte? PixelValue, int CommandsCompleted)
    {
        public static ExecutionResult Malformed(string message) =>
            new(
                Completed: false,
                State: ControllerState.Standby,
                OpCode: 0,
                Fault: message,
                FaultType: null,
                PixelValue: null,
                CommandsCompleted: 0);

        public static ExecutionResult TargetFault(
            Exception exception,
            ControllerState state,
            OpCode opCode,
            int commandsCompleted,
            byte? pixelValue) =>
            new(
                Completed: false,
                State: state,
                OpCode: opCode,
                Fault: exception.Message,
                FaultType: exception.GetType(),
                PixelValue: pixelValue,
                CommandsCompleted: commandsCompleted);

        public static ExecutionResult Success(
            ControllerState state,
            OpCode opCode,
            byte? pixelValue,
            int commandsCompleted) =>
            new(
                Completed: true,
                State: state,
                OpCode: opCode,
                Fault: null,
                FaultType: null,
                PixelValue: pixelValue,
                CommandsCompleted: commandsCompleted);

    }
    public sealed class OpticalControllerHarness
    {
        public ExecutionResult Execute(byte[] input)
        {
            var controller = new OpticalControllerStateMachine();

            if (input is null)
                return ExecutionResult.Malformed("Input cannot be null");

            if (input.Length < 4)
                return ExecutionResult.Malformed("Input length is less than a single command");

            if (input.Length % 4 != 0)
                return ExecutionResult.Malformed("Input length is not command-aligned");

            for (var offset = 0; offset < input.Length; offset += 4)
            {
                try
                {
                    controller.ExecuteCommand(input[offset..(offset + 4)]);
                }
                catch (Exception exception) when (exception is InvalidOperationException
                                                           or NullReferenceException
                                                           or DivideByZeroException)
                {
                    return ExecutionResult.TargetFault(exception,
                                                       controller.State,
                                                       (OpCode)input[offset],
                                                       offset / 4,
                                                       controller.PixelValue);
                }
            }

            return ExecutionResult.Success(controller.State, (OpCode)input[input.Length - 4], controller.PixelValue, input.Length / 4);
        }
    }
}
