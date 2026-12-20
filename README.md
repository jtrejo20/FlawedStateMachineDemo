# FlawedStateMachineDemo

This project tests and compares detecting vulnerabilities in a state machine between two fuzzers that utilize 
different approaches to fuzzing. This project aims to answer the question "How much more effective at detecting 
vulnerabilities in a stateful machine is a fuzzer that considers state than a fuzzer that does not?"

The state machine in this project is modelled after a general representation of an optical sensor controller. 
The controller is intentionally flawed and contains multiple vulnerabilities.

Commands:
StartWarmingUp - 

SetInterlock - 

RunCalibration - 

SetExposure - 

ArmLaser - 

StartAcquisition - 

ReadFrame - 

Reset - Can perform a cold reset or warm reset. A warm reset occurs only when flag == WarmResetFlag, otherwise a cold 
        reset occurs. When a warm reset occurs, the frame buffer is cleared and the thermal ticks count is reset but the 
        controller's state is not reset. This behavior aligns with how warm reset behaves in real world scenarios such that 
        the hardware state remains but the software state is intentionally left unchanged.  
