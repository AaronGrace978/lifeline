# LIFELINE mission loop

The game runs one six-module habitat. `Assets/Scenes/Dawn.unity` contains the PICO XR rig, camera, listener and mission entry point. The runtime builds its console from world-space Unity UI canvases and authored 2D artwork. No meshes or models are generated.

## From controller to committed flight

1. `PanelInput` reads the XR controller pose and trigger. Stick, mouse, keyboard and gamepad inputs can drive the same pointer. The center-eye pose driver updates the camera. A controller ray intersects each instrument's actual plane and button rectangles.
2. `DawnPanel` holds a selected module and a temporary grab ghost. `Habitat.Rejection` checks hover targets. Releasing on the original dock inspects the module. Cancel discards the ghost. A valid release calls `Mission.Edit`, as do power, mode and routing controls.
3. `Mission` stores the opening, two validated proposals, an editable board and a forecast. `Plan.TryPreview` applies up to 16 commands in sequence on a deep copy. A single rejection discards the whole candidate. Each accepted draft runs to termination on another copy after every edit. Selecting A or B replaces the draft. Clearing restores the opening.
4. **Apply + Run** copies the previewed starting board and locks edits. A frame accumulator spends one whole tick per simulated second at 12×, carrying the remainder forward. The same `Tick` runs previews and playback. No simulation code reads Unity time or randomness.
5. The timeline marks the forecast battery failure in amber and first loss in red. The broad amber interval in Whiteout is the scheduled outage. At termination, the simulation reports the integer percentage of the original six surviving, a configuration choice and the first failure. Presentation reads the result to clear the dust, light the array and raise the sun for survivors.

## Only three commands

All module changes go through `Habitat.TryApply`. An explicit `Off` disconnects a lead while retaining its allocation. `Keep` is a command modifier and cannot be a physical route.

| Action | Value | Line | Effect |
| --- | --- | --- | --- |
| MoveModule | Free dock 0–7 | Keep | Carry the module and both attached leads to the new dock |
| SetPowerAllocation | 0–3 | Keep, Main, Bypass or Off | Set allocation and optionally patch the power feed |
| ToggleOperatingMode | 0 | Keep | Switch between active and standby |
| ToggleOperatingMode | 0 | Main, Bypass or Off | Set a bunk's oxygen intake mode without changing standby |

The validator rejects unknown enum values, occupied docks, invalid parameters and oxygen patches on non-bunks. Standby and disconnected power feeds draw zero. Connected active allocations cannot exceed eight in total or four on bypass. Both limits apply on every command, including reactivation. Power and O2 have separate trunks. The bypass limit counts power only.

## Deterministic rules

- **Dawn** starts with 2,400 of 6,000 power and lasts 480 seconds. **Whiteout** starts with 1,800 and lasts 360. Whiteout takes both Main lines down for ticks starting at seconds 90 through 269 and increases heat demand by two. Bypass stays online.
- Each tick debits the sum of active online power allocations. If the battery cannot pay the entire draw, the remaining charge drains and nothing produces. Paying exactly the final tick is safe.
- Oxygen and heat start at 300 and clamp to 0–600. Scrubber and Heater produce six per allocated unit on insulated docks 0–3 and three on 4–7. Each survivor consumes one of each per second. An unpowered bunk costs one extra heat. If either bunk's air route is unavailable, fresh air is capped at three per connected bunk. Standby preserves a bunk's air line.
- After production and consumption, every 30 seconds either empty reserve costs one crew member. Zero crew ends the run early. Lab and Relay are discretionary loads. Their operational value is a role-playing trade-off with no points bonus.

## Copilot trust boundary

`Lifeline.Core` and `Lifeline.AI` have no Unity engine references. `CachedCopilot` provides two opening plans synchronously for either scenario. `LiveCopilot.FetchAsync` optionally obtains a replacement pair in the Editor or desktop player. The opening snapshot is the only source of mission data sent to the model. The Android path never requests a key.

The provider uses a strict, closed JSON schema. Local parsing enforces exact field sets, enum names, integer values, short printable trade-offs, a bounded response and one complete non-refusal answer. It conservatively rejects noncanonical JSON escapes as well as duplicate fields. Both plans must validate, change the opening and yield distinct starting boards. Model text is shown without rich text. Survival, event times and score always come from simulation.

The six-second deadline, transport failures and invalid pairs resolve to an explicitly labeled cache. Staging, editing, starting flight or leaving the scenario cancels pending work. A completed request cannot replace an edited board. See [smoke tests](SMOKE_TEST.md) for setup and [contributing](CONTRIBUTING.md) for the test commands.
