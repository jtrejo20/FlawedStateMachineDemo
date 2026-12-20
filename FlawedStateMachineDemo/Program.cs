using FlawedStateMachineDemo.Models;

var stateMachine = new OpticalControllerStateMachine();

// ControllerState: Standby
// Command: StartWarmingUp
var stateMachineData = new byte[] { (byte)OpCode.StartWarmingUp, 0, 0, 0 };

stateMachine.ExecuteCommand(stateMachineData);

// ControllerState: WarmingUp
// Command: SetInterlock, 1 > 0 so interlock is closed
stateMachineData = new byte[] { (byte)OpCode.SetInterlock, 0, 1, 0 };

stateMachine.ExecuteCommand(stateMachineData);

// ControllerState: WarmingUp
// Command: 3 x TickThermal
stateMachineData = new byte[] { (byte)OpCode.TickThermal, 0, 0, 0 };

stateMachine.ExecuteCommand(stateMachineData);

stateMachineData = new byte[] { (byte)OpCode.TickThermal, 0, 0, 0 };

stateMachine.ExecuteCommand(stateMachineData);

stateMachineData = new byte[] { (byte)OpCode.TickThermal, 0, 0, 0 };

stateMachine.ExecuteCommand(stateMachineData);

// ControllerState: Calibrating
// Command: RunCalibration, _calibrationOffset = 4
stateMachineData = new byte[] { (byte)OpCode.RunCalibration, 0, 4, 0 };

stateMachine.ExecuteCommand(stateMachineData);

// ControllerState: Armed
// Command: StartAcquisition, using the default 200 microseconds value for _exposureInMicroseconds
// _frameBuffer is set to 4096
stateMachineData = new byte[] { (byte)OpCode.StartAcquisition, 0, 0, 0 };

stateMachine.ExecuteCommand(stateMachineData);

// ControllerState: Acquiring
// Command: ReadFrame, using 8192 as the argument to calculate pixelIndex

stateMachineData = new byte[] { (byte)OpCode.ReadFrame, 32, 00, 0 };

stateMachine.ExecuteCommand(stateMachineData);

Console.WriteLine($"Pixel Value: {stateMachine.PixelValue} ");