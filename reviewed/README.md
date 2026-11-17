# Reviewed public source

This index is the **November 16, 2026** source publication view. The stable public
download remains **0.5.14**; the reviewed 0.5.15-rc.1 snapshot is a candidate and
has not completed Windows and shared-raid acceptance.

- [Frozen 0.5.15-rc.1 package, ZIP and later backend evidence](0.5.15-rc.1/WRAPPERREADME.md)
- [Separately reviewed host-stability source and operator instructions](host-stability/README.md)

The candidate source and ZIP remain byte-identical to the original local RC.
Newer host fixes are published separately and are not automatically installed by
that candidate. Contested Sites remains outside the candidate baseline.

## Verify the frozen package

Run package checks inside the immutable package subtree, which has no Git metadata
or additional publication files. Do not run its package-wide inventory check at
the repository root. From the repository root:

```text
cd reviewed/0.5.15-rc.1/package
python3 scripts/verify_candidate.py --baseline-zip <path-to-verified-0.5.14.zip>
pwsh -NoLogo -NoProfile -File installer/tests/Test-PlanConsistency.ps1
python3 installer/tests/test_installer_fixtures.py --pwsh <path-to-pwsh> --report <report-outside-package.json>
```

The optional baseline ZIP must have SHA-256:

```text
33265ea059877df44237a4a467d4a2fd59ce6cbe438dd209db59faa6cd60c946
```

Omit `--baseline-zip` to verify the candidate alone. The PowerShell fixture test
uses small synthetic files, temporary directories and a child-process inventory
mock. It does not download game files, operate live game processes or prove a
Windows desktop installation. Keep generated reports outside `package/`.

To rebuild/test the four authored server modules, provide the compatible SPT
4.0.13 libraries, .NET SDK 9.0.316/reference pack 9.0.18 and .NET 9 host. Use a
separate output directory outside both package and game trees:

```text
python3 scripts/build_authored.py --spt-root <compatible-game-root> --sdk-root <sdk-root> --dotnet <dotnet-host> --output <separate-output> --test
```

Read [build requirements](0.5.15-rc.1/package/scripts/BUILDING.md) and the
[acceptance plan](0.5.15-rc.1/package/docs/TEST-PLAN.md). The historical build guide
repeats its `--baseline-zip` example argument; the corrected command above uses
it once. The historical files are preserved for exact source/archive matching.

Use `SHA256SUMS` and `SNAPSHOT-MANIFEST.json` beside the candidate wrapper to
check the immutable snapshot. A passing package, source or backend check does not
establish player-visible gameplay, connection reliability or save persistence.
Keep private installations, author-download caches, raw logs, profiles, Wine
prefixes, keys and connection details outside this public repository.
