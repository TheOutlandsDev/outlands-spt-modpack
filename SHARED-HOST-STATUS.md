# Shared game-host status

Reviewed December 29, 2026. Each entry describes the service on that date.

## December 29 winter and New Year's

The maintained co-op host has year-round snow and mortars. Eligible raids
have a 35% mortar roll. The existing Factory and Labs mortar exclusions
remain in effect. New Year's runs through January 3 with Santa, Christmas
and the Frostbite event off.

The merged locations response confirmed one 10% Goons roll on each of the
11 enabled normal maps and 50% rolls for regular boss waves where present.
Special scripted encounters retain their own rules. Configured chances
remain subject to raid spawn rules and do not guarantee encounters.

The backend and headless restarted successfully, headless registered, and
player admission reopened. A connected raid is still needed to confirm
player-side effects and spawn behavior on the new maps. These settings
apply to the maintained host. The public 0.5.14 Client + SelfHost download
is the earlier release.

## December 28 headless compatibility 1.1.3

**The maintained host runs 1.1.3.** Fika verified the plugin set, the headless
host registered Ready and logins reopened. The fresh headless log contained
zero error lines and one pending operator notice. A connected raid, extraction,
save reload and return to Ready remain acceptance checks.

### What caused the 1.1.2 rollback

Fika Headless intentionally replaces localized UI strings with empty text.
The 1.1.2 hook loaded successfully, then rejected that empty text and called
Fika's native dialog method on a background thread. The startup verifier
detected the original threading error and restored the 1.1.1 DLL together
with its matching policy before reopening logins.

The first test harness suppressed Headless initialization and therefore
omitted its locale patches. Replaying real English text still passed that
incomplete test. The expanded test executed native Fika initialization with
the installed plugin set and config. It reproduced an active 1.1.2 hook
followed by an empty message and the same thread error.

### The fix and regression coverage

Version 1.1.3 handles empty notice text at the pinned Fika setup call and
logs the installed English notice for the host operator. It leaves terms
acknowledgement pending. Player and main-thread calls keep their native path.

The paired Unity/Wine run detected all 52 required host plugins. Version
1.1.2 logged one threading error. Version 1.1.3 logged the pending notice
and zero threading errors. Both exited cleanly. The replay uses an offline
menu and local response fixtures, so live authentication and raid behavior
still require player tests.

The release also passed 34 guard checks, 27 maintenance tests with recovery
and rollback, and 13 checks against the installed admission validator.
The portable [startup regression tests](scripts/release-v3/README.md#headless-notice-regression)
cover the failed active-hook case, missing markers and wrong checksums.

The host DLL and its required checksum changed together. The 43 required
player plugins and optional trader UI retain their roles. Client downloads,
player endpoints and AI spawn rates match the reviewed baseline. The public
0.5.14 archive retains its original bytes.

## December 27 headless compatibility 1.1.1

**For players** — Keep using SPT Launcher with your matching client. This
update runs on the maintained host only. It leaves player requirements,
downloads, endpoints and AI spawn rates unchanged. Outlands Headless
Compatibility is a separate plugin from Fika Headless, which stays at 1.4.15.

### Why a ready host could still miss the fix

The preloader can load the game assembly from memory. Version 1.1.0 tried
to resolve an empty file path and stopped before installing either hook.
Fika could still verify the plugin list and connect the host. That made
the Ready indicator alone insufficient to confirm these hooks were active.

Version 1.1.1 checks the loaded game module's identity and verifies the
original file in the managed game directory. Other dependency checks stay
in place. The WTT hook filters one missing-player diagnostic after zone
initialization. The LootingBots guard skips a weapon update when its owner
or selector is unavailable during shutdown. Fika Core still handles cancellation.

### What passed

- The old build reproduced the error in an isolated Unity/Wine run. The
  replacement installed both hooks, handled two simulated raid shutdowns
  and removed its hooks on unload.
- The maintained host started with the matching plugin and policy checksum.
  The activation message appeared before Fika verified the plugins, connected
  the host and reported Ready. Logins reopened.
- A connected raid still needs to confirm map behavior, extraction, save
  reload and readiness for a second raid. These checks establish startup
  behavior only. No FPS improvement or fix for invisible AI is claimed.

Maintainers can [test the host plugin and policy together](scripts/release-v3/README.md#host-only-updates)
using synthetic files. The hosted change does not update the public archive.

## December 27 direct launcher login

After the December 26 rollback, the maintained service moved to the matched
SPT 4.0.13 setup with Fika Core 2.3.9, Server 2.3.5 and Headless 1.4.15.
The public Client + SelfHost 0.5.14 archive remains unchanged.

A returning player opened SPT Launcher and saw a client mismatch. The
server required a trader tab UI fix that the client did not report. All
43 other required plugins matched. Opening SPT Launcher directly skips
the managed updater, so repeating the launch could not install the fix.

The maintained server now treats only `outlands.trader.tab-lifetime` as
optional for players. If present, it must still match the approved checksum.
The remaining player requirements and all 52 headless requirements stayed
in place. The change preserved player endpoints and AI spawn rates.

A Windows player launched directly, passed all 43 required checks, selected
a profile and appeared online. The headless host passed 52 of 52 checks.
A second player, a shared raid, extraction and save reload remain separate
tests. See the [player instructions](JOIN-OUTLANDS.md#update-a-matching-client).

### Preventing a repeat in future releases

An old build preview could restore the mandatory UI rule. The staged v3
installer checks the final forward and rollback policies before maintenance,
then verifies the installed policy before startup and publication. It accepted
the corrected release and refused the earlier package in preflight. All 18
operator tests passed in scratch. The current service stayed online with
unchanged player endpoints and AI spawn rates. The checks apply to releases
that use v3. Earlier installers remain unchanged.

[Run the portable regression tests](scripts/release-v3/README.md) with
synthetic data. The public 0.5.14 package and its checksum are unchanged.

## December 26 SPT update and restore

At this checkpoint the maintained SPT 4.0.13 service returned to its previous Fika
release. The backend and headless host passed readiness checks on Kubernetes,
and player admission reopened. Existing players can connect with their current
clients. The player dashboard remains in Docker.

A combined Fika and mod update was withdrawn after startup rewrote configuration
files and the deployment checks stopped the release. The previous runtime,
configuration and admission policy were restored. Player endpoints, AI spawn
rates and published downloads stayed the same. Work on a revised update continued. At that point a post-restore co-op raid, extraction and save reload were still pending.

## December 24 hosting checkpoint

The maintained SPT backend and Fika headless host are now Ready in K3s on the original Linux game host. Existing local SSD game state and private player routing remain unchanged; the player dashboard remains a separate Docker service. DayZ and BO2 are still Docker-hosted. The original SPT game containers remain stopped for guarded rollback. No change to the published Client/SelfHost package or its checksums.

The cutover verified backend-first/headless-second startup, workload readiness, process ownership and route checks. The attended gameplay, extraction, reconnect and save acceptance remains pending, as do comprehensive restart/restore acceptance and any cross-node failover. The earlier resource-governor results below are historical Docker-era evidence; they do not establish equivalent priority behavior under K3s.

## December 25 hosting and content checkpoint

The separately maintained Kubernetes server passed a guarded content-update
transaction: its backend startup confirmed the reviewed PMC-kit expansion and
trader-rotation update, with backend and headless readiness verified. This is
server-side work only, not a new published Client/SelfHost release. Real
multiplayer raid, extraction and persistence acceptance of this candidate
remain outstanding at this checkpoint. No new package or archive checksum is
published by this note. A second headless worker remains separate staged work.

The separate DayZ migration has also reached Kubernetes; the December 24
Docker-hosting statement above is a historical checkpoint. For reusable hosting
methods, see [SPT + Fika on K3s](https://github.com/TheOutlandsDev/outlands-spt-k3s)
and [DayZ on K3s](https://github.com/TheOutlandsDev/outlands-dayz-k3s). Those
illustrative deployment examples are separate from the stable Client/SelfHost
package and do not expose the maintained server configuration. This is not a
live service-availability report.

## November 16 historical Docker baseline

SPT/Fika, DayZ and BO2 run in containers on the maintained shared host. A separate
containerized governor reads human activity every 10 seconds and changes relative
CPU priority. Active games use 4096 CPU shares; games with 180 seconds of continuously
confirmed idle activity use 256. Idle games remain running and joinable.

CPU shares take effect during contention. They are not a guaranteed core count,
CPU percentage, memory allocation or FPS gain. Idle games can use spare CPU and
retain memory. The governor does not stop games or change their memory limits.

## What has been checked

| Check | Result | Limit |
| --- | --- | --- |
| SPT real-player session | Two players detected; backend and Fika headless priority rose automatically; raid telemetry reported both players and the connected headless host in raid. | No measured FPS comparison or independent extraction/save result. |
| BO2 real-player session | One human with 15 bots detected; Docker and kernel priority confirmed high while the other games were idle at low priority. | Map-transition and precise leave timing remain separate checks. |
| Player feedback | The owner reported that SPT and BO2 both played very well. | Subjective session feedback; no controlled before/after benchmark. |
| DayZ | Native health/query, idle priority and removed hard CPU/RAM caps were checked. | Real player join, switching and gameplay remain pending. |
| Controller | Thirteen automated tests cover activity parsing, stale data, bot exclusion, switching, cooldown and rollback. | Automated checks do not replace connected-player tests. |

## Known limitation

BO2's native telemetry periodically becomes unavailable. The governor protects
that game at high priority, then starts a new three-minute idle cooldown after the
source recovers. BO2 can temporarily remain high priority while empty. This issue
is recorded and has not been fixed. Unknown activity never silently counts as idle.

## Package and privacy boundaries

The shared-host governor is a separately maintained host component. This status
note does not add it to a public game installer or provide a deployment bundle.
Independent hosts need their own reviewed configuration and acceptance checks.
Existing package versions, checksums and historical evidence keep their original scope.

Credentials, private endpoints, invitations, account bindings, player profiles,
saves and raw logs/operational receipts remain private. Share invented examples
rather than real connection data when reporting a problem.
