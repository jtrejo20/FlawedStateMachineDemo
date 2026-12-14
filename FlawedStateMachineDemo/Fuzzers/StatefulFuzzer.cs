using FlawedStateMachineDemo.Harnesses;
using FlawedStateMachineDemo.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlawedStateMachineDemo.Fuzzers
{
    internal class StatefulFuzzer
    {
        private const string CrashLogRecordType = "Crash";
        private const string ProgressLogRecordType = "Progress";
        private const string FinalLogRecordType = "Final";
        private const int BytesPerCommand = 4;
        private const int MaxCommandsPerSequence = 12;

        private readonly Random _random = new Random();

        public void RunExperiment(int durationInSeconds, string csvOutputPath)
        {
            List<ControllerState> unencounteredStates = Enum.GetValues<ControllerState>().ToList();
            HashSet<(Type, string, ControllerState, OpCode)> faultRegistry = new HashSet<(Type, string, ControllerState, OpCode)>();
            Console.WriteLine($"Starting stateless fuzzzer experiement for {durationInSeconds} seconds...");

            var target = new OpticalControllerHarness();

            long totalIterations = 0;
            long uniqueFaultSignatures = 0;
            long totalCommandsExecuted = 0;

            var stopwatch = Stopwatch.StartNew();
            using var writer = new StreamWriter(csvOutputPath);
            writer.WriteLine("ElapsedSeconds,TotalIterations,TotalCommandsExecuted,UniqueFaultSignatures,CurrentState,NewlyEncounteredState,RecordType");

            byte[] commandPacket = new byte[MaxCommandsPerSequence * BytesPerCommand];
            long lastLogTime = 0;

            ExecutionResult result = ExecutionResult.Malformed("No commands executed yet");
            while (stopwatch.Elapsed.TotalSeconds < durationInSeconds)
            {
                totalIterations++;

                // Stateless Mutation: Generate a random command packet of MaxCommandsPerSequence commands for each iteration
                _random.NextBytes(commandPacket);

                // Send off the random command packet to the target for execution
                result = target.Execute(commandPacket);

                totalCommandsExecuted += result.CommandsCompleted;

                // Log crash and reset target
                if (!result.Completed && result.FaultType != null)
                {
                    var faultMessage = result.Fault ?? "Unknown fault message";
                    if (faultRegistry.Add((result.FaultType, faultMessage, result.State, result.OpCode)))
                    {
                        uniqueFaultSignatures++;
                    }

                    // Tracks when a Fault state is first encountered and logs it to the CSV output
                    var newlyEncounteredState = string.Empty;
                    if (unencounteredStates.Contains(result.State))
                    {
                        newlyEncounteredState = result.State.ToString();
                        unencounteredStates.Remove(result.State);
                    }

                    Console.WriteLine($"Crash found! Fault: {faultMessage}, Type: {result.FaultType}, PixelValue: {result.PixelValue}, CommandsCompleted: {result.CommandsCompleted}");

                    // Increment commandsCompleted by 1 to account for the command that caused the crash
                    totalCommandsExecuted++;

                    // Final state log entry after the controller crashes 
                    writer.WriteLine($"{stopwatch.Elapsed.TotalSeconds},{totalIterations},{totalCommandsExecuted},{uniqueFaultSignatures}, {result.State},{newlyEncounteredState},{CrashLogRecordType}");
                    writer.Flush();

                }

                // Log progress every second
                long currentElapsed = (long)stopwatch.Elapsed.TotalSeconds;
                if (currentElapsed > lastLogTime)
                {
                    // Logs the newly encountered state to the CSV output if it has not been seen before
                    var newlyEncounteredState = string.Empty;
                    if (unencounteredStates.Contains(result.State))
                    {
                        newlyEncounteredState = result.State.ToString();
                        unencounteredStates.Remove(result.State);
                    }

                    writer.WriteLine($"{currentElapsed},{totalIterations},{totalCommandsExecuted},{uniqueFaultSignatures}, {result.State},{newlyEncounteredState},{ProgressLogRecordType}");
                    writer.Flush();
                    lastLogTime = currentElapsed;
                    Console.Write($"."); // Visual progress anchor
                }
            }

            stopwatch.Stop();

            // Final log entry after the experiment duration has elapsed
            writer.WriteLine($"{stopwatch.Elapsed.TotalSeconds},{totalIterations},{totalCommandsExecuted},{uniqueFaultSignatures}, {result.State},{string.Empty},{FinalLogRecordType}");
            writer.Flush();

            Console.WriteLine("Stateless fuzzer experiment completed");
        }
    }
}
