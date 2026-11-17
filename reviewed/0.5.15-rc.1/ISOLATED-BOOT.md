# Isolated backend boot — 0.5.15-rc.1

**Passed.** The complete reconstructed candidate reached backend readiness in
32.04 seconds on the pinned native Linux SPT 4.0.13 base.
48 server mods announced loaded, including AI Population Tuning 0.2.1,
Open Scav Transits 0.2.2, Live Content 1.3.1 and Seasonal Date Boundary 1.0.0.
No actionable startup errors were detected in the successful run.

All 2,510 candidate files matched the installation lock before explicit isolated
identity/network overrides. Eighteen seasonal/weather leaves were applied with
the shipped installer helper. Three real HTTPS routes responded. All 12 maps'
returned bot caps matched content status; infection/infected base waves were
zero. Christmas and winter were active, Halloween/zombies and Scav War were off,
and the seven-day forecast stayed infection-free. Configured PMC wave counts
were nonzero on all 12 maps; these are not simultaneous live PMC counts.

The container had no external network, published ports, or live writable mount.
It used a separate copied runtime, no player profiles, read-only .NET libraries,
a read-only root, all capabilities dropped, no-new-privileges, two CPUs and a
4 GiB memory limit. No test instrumentation DLLs were added. The container was
stopped and removed after the test; the private reconstructed runtime and raw
logs remain local for diagnosis.

The first attempt failed because my isolation harness supplied the wrong JSON
structure for Fika's profile settings. Restoring the public empty object fixed
that harness error. No candidate changes were needed; both test containers were
removed. This is recorded in the [aggregate results](ISOLATED-BOOT-RESULTS.json).

Live backend/headless container identities and start times remained unchanged.
All 355 tracked live static files stayed byte-identical. The final live preflight
passed: backend/headless/dashboard healthy, headless READY, zero online players
and zero dashboard source errors. No live service was restarted.

The [candidate archive](The-Outlands-SPT-0.5.15-rc.1.zip) is unchanged, SHA-256:
`c8b65962036c3cca4b3936e7927afe8fe7e627cc7f047cea6615d471a6422873`.
The ZIP's validation record describes its build-time checks; this later boot
evidence is preserved alongside the immutable archive.

Fresh Windows setup/shortcuts/first-connect and shared Customs/Ground Zero raids
remain pending. No headless game client, combat, performance, winter rendering,
trader UI, extraction/save or next-raid persistence was tested by this backend
boot. Follow the [acceptance plan](package/docs/TEST-PLAN.md).
