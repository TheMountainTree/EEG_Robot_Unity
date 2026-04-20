# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

EEG Robot Unity is a Unity application for BCI (Brain-Computer Interface) research, implementing visual stimulus presentation paradigms (P300 and SSVEP) for EEG-based target detection. It integrates with ROS2 for receiving images and control commands, and uses UDP for synchronization triggers with EEG data acquisition systems.

## Build & Development Commands

### Prerequisites
- Unity 2021.3+ (Linux/Windows)
- ROS2 Humble (standalone build bundled, or source environment for editor)
- Visual Studio or VS Code with C# extension

### Running in Unity Editor
1. Open the project in Unity Editor
2. Source ROS2 environment if using non-standalone: `source /opt/ros/humble/setup.bash`
3. Open scene: `Assets/bake/bake.unity`
4. Enter Play mode

### Building Standalone
- Build via Unity's Build Settings (File > Build Settings)
- Standalone builds include bundled ROS2 libraries

### Running Tests
Unity Test Framework is configured. Run tests via:
- Window > General > Test Runner > EditMode/PlayMode

## Architecture

### ROS2 Integration (`Assets/Ros2ForUnity/`)
- **ROS2UnityComponent**: Singleton MonoBehaviour that initializes ROS2 and manages spinning. Attach one to a GameObject in the scene.
- **ROS2Node**: Created via `ros2UnityComponent.CreateNode(name)`. Use to create publishers/subscribers.
- **ROS2ForUnity**: Internal class handling ROS2 initialization/shutdown and library loading.

Thread safety: ROS2 callbacks run on a background thread. Use queues with locks to pass data to Unity's main thread (Update loop).

### Stimulus Scripts

**P300 Stimulus** (`P300_Stimulus.cs`):
- `ROS2P300ImageStimulator`: Receives 6 images via `/image_seg` topic, presents row/column flashing paradigm.
- Frame metadata format: `trial=<id>;img=<1-6>` (parsed from `msg.Header.Frame_id`)
- Sends UDP triggers (byte values 1-6 for rows/cols) for EEG synchronization

**SSVEP Stimuli** (`SSVEP_Stimulus.cs`, `SSVEP_Stimulus2.cs`):
- `ROS2SSVEPImageStimulator`: Receives images and presents frequency-based visual flashing
- `ROS2SSVEPStimulator2`: Unified decoder/pretrain mode with command-based control via `/ssvep_decode_cmd` and `/ssvep_train_cmd` topics
- Frequencies configured in `ssvepFrequencies[]` array (default: 8, 10, 12, 15, 20, 30, 40, 45 Hz)
- Frame metadata: `trial=<id>;img=<1-6>;target=<id>` or `cmd=<cue|stim|rest|stop>`

**Training Stimulus** (`SSVEP_Train_Stimulus.cs`):
- `ROS2SSVEPTrainStimulator`: Pretraining mode with cue/stim/rest commands via `/ssvep_train_cmd`

### Communication Flow
```
ROS2 Node (external) --/image_seg--> Unity (stimulus display)
                  --/ssvep_*_cmd--> Unity (control commands)
Unity --UDP triggers--> EEG Logger (byte markers)
     --UDP ack--> Central Controller (trial_started, trial_done)
```

### Key Patterns

**Queue-based thread-safe ROS2 handling**:
```csharp
private Queue<byte[]> pendingData = new Queue<byte[]>();
private object queueLock = new object();

void OnRosMessage(Message msg) {
    lock (queueLock) {
        pendingData.Enqueue(msg.Data);
    }
}

void Update() {
    lock (queueLock) {
        while (pendingData.Count > 0) {
            ProcessData(pendingData.Dequeue());
        }
    }
}
```

**BGR to RGB conversion** (ROS images use bgr8 encoding):
```csharp
for (int i = 0; i < pixelCount; i++) {
    int idx = i * 3;
    rgb[idx + 0] = bgr[idx + 2]; // R = B
    rgb[idx + 1] = bgr[idx + 1]; // G = G
    rgb[idx + 2] = bgr[idx + 0]; // B = R
}
```

## Configuration

### Inspector Settings (per script)
- `ros2UnityComponent`: Reference to ROS2UnityComponent (auto-found if null)
- `imageUIs`: RawImage array for displaying stimulus images (8 slots, indices 0-2,4-6 used)
- `frameUIs`: Image array for flashing frames (one per stimulus target)
- `ssvepFrequencies`: Array of flash frequencies in Hz
- UDP endpoints: `udpTargetIP/Port` for triggers, `udpAckTargetIP/Port` for acknowledgments

### ROS2 Topics
- `/image_seg`: Image batches for P300/SSVEP decode mode
- `/ssvep_decode_cmd`: Control commands for SSVEP decode mode
- `/ssvep_train_cmd`: Control commands for SSVEP pretrain mode

### QoS Settings
Default: Reliable, KeepLast(10). Toggle `useReliableQos` for BestEffort if needed.

## Important Notes

- Always dispose ROS2 subscriptions and nodes in `OnDestroy()`
- Unity UI operations must occur on main thread (not in ROS2 callbacks)
- Standalone builds bundle ROS2 libs; editor requires sourced ROS2 environment
- Screen refresh rate affects SSVEP timing; configure via `useManualRefreshRate`/`manualRefreshRateHz` if needed