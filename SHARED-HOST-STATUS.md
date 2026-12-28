# Shared game-host status

Reviewed December 27, 2026. Each entry describes the service on that date.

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
