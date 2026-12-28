# Release installer v3 · direct SPT Launcher regression tests

**Players with a matching client can keep opening SPT Launcher normally.**
These tests are for release maintainers. Running them does not install a mod,
contact the server or change your game. See the [player guide](../../JOIN-OUTLANDS.md).

## What broke

An older release preview classified a trader tab UI fix as mandatory for players.
A returning client reported all 43 required gameplay and shared plugins but lacked
that UI fix. The server rejected the report. The maintained server now allows
the UI fix to be absent. It still checks the approved checksum when the plugin
is present. Direct launch does not install the optional fix.

## Where the installer stops a bad release

| Stage | What v3 checks |
| --- | --- |
| Before maintenance | The current policy, proposed update and rollback package each match a reviewed release. |
| Before stopping workloads | The final builder output and recovery copy still pass. |
| Before starting the backend | The installed policy matches the selected generation. |
| Before publishing and committing | The loaded policy and final served manifest belong to the intended generation. |

The operator suite passed 18 tests in disposable storage. It exercised the
actual policy file writer, interrupted publication and recovery to a higher
rollback version. External services were simulated. This was a scratch test
of the installer. No new modpack or client download was released.

## Run the portable tests

From the repository root with Python 3.12 and the standard library, run

```sh
python3 -I -B scripts/release-v3/test_direct_launch.py
python3 -I -B scripts/release-v3/test_release_guard.py
```

These same tests run in **Reviewed source integrity** on pushes and pull
requests. The nine role tests include 194 mutations across 43 required player
entries, 52 required headless entries and an optional UI entry in each role.
The five release tests exercise a simulated install sequence, including a package
that changes after preflight.

## Host-only updates

The six additional tests in `test_release_guard.py` model the
[headless 1.1.1 change](../../SHARED-HOST-STATUS.md#december-27-headless-compatibility-111).
The two commands above now run 20 tests in total.

Use `verify_host_change` with independently approved source and target
releases and the expected target binary SHA-256. The checker runs both
role checks, verifies the target bytes, computes CRC32C and compares it
with the required host entry. It rejects changes to the player roles,
other plugin requirements, client manifest or release identity. To
test rollback, reverse the approvals and supply the previous binary
and its approved hash. Both mismatched combinations must fail.

The historical operator installer predates this host checksum. Keep its
original pins for historical tests. Future releases need an explicit review
of the current host pair and an independent rollback pair. The synthetic
example cannot prove that the hooks activated in a running game.

## Headless notice regression

Run the additional portable checks from the repository root.

```sh
python3 -I -B scripts/release-v3/test_notice_guard.py
```

The nine added tests bring the portable suite to 29 checks. The startup checker requires activation, the approved host checksum, the
pending operator notice, plugin verification and a WebSocket connection in
order. An active hook with the old worker-thread error must fail. It also
rejects missing, duplicate, reordered and wrong-checksum evidence.

The fixtures use an invented checksum. These Python tests validate startup
evidence. The matching private Unity/Wine tests run the authored C# guard,
including Fika Headless's empty-text patches, against the installed game.
The [incident record](../../SHARED-HOST-STATUS.md#december-28-headless-compatibility-113)
explains the earlier harness gap and the attended rollback.

The 1.1.3 maintainer workflow checks its current host pair and the independent
1.1.1 recovery pair. Preserve the original v3 pins as historical evidence.
A subsequent full-pack release requires a new review of its host and recovery
pairs before publication.

## Reusing the example

- [The role checker](check_direct_launch.py) uses the v3 rule with a fictional
  checksum. The tests create synthetic plugin lists and use a fixed known-good
  example as the reference.
- [The portable release guard](release_guard.py) compares policy bytes,
  a sync manifest and release identity with an independent approval. It also
  checks the version, release fingerprint and managed file count across files.
- Keep the reviewed reference separate from generated inputs. Check both the
  template and the final artifact. Review each new forward and rollback version
  independently. Never use a candidate to approve itself.
- The public example omits deployment permissions, host paths, release pins
  and live controls. It has no access to installed clients. A real server still
  needs its native Fika checks, and a player still needs to test the release.

The [dated hosting record](../../SHARED-HOST-STATUS.md#december-27-direct-launcher-login)
distinguishes the observed Windows login from co-op and save testing.
