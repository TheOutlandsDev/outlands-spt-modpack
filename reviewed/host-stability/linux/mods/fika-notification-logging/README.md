# Outlands Fika Notification Logging 1.0.0

This server-only compatibility module corrects one misleading error-level
progress message in the exact Fika Server 2.2.4 release used by this installation.
It does not modify the Fika DLL on disk or require a client update.

## Evidence and scope

The upstream
[v2.2.4 notification callback](https://github.com/project-fika/Fika-Server-CSharp/blob/v2.2.4/FikaServer/Callbacks/NotificationCallbacks.cs)
(Git blob `b19425cac97e5f81bf157635f73f38ccfc4c33ce`) contains a TODO for
debug logging immediately before an unconditional `Error` call with the message
`broadcasting`. It runs for every valid `/fika/notification/push` request before
the broadcast is awaited. No exception is passed to this log call.

The installed DLL is byte-identical to the retained author release ZIP. Its
SHA-256 is
`64e01f21f0a460406d8ea24eb9fbedfbe2e10a973767ec6cbdda04626896e1d0`.
The assembly's internal version is 2.0.9.0 despite the author release being
2.2.4, so the guard uses the complete DLL hash. The host's November 12–13
review found 13 such records, all immediately after a push request. Those
records are severity misuse rather than evidence of a closed-socket fault.

At startup the module requires SPT Core assembly version 4.0.13.0 and this
exact Fika hash. It resolves the callback's actual async state machine and
requires exactly one consecutive `broadcasting` / null / logger Error call.
A scoped Harmony transpiler changes only that method operand to the logger's
matching Debug method. Branches, exception handling, message text, payload
validation, broadcasts, native responses and real exceptions remain native.
Unsupported versions or contracts produce an explicit startup warning and
retain native notification logging. This module does not repair an actual
connection or delivery failure.

## Build and verify

Use Python 3, a .NET 9 host with both Microsoft.NETCore.App and
Microsoft.AspNetCore.App 9.0.17 (or compatible patch roll-forward), the .NET SDK
9.0.316 compiler/reference pack 9.0.18, and a legally obtained operator-supplied
SPT 4.0.13 installation containing the pinned Fika server. Defaults retain the
original workspace layout; explicit paths support another local installation:

```bash
python3 path/to/fika-notification-logging/build.py \
  --runtime /path/to/installation \
  --sdk-root /path/to/dotnet-sdk-9.0.316 \
  --dotnet /path/to/dotnet \
  --output /path/outside/game/build
```

Each path also accepts an environment default: `--workspace` /
`OUTLANDS_WORKSPACE`, `--runtime` (alias `--spt-root`) / `OUTLANDS_RUNTIME`,
`--sdk-root` / `OUTLANDS_DOTNET_SDK`, `--dotnet` / `OUTLANDS_DOTNET`, and
`--output` / `OUTLANDS_BUILD_OUTPUT`. Explicit options override environment values.
Without overrides, defaults are `<workspace>/runtime`,
`<workspace>/MAINSPT/Tools/dotnet-sdk-9.0.316` and
`<workspace>/linux/dotnet/dotnet`; workspace defaults to the original source
workspace. Output must be supplied and cannot overlap source, SDK or game trees.
On Windows use your `dotnet.exe` and local paths. Unlike the headless guards,
this server module has no prepatched-game dump or sibling-source dependency.

The helper builds the authored DLL and a separate test executable. It never
deploys or changes the supplied installation. Only local references are read;
no game or third-party DLLs are copied into this source directory. The tests
use generated fixture IDs, an in-memory WebSocket and no live network calls.
`build-proof.json` records source, compiler, dependency and artifact hashes.
Publish only authored source or the reviewed authored plugin DLL, not the whole
test output or any operator-supplied reference libraries. No references or SDK
are downloaded by the helper.
The local Harmony reference produces CS1701 for its older ILGeneration assembly
reference; actual .NET 9 execution and the Harmony callback tests must still pass.

The actual-DLL tests prove native behavior before activation, patched behavior,
normal native JSON responses with no connected sockets, null payload behavior,
exactly one changed IL operand, preserved labels/opcodes/exception blocks,
unrelated errors with exceptions, native notification byte delivery, propagation
of a real WebSocket send exception, patch removal, unsupported Fika hash refusal,
and refusal of missing/duplicate instruction contracts before modification.
Backend startup integration is a separate check. Connected-player notification
rendering and real raids remain player acceptance checks.

## Operator deployment and removal

GUID: `outlands.fika-notification-logging`.

After passing tests and a fresh idle/occupancy check, place only
`Outlands.FikaNotificationLogging.dll` at:

```text
SPT/user/mods/zzz-OutlandsFikaNotificationLogging/Outlands.FikaNotificationLogging.dll
```

There is no configuration file, client plugin or headless plugin. Apply the
normal server-authoritative module policy before restarting the backend at the
approved idle boundary. Expect a single startup success record naming this
module and the bounded Debug correction. An unsupported contract produces a
warning instead. Keep the Fika DLL unchanged.

To roll back, remove this authored DLL at an idle restart boundary and restore
the prior server module policy. The native misleading Error record returns.
No player profiles, game settings or saved state are transformed.

## License

The authored adapter, build helper, tests and documentation are MIT licensed.
Fika, Harmony, SPT and game files retain their own licenses and are not included
in this source directory. The adapter calls existing logger methods; no Fika
source or binary is redistributed here.
