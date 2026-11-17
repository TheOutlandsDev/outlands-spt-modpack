# Reviewed host-stability source — November 16, 2026

This source snapshot contains the host corrections activated on node-01 on
November 13. It is newer than the frozen 0.5.15-rc.1 candidate and stable 0.5.14
download. **Neither installer automatically installs these three later modules.**
No production C# or compatibility pins changed during publication. Portable
builders reproduced all three approved DLLs exactly; 384 module checks and
17 path/refusal checks passed. See [validation](VALIDATION.json).

| Source | Purpose | Version |
| --- | --- | --- |
| [Notification logging](linux/mods/fika-notification-logging/README.md) | Correct one ordinary Fika broadcast progress message logged at Error; retain delivery and actual errors. | 1.0.0 |
| [Headless rendering](linux/mods/headless-render-stability/README.md) | Guard missing/destroyed renderer resources in the exact graphics-stripped headless lifecycle. | 1.0.4 |
| [Headless memory](linux/mods/headless-memory-stability/README.md) | Restore automatic Unity collection when the actual headless owner leaves it disabled. | 1.0.1 |

The reviewed Customs disconnect was an operating-system out-of-memory kill of
the raid host. Automatic collection is a mitigation; it does not prove every
allocation is reclaimable, that sufficient host memory is available, or that
frame hitches are acceptable. Keep Windows, actual scene and monitored shared-
raid acceptance pending. No raid outcome or swap installation is claimed here.

## Build locally

Keep both headless source folders as siblings: the memory builder compiles the
reviewed reference resolver and semantic inspector from the rendering folder.
Supply your own legitimate compatible SPT/EFT libraries, the pinned .NET SDK
9.0.316/reference pack 9.0.18 and .NET 9 host. The exact compatibility pins are
intentional; unsupported references refuse. No game files, third-party binaries,
prepatched game dumps or generated outputs are distributed in this source folder.

For each project, use `python3 linux/mods/<project>/build.py --help`. Each accepts
`--workspace`, `--runtime` (alias `--spt-root`), `--sdk-root`, `--dotnet` and
`--output`, with matching `OUTLANDS_*` environment variables. The two headless
builders also require `--prepatched-game` (alias `--prepatched-dump`), generated
privately from the exact reviewed prepatch chain. Read their project guides
before creating a dump. Use an output directory outside source and game trees.
Builders run tests and never install DLLs or restart services.

## Host integration is a separate reviewed operation

The candidate's policy generator predates the two new headless GUIDs. Copying a
DLL alone does not produce an accepted host. For your own setup:

1. Confirm no players/raids are active and the host is READY. Preserve verified
   file/config and profile backups before stopping backend and headless.
2. Build against the exact supported references and verify the resulting hashes
   against [validation](VALIDATION.json). The logging DLL belongs only under
   `SPT/user/mods/zzz-OutlandsFikaNotificationLogging/`; the two headless DLLs
   belong under `BepInEx/plugins/OutlandsHeadlessRenderStability/` and
   `BepInEx/plugins/OutlandsHeadlessMemoryStability/` on the headless host.
3. Extend your generated **headless required** policy with the actual CRC32C
   values for `outlands.headless-render-stability` and
   `outlands.headless-memory-stability`. For these byte-identical approved builds
   the values are respectively `575056865` and `1328472366`. Keep human required,
   optional and release-fingerprint data unchanged; these GUIDs remain forbidden
   on human clients. Verify missing and wrong-CRC headless reports are refused.
4. Exclude both host-only plugin folders from NarcoNet client distribution.
   Do not publish your generated live role policy, private connection settings
   or NarcoNet configuration in GitHub. Preserve your existing host-only entries.
5. Start the backend and headless; verify both installation markers, successful
   host-role validation and READY. Restore the backup if a pin or startup check
   refuses. Then perform a monitored scene/raid, extraction/save and next raid.

This guide is source integration documentation, not an unattended installer.
Do not modify the immutable candidate package and claim its checksums still match.

## Optional Linux memory-buffer utility

[Installer source](containers/install-memory-buffer.py) defaults to read-only.
`--apply` explicitly requires administrator authentication. Its fixed 16 GiB
allocation, 40 GiB disk reserve and dated backup path describe the original
node-01 policy; review those choices for your own host. It preserves existing
swap and restarts no services. Never wire it into game setup automatically.

[Eight unit/fault-injection cases](containers/tests/test_memory_buffer.py) use
small temporary files and mocked host commands. They do not establish actual
16 GiB swap activation, reboot persistence, OOM avoidance or raid performance.
Do not edit fstab concurrently with the utility: its drift check and atomic
replacement do not constitute a lock against another writer. Never remove an
active swap buffer blindly while the host is under memory pressure.
