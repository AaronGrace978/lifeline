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

Repository initialized. Unity project and deterministic simulation are the next implementation steps.
