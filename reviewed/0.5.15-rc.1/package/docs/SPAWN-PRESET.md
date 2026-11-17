# PMC and Scav preset — 0.5.15-rc.1

AI Population Tuning 0.2.1 and Live Content 1.3.1 retain native IgnoreMaxBots
values for PMC waves. Both modules must update together: either older writer
could force PMCs back under the shared cap. This does not create a 4–8 PMC cap
or floor. Spawn points, placement, wave chance and bot lifetime still affect
actual simultaneous population and combat.

## Current experimental host presets

| Map | PMC chance floor / cap | Reinforcement time scale | Opening / reinforcement minimum escorts | Scav slot add |
| --- | --- | --- | --- | --- |
| Customs | 25 / 70 percent | 1.00 | 0 / 0 | 1 |
| Standard Ground Zero | 80 / 100 percent | 0.65 | 1 / 0 | 2 |

These values reproduce the reviewed host configurations, including the restored
standard Ground Zero settings. Calendar bonuses can adjust chance and timing;
Ground Zero calendar bonuses remain excluded. Disabled PMC waves stay disabled.
Other map overrides remain the pinned 0.5.14 values. High-level Ground Zero is
unchanged. Inspect the included canonical JSON for all map settings.

Map cap ceilings and Scav settings are defined in the canonical JSON, including
30 for both Ground Zero variants and 38 for Customs. These are ceilings within
the map tuning calculation, not guaranteed effective totals or a PMC floor.
Native PMC waves may bypass the shared bot cap; performance requires a real raid.

Existing Scav reinforcement windows are retained: small 1–2 bot groups at
four-minute intervals, six on larger maps, three on Ground Zero, two on Factory,
none on Labs. Disabled/invalid zones are preserved. Scheduled waves do not
establish that bots actually spawned, moved or fired.

Christmas/winter are enabled. Infection, Halloween, summoning and Scav War are
off. Fence and Ref are available on every map alongside the configured pair.
The 351 managed human files, 27 base pins and human fingerprint are unchanged.

Stop services at an idle boundary, back up, apply the complete matching SelfHost
package and verify. Do not copy just a config or one of the two PMC writers.
Source tests and actual-DLL checks pass locally; a new Customs and Ground Zero
raid must measure concurrent PMCs, encounters, firing, frame time, extraction
and next-raid persistence before this preset is called accepted.
