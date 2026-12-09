using FlawedStateMachineDemo.Harnesses;
using System.Diagnostics;

namespace FlawedStateMachineDemo.Fuzzers
{
    internal class StatelessFuzzer
    {
        private readonly Random _random = new Random();

        public void RunExperiment(int durationInSeconds, string csvOutputPath)
        {
            Console.WriteLine($"Starting stateless fuzzzer experiement for {durationInSeconds} seconds...");

            var target = new OpticalControllerHarness();

            long totalIterations = 0;
            long uniqueCrashes = 0;

            var stopwatch = Stopwatch.StartNew();
            using var writer = new StreamWriter(csvOutputPath);
            writer.WriteLine("ElapsedSeconds,TotalIterations,CrashesFound,CurrentState");

            byte[] commandPacket = new byte[4];
            long lastLogTime = 0;

            ExecutionResult result = ExecutionResult.Malformed("No commands executed yet");
            while(stopwatch.Elapsed.TotalSeconds < durationInSeconds)
            {
                totalIterations++;

                // Stateless Mutation: Generate a random command packet of 4 bytes for each iteration
                _random.NextBytes(commandPacket);

                // Send off the random command packet to the target for execution
                result = target.Execute(commandPacket);

                // Log crash and reset target
                if (!result.Completed && result.FaultType != null)
                {
                    uniqueCrashes++;
                    Console.WriteLine($"Crash found! Fault: {result.Fault}, Type: {result.FaultType}, PixelValue: {result.PixelValue}, CommandsCompleted: {result.CommandsCompleted}");

                    // Reset target to continue fuzzing
                    target = new OpticalControllerHarness();
                }

                // Log progress every second
                long currentElapsed = (long)stopwatch.Elapsed.TotalSeconds;
                if (currentElapsed > lastLogTime)
                {
                    writer.WriteLine($"{currentElapsed},{totalIterations},{uniqueCrashes}, {result.State}");
                    writer.Flush();
                    lastLogTime = currentElapsed;
                    Console.Write($"."); // Visual progress anchor
                }
            }

            stopwatch.Stop();

            // Final log entry after the experiment duration has elapsed
            writer.WriteLine($"{stopwatch.Elapsed.TotalSeconds},{totalIterations},{uniqueCrashes}, {result.State}");
            writer.Flush();

            Console.WriteLine("Stateless fuzzer experiment completed");
        }
    }
}
