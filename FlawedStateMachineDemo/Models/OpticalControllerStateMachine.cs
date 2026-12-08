namespace FlawedStateMachineDemo.Models
{
    public enum ControllerState
    {
        Standby = 0,
        WarmingUp = 1,
        Calibrating = 2,
        Armed = 3,
        Acquiring = 4,
        Fault = 5
    }

    public enum OpCode : byte
    {                               // Decimal Value
        StartWarmingUp = 0x10,      // 16
        SetInterlock = 0x11,        // 17
        TickThermal = 0x12,         // 18
        RunCalibration = 0x20,      // 32
        SetExposure = 0x21,         // 33
        ArmLaser = 0x30,            // 48
        StartAcquisition = 0x40,    // 64
        ReadFrame = 0x41,           // 65
        Reset = 0xFF                // 255
    }

    public class OpticalControllerStateMachine
    {
        public ControllerState State { get; set; } = ControllerState.Standby;

        private bool _interlockClosed;
        private byte[]? _frameBuffer;
        private ushort _exposureInMicroseconds = 200;
        private int _thermalTickCounter;
        private int _calibrationOffset;
        private const int WarmResetFlag = 0x01;

        public byte PixelValue { get; private set; }

        public void ExecuteStream(byte[] stream)
        {
            if (stream == null || stream.Length < 4) return;

            for (var offset = 0; offset < stream.Length; offset += 4)
            {
                var command = new byte[4];
                Array.Copy(stream, offset, command, 0, Math.Min(4, stream.Length - offset));
                ExecuteCommand(command);
            }
        }

        public void ExecuteCommand(byte[] input)
        {
            // Inputs are expected to be 4 bytes long
            // Ex. byte[] command
            // command[0] = opCode
            // command[1-2] = argument
            // command[3] = flag

            if (input == null || input.Length < 4) return;

            OpCode command = (OpCode)input[0];

            ushort argument = (ushort)((input[1] << 8) | input[2]);

            // Store flag in varable if needed
            byte flag = input[3];

            checked
            {
                // check for reset command, which is valid in any state,
                // execute warm reset if flag is set to WarmResetFlag, otherwise perform a cold reset
                if (command == OpCode.Reset)
                {
                    // Reset frame buffer
                    _frameBuffer = null;

                    // Reset thermal tick counter
                    _thermalTickCounter = 0;

                    if (flag != WarmResetFlag)
                    {
                        // Cold reset
                        ResetToDefaults();
                    }

                    // Warm reset: Causes state-desynchronization if flag is set to WarmResetFlag
                    return;
                }
                switch (State)
                {
                    case ControllerState.Standby:
                        if (command == OpCode.StartWarmingUp)
                        {
                            State = ControllerState.WarmingUp;
                        }
                        break;

                    case ControllerState.WarmingUp:
                        if (command == OpCode.SetInterlock)
                        {
                            _interlockClosed = (argument > 0);
                        }
                        if (command == OpCode.TickThermal)
                        {
                            // Use variable to accumulate ticks
                            _thermalTickCounter++;

                            // if # of ticks >= 3 && interlock is closed, set state to calibrating
                            if (_thermalTickCounter >= 3 && _interlockClosed)
                            {
                                State = ControllerState.Calibrating;
                            }
                        }
                        break;

                    case ControllerState.Calibrating:
                        if (command == OpCode.SetInterlock && argument == 0)
                        {
                            _interlockClosed = false;
                            State = ControllerState.WarmingUp;
                        }
                        if (command == OpCode.RunCalibration)
                        {
                            // Bug 2 (Argument/ Hardware Register Fault)
                            // If argument is 0xFFFF
                            _calibrationOffset = (short)argument;
                            // Store calibration offset
                            State = ControllerState.Armed;
                        }
                        break;

                    case ControllerState.Armed:
                        if (command == OpCode.SetExposure)
                        {
                            // Bug (Zero-Exposure Fault): Setting exposure to 0 is allowed but
                            // will cause a crash state when starting acquisition
                            _exposureInMicroseconds = argument; // Assuming argument is in milliseconds
                        }
                        else if (command == OpCode.StartAcquisition)
                        {
                            // Interlock must be closed to start acquisition, otherwise crash the state machine
                            if (!_interlockClosed)
                            {
                                State = ControllerState.Fault;
                                throw new InvalidOperationException("Crash state!");
                            }

                            int frameRate = 1000000 / _exposureInMicroseconds;
                            _frameBuffer = new byte[Math.Min(frameRate, 4096)];
                            State = ControllerState.Acquiring;
                        }
                        break;

                    case ControllerState.Acquiring:
                        if (command == OpCode.ReadFrame)
                        {
                            // Calculate pixel index based on argument and buffer size
                            int pixelIndex = argument % _frameBuffer!.Length; // Throws NullReferenceException
                            // Read pixel value from buffer and return to caller
                            PixelValue = (byte)(_frameBuffer[pixelIndex] + _calibrationOffset);
                        }
                        else if (command == OpCode.ArmLaser)
                        {
                            // Free buffer memory
                            _frameBuffer = null;
                            State = ControllerState.Armed;
                        }
                        break;

                    case ControllerState.Fault:
                        // Locked until reset command is received
                        break;
                }
            }
        }

        private void ResetToDefaults()
        {
            State = ControllerState.Standby;
            _interlockClosed = false;
            _frameBuffer = null;
            _exposureInMicroseconds = 200;
            _thermalTickCounter = 0;
            _calibrationOffset = 0;
        }
    }
}