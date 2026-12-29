# LIFELINE

An AI spatial mission-control game in Unity, built for the emulator-first new-project prizes in the PICO Space Program hackathon.

## Pitch

A lunar habitat is losing power and oxygen. You physically rearrange its modules and route resources in 3D while a frontier-model copilot proposes survival plans that a deterministic simulation tests before anything happens.

This is not a chatbot floating in space. The AI changes what the player can do, and the 3D interaction changes the outcome.

## Core loop

1. A crisis begins: "Six crew, 40% power, dawn in eight minutes."
2. The player grabs habitat modules, connects power and oxygen lines, and opens spatial panels for telemetry, crew status, and the simulation timeline.
3. The copilot receives the current simulation state and returns two structured plans with trade-offs, such as "safe but one crew module must be evacuated" versus "riskier but everyone stays."
4. The player selects or modifies a plan, runs the simulation, and watches the consequences.
5. The scenario ends with a clear survival score and a short explanation of the decisive choices.

## Why it fits

- **Innovation:** AI proposes plans, but a real simulation validates them. The model is part of the game system.
- **Spatial design:** The habitat is the main interface. Resource networks, physical module placement, and separated spatial panels would be awkward on a flat screen.
- **Technical implementation:** A small deterministic simulation makes AI output testable instead of trusting arbitrary generated text.
- **Polish:** Alarms, a dust storm, flickering power, spatial audio, and a visible recovery sequence support a strong three-minute demo.

## Ruthless scope

- One attractive habitat with six or seven modules.
- Three resources and two excellent scenarios.
- Controller interaction first. Add hand tracking only after it works reliably in the official emulator.
- Three AI actions at most: move a module, set its power allocation, and toggle its operating mode.
- No procedural 3D-model generation, multiplayer, voice conversation, account system, or open-world environment.
- Use live AI with a clearly disclosed cached/offline fallback so judging never depends on network latency or an exhausted API quota.

## Prize targets

- Best Unity Track Submission
- Best Use of Frontier Models
- Best Use of Agentic Workflow
- University Cup if every member qualifies
- Most Viral only if posting costs little time

Do not chase headset prizes or buy headset-dependent scope.

## Development status

The first playable slice uses a world-space text panel and two explicitly cached plans. Module moves are plan-driven. Direct grabbing, live model calls and emulator certification remain future work.

### Play Dawn

1. Open the repository root in Unity 2022.3.62f1 with Android Build Support, SDK, NDK and OpenJDK installed. Allow package resolution and generation of default settings. Enable Input System Package (New) under Player > Active Input Handling and restart if prompted.
2. Open `Assets/Scenes/Dawn.unity` and press Play. Use the right controller stick vertically and trigger to select. Desktop alternatives are gamepad left stick and south button, or arrow keys and Enter.
3. Load either forecast, optionally toggle relay standby, then select **Run current settings**. Loading another plan replaces edits. The eight-minute simulation takes 40 seconds at 12×. Trigger retries after the score appears.

### PICO emulator smoke test

This scaffold includes OpenXR and the Dawn build scene. The target-specific loader and controller profile still need configuration in the editor.

- Switch to Android. Follow the official PICO emulator release's Unity integration instructions for its supported SDK, ABI and graphics settings. Install the matching PICO OpenXR support package if required by that release.
- In XR Plug-in Management enable Android OpenXR, initialization on startup, the PICO features and controller interaction profile supplied for that runtime. Resolve OpenXR Project Validation issues. Use device-relative tracking with a centered viewer.
- Start the official emulator, select it as the Android run device and Build And Run. Verify visible text, one selection per stick deflection, trigger confirmation, both forecasts, countdown and retry. Repeat without network access. Record emulator and package versions with results before adding hand tracking.

See [architecture](ARCHITECTURE.md) and [contributing](CONTRIBUTING.md).
