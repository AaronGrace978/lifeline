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

## Play the vertical slice

Open the repo root in **Unity 2022.3.62f1**, let Package Manager finish, open `Assets/Scenes/Dawn.unity` and press Play. The first import needs Git and network access for the pinned PICO XR SDK and Unity packages. Once built, the Android game plays offline. [Build and test on the official PICO Emulator](SMOKE_TEST.md).

The station is a world-space schematic. Grab the illustrated modules on the central board, monitor the left-hand instruments, compare proposals on the right and confirm the forecast on the lower timeline. The clock waits for you.

| Task | Controller | Desktop |
| --- | --- | --- |
| Aim | Point right controller or move its stick | Mouse, arrows or left gamepad stick |
| Inspect / press | Tap trigger | Click, Enter or gamepad south |
| Move | Hold trigger over a module, drag, release on green | Hold the same input while aiming |
| Cancel grab | Secondary button | Right click, Esc or gamepad east |
| Recenter | Primary button | R |

If the emulator provides a stationary pose, deflect the stick to steer the cursor. Turn the controller more than 12 degrees after releasing the stick to resume pointing. An unavailable right controller falls back to the left.

### A three-minute judging route

1. **Dawn.** Compare A and B. Stage B to keep the relay. Try dragging the Scrubber from 04 onto occupied 05. Red rejects the move. Snap it to 00 and press minus once. Move Heater to 01 and press minus once. The five-unit draw now carries all six to sunrise with zero battery margin.
2. Select a bunk. Set its blue O2 line to Off, observe the forecast, then restore Main. Amber controls route the selected module's power. Both routes stay attached when a module moves. **Apply + Run** commits exactly the displayed draft. Watch 480 simulated seconds in 40 seconds and read the score.
3. **Whiteout.** Open the second scenario on the right and stage B. The main power and oxygen lines will fail 90 seconds in. Select BunkB and put it in standby, then add one unit to Heater. Both air lines stay on bypass. Run and watch the storm interrupt the main lines, clear at 04:30 and finish at 06:00.

### Copilot

Two authored proposals are ready immediately under **OFFLINE / CACHED**. For an optional live request in Unity Editor or a desktop player, launch the process with `OPENAI_API_KEY` in its environment. [Provider setup and failure checks](SMOKE_TEST.md#optional-live-provider) cover credential handling and response validation. Android uses only the cache. Live output never directly controls the flight.

The implemented slice uses controller-driven panels, a fixed habitat and two scenarios. The pitch above describes the wider design. See [architecture](ARCHITECTURE.md), [contributing](CONTRIBUTING.md) and [verification steps](SMOKE_TEST.md).
