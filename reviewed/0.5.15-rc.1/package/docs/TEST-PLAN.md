# Candidate acceptance — 0.5.15-rc.1

Local module, actual-DLL, package and synthetic installer checks are recorded in
[VALIDATION.json](../VALIDATION.json). Earlier reports are historical evidence.
No current test imports private profiles or changes live game services.

Before stable publication:

1. Extract the candidate into a fresh Windows location; verify checksums. On a
   compatible legitimate base, run Client and dedicated SelfHost setup, Verify,
   shortcut launch, author downloads/source builds and approved first-connect.
2. Verify backend module versions, headless Ready and no startup fatal markers.
   Verify Fence/Ref and each map pair in the actual client UI.
3. Play Customs and standard Ground Zero. Record opening/ongoing simultaneous
   PMC counts, waves, movement, shots, fights and performance; assess the 4–8
   target without treating generated wave budgets as live population.
4. Observe snow and Christmas presentation, normal faction behavior and no
   zombies. Native Santa spawn chance remains probabilistic.
5. Complete a shared extraction, check inventory/quest persistence, relaunch the
   headless host and start the next raid. Verify there are no synchronization
   failures or duplicate rewards. Keep the prior known-good backup for rollback.

Only the actual checks performed may be marked passed. Readiness, source tests
and synthetic fixtures cannot establish player rendering, combat or persistence.
