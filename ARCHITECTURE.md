# Dawn mission loop

**Six crew, 40% power, dawn in eight minutes.** The player has unlimited planning time. DawnPanel reads PanelInput and advances a Habitat using an accumulator at 12 simulated seconds per real second. Only whole one-second ticks affect state. The clock stops at dawn or zero crew. Retry creates a fresh habitat.

## Rules

Lifeline.Core has no engine references. Six modules occupy distinct docks. The first four docks share an insulated trunk. The panel shows dock indices in brackets and active allocations beside them.

- Power starts at 2,400 of 6,000. Active allocations sum to at most eight. Each tick spends that sum. A partial final payment drains the battery and leaves all modules unpowered that tick.
- Oxygen and heat each start at 300 and clamp to 0–600. Scrubber and heater produce six units per allocated unit on inner docks and three on outer docks. Each survivor consumes one of each per tick. Each unpowered bunk costs one more heat. Lab and relay are discretionary loads with no survival bonus.
- Every 30 seconds after production and consumption, either empty reserve costs one crew member. The score is the integer percentage surviving. The debrief remembers the first failure.

## Copilot boundary

ICopilot receives a snapshot and returns a pair of plans. CachedCopilot supplies authored opening plans, disclosed on the panel. No service, credentials or network are required. A future live adapter should check required fields before deserialization, time out to this cache for the opening state and identify its source.

Each serializable Plan contains a trade-off and 1–16 commands. Habitat.TryApply checks module IDs and command types before mutation. MoveModule requires a free dock from 0 through 7. SetPowerAllocation accepts 0–3. ToggleOperatingMode takes zero and switches standby while retaining allocation. Both allocation and reactivation enforce the bus limit.

Plan.TryPreview applies commands in order to a private copy. Any rejection discards the entire candidate. A second copy runs to termination, preserving the accepted starting position. The panel displays simulated survivors, recalculates after edits and only advances the selected state on Run. A legal plan can still be lethal.

Reserve moves support inward and halves its allocations. With lab and relay idle, draw falls to four and 480 power remains at dawn. Contact idles only the lab. At seven units per second the last fully powered tick is 342. Cold causes the first loss at second 390 and two survive. These outcomes are checked in DawnTests.
