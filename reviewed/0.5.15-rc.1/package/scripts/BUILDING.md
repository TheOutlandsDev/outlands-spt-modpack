# Rebuild reviewed server modules

Requires Python 3, an operator-supplied compatible SPT 4.0.13 tree containing
SPT/*.dll, the .NET SDK 9.0.316 with reference pack 9.0.18, and a .NET 9 host
with Microsoft.AspNetCore.App 9.0.17 or compatible patch roll-forward. Live
Content also references your Fika Server libraries in SPT/user/mods/fika-server.
No game libraries, SDKs or downloads are bundled by this build command.

```text
python scripts/build_authored.py --spt-root <compatible-game-root> --sdk-root <sdk-root> --dotnet <dotnet-host> --output <separate-output> --test
```

Use --project to build one of AiPopulationTuning, OpenScavTransits, LiveContent
or SeasonalDateBoundary. Output must be outside both source and game trees.
The helper never deploys. It records compiler/library pins, source hashes,
artifact hashes and test results in build-results.json. ConfigServer deprecation
warnings are expected for pinned SPT 4.0.13; newer SPT versions are unsupported.

Build-Outlands.ps1 and manifests/owned-projects.json retain the original optional
Windows developer projects. Projects listed there are not necessarily installed
in this release. The installation plan/lock is authoritative for shipped files.
Do not deploy experimental clients or rebuild a human plugin without regenerating
and reviewing its matching inventory and role policies.

```text
pwsh -NoProfile -File installer/tests/Test-PlanConsistency.ps1
python installer/tests/test_installer_fixtures.py --pwsh <pwsh> --report <outside-source-report.json>
python scripts/verify_candidate.py --baseline-zip <verified-0.5.14-archive> --baseline-zip <verified-0.5.14-archive> --baseline-zip <verified-0.5.14-archive> --baseline-zip <verified-0.5.14-archive>
```

Installer fixture tests use synthetic files and an isolated process-inventory
mock. They exercise the actual shipped scripts, not a Windows desktop or game.

To check actual packaged DLL methods against a reviewed local reference (no SPT
start or live writes), run test_reviewed_binaries.py with the same --spt-root,
--sdk-root, --dotnet and separate --output arguments. Reference modules/configs
must already be the reviewed host settings. This is an isolated method test,
not a raid simulation.
