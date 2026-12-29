# OUTLANDS SPT · Co-op Tarkov against AI

[![Two players overlooking the snowy village on Woods at sunrise](videos/media/woods.jpg)](https://youtu.be/UAT6SpR1Ag0)

Play Escape from Tarkov with friends against AI in winter raids. OUTLANDS pairs a Windows player setup with a matching Fika server and headless host. Join the maintained squad with approval or run a private server for your own group.

**[Download Client + SelfHost 0.5.14](https://github.com/TheOutlandsDev/outlands-spt-modpack/raw/refs/heads/main/The-Outlands-SPT-0.5.14.zip)** · [Check the download](PUBLICATION-0.5.14.json) · [Watch the raids](#watch-the-raids)

**[Watch the Windows setup guide for 0.5.14 (3:17)](https://youtu.be/1yRBzH8Gy5M)**  
Jump to [joining a squad at 0:50](https://youtu.be/1yRBzH8Gy5M?t=50), [hosting your own server at 2:00](https://youtu.be/1yRBzH8Gy5M?t=120) or [testing your first raid at 2:40](https://youtu.be/1yRBzH8Gy5M?t=160).

## Playing on the maintained server · December 28, 2026

**Already set up with a matching client?** Connect Tailscale and open **SPT Launcher** directly. The server now accepts players with or without the optional trader tab fix. One Windows player passed the mod check and reached the menu this way. [What changed and how we tested it](SHARED-HOST-STATUS.md#december-27-direct-launcher-login).

**Joining for the first time or changing versions?** Ask the host for the matching private setup. The maintained server now uses Fika Core 2.3.9. The public 0.5.14 package uses Fika Core 2.2.5. SPT Launcher starts the game without installing missing mods. Use the [joining guide](JOIN-OUTLANDS.md) to choose the right path.

**Headless update · December 28** — The maintained host runs [Outlands Headless Compatibility 1.1.3](SHARED-HOST-STATUS.md#december-28-headless-compatibility-113). The fix handles Fika Headless's empty locale text during startup. Native registration and open logins passed. Existing matching players can use their normal SPT Launcher. Real raid and save acceptance remains pending.

**Hosted raid update · December 29** — Snow and mortars are enabled year-round. New Year’s is active through January 3 with Santa, Christmas and Frostbite off. Goons have one 10% roll per raid on every enabled normal map. Regular boss waves have a 50% roll. [Hosted settings and verification](SHARED-HOST-STATUS.md#december-29-winter-and-new-years).

**For maintainers:** [Release installer v3 and regression tests](scripts/release-v3/README.md) show how the hosted release process checks the optional trader UI rule before maintenance and again after installation. The public example runs offline with synthetic files.

## Start here

You need your own legitimate Escape from Tarkov installation and a separate, working **SPT 4.0.13 / EFT 0.16.9.40087** folder. The public 0.5.14 release uses **Fika Core 2.2.5**. Keep the retail game folder untouched. Extract the ZIP outside your game folders.

| What you want to do | Where to start |
| --- | --- |
| **[Join the maintained server](JOIN-OUTLANDS.md)** | Request access and confirm the client version with your host before installing. Your host supplies private connection files and Tailscale access. |
| **[Host a game for friends](SELF-HOSTING.md)** | Run `Start-Outlands-SelfHost.cmd` with a dedicated SPT folder. Keep your player Client separate. Each player needs a compatible copy and the matching Client. |
| **[Return for another raid](JOIN-OUTLANDS.md#update-a-matching-client)** | With a matching setup, connect Tailscale and open **SPT Launcher**. Use **Play Outlands** when your host requests an update. |

Use the online guides for **0.5.14**. Some notes inside the ZIP describe older builds. [0.5.15-rc.2](source-previews/0.5.15-rc.2/README.md) is a source preview. See the [shared-host checks](SHARED-HOST-STATUS.md) for tested scenarios and remaining checks.

## Watch the raids

| [Full Raids](https://www.youtube.com/playlist?list=PLegkel_OBITA) | [Sniper Highlights](https://www.youtube.com/playlist?list=PLE20A7szbYjk) | [Close Quarters Firefights](https://www.youtube.com/playlist?list=PLS41kVi9mYbg) |
| :---: | :---: | :---: |
| [![Woods airdrop fight beside the red smoke](videos/media/raid-09.jpg)](https://www.youtube.com/playlist?list=PLegkel_OBITA) | [![Ded Claus in the M200 thermal sight on Woods](videos/media/raid-10.jpg)](https://www.youtube.com/playlist?list=PLE20A7szbYjk) | [![An AEK-973 fight at one metre on the Reserve stairs](videos/media/raid-12.jpg)](https://www.youtube.com/playlist?list=PLS41kVi9mYbg) |
| Follow a squad from first contact to extract. | Spot a thermal signature between the pines. | See who gets the first shot on the stairs. |

[Browse episodes by map](videos/README.md) · [Subscribe to TheOutlandsDev](https://www.youtube.com/@TheOutlandsDev?sub_confirmation=1)

## Current download

**[Download Client + SelfHost 0.5.14](https://github.com/TheOutlandsDev/outlands-spt-modpack/raw/refs/heads/main/The-Outlands-SPT-0.5.14.zip)**

The public 0.5.14 download reproduces the **2026.10.24.3** baseline with
**351 human managed files and 27 verified base files**. Its
[compatibility record](HOSTED-COMPATIBILITY.json) describes that release.
Confirm the current client generation with your host before installing.

1. Supply your own legitimate **SPT 4.0.13 / EFT 0.16.9.40087** installation.
2. Extract the download outside your game folder. Players run
   **Start-Outlands-Client.cmd**; independent hosts run **Start-Outlands-SelfHost.cmd**
   in a separate dedicated host installation. Follow the current [Client guide](JOIN-OUTLANDS.md)
   or [SelfHost guide](SELF-HOSTING.md).
3. Get the matching private setup from your host. For a compatible managed
   update, close the game and launcher and use **Play Outlands**. For normal
   sessions with a matching client, open **SPT Launcher** directly.

> **Correction for the 0.5.14 ZIP.** Some bundled guides still refer to 0.5.9,
> earlier seasonal settings, or 2,508 SelfHost files. Use the current online
> guides above and the [0.5.14 publication record](PUBLICATION-0.5.14.json).
> The published archive and its checksum remain valid.

For a group running 0.5.14, start with the 0.5.14 Client installer.
If your updater reports an incompatible base, check with the host. The installer backs up profiles and overwritten files,
quarantines recognized older-release leftovers and stops on unknown DLLs.

Client installs **356 files**; SelfHost installs **2509**. The installer downloads
pinned author payloads and builds five WTT DLLs from pinned source. Those exact
builds now run on node-01. No manual mod imports or global SDK are required.
The current 0.5.14 installer includes **Play Outlands 1.4.0** for individual-file sync. Original source/tests are included.
[The separate bootstrap](https://github.com/TheOutlandsDev/outlands-spt-modpack/raw/refs/heads/main/Play-Outlands-Public-1.4.0.zip)
requires a matching base installation and the host's private profile. Use its desktop shortcut to sync a compatible managed client. It downloads only changed/missing managed files from the host before opening SPT Launcher; unchanged clients download no mod payloads.

Christmas/winter settings, balanced AI waves, Scav War-off faction rules, and
remote quest acceptance with local-only turn-ins are preserved. A live content calendar rotates hotspots and seven theme bonuses while Christmas stays active daily. Infected AI loyalty/revenge guards are now included for all players and the headless host. Daily announced
maintenance remains 5 AM Eastern and waits for raids to finish. Independent
hosts supply their own approved Tailscale access, addresses and headless identity.

The ZIP contains the complete current installer, host-kit source, docs and tests.
**Use its matching lock and instructions.** The browsable legacy installer folders,
0.4.0 release, earlier source overlay and 1.2.0 bootstrap are historical snapshots;
they do not represent this active baseline.

Every independent staged file was hash/size checked, installation/backup/refusal
fixtures passed, and a separate SelfHost backend started successfully. A fresh
Windows install, first-connect asset transfer, and a two-player **Ground Zero**
raid with extraction/save and a second raid remain to be tested.

Retail/base SPT files, saves, credentials and private connection data are excluded.
Original Outlands code is MIT. One existing repaired **MIT Flea Simulator** DLL is
included with its corresponding source and full upstream notice; other vendor
payloads are fetched from pinned author sources and retain their authors' terms.
Do not redistribute the assembled cache/game/mod folder.

[Checksums](SHA256SUMS) · [Publication record](PUBLICATION-0.5.14.json) ·
[Earlier release history](https://github.com/TheOutlandsDev/outlands-spt-modpack/releases)

## Hosted play and resource priority — November 16, 2026

A real two-player session confirmed player detection and automatic CPU priority
for both the SPT backend and Fika headless container. Raid telemetry reported two
players and a connected headless host in raid. The owner reported that SPT and
BO2 both played very well. [Read the dated results and remaining checks](SHARED-HOST-STATUS.md).

The shared-host governor is maintained separately; it is not added to the stable
Client/SelfHost ZIP by this documentation update. This session does not complete
the specific fresh-install, candidate, extraction/save or second-raid checklist.

## Reviewed source updates — November 16, 2026

The [reviewed source index](reviewed/README.md) contains the exact **0.5.15-rc.1**
candidate source and ZIP, its later isolated-backend evidence, and the newer
[headless stability source](reviewed/host-stability/README.md). The candidate
includes Fence and Ref everywhere, native PMC cap-policy preservation and the
complete December 31 seasonal boundary. The separate host source includes the
November 13 memory/automatic-GC, render-lifecycle and notification-log fixes.

The stable complete Client/SelfHost download remains **0.5.14**. The candidate
has not passed fresh Windows and shared-raid acceptance. Its frozen installer
does not install the three later host fixes; their source, prerequisites and
manual host-role integration requirements are documented separately. No human
client file update or live server restart is performed by this source sync.

## Christmas and winter — 0.5.14

Halloween, zombies, summoning and Halloween hostility replacement are disabled.
Christmas is active across the year with winter weather. The frozen build's native
Santa/gifts, festive gear/loot, hideout Christmas tree, dancing trees, Runddans and
Christmas BTR skin are enabled. Native per-map Santa chances remain; an encounter
is not guaranteed. Labs requires its normal access card again.

Live Content 1.3.0 keeps all map and forecast infection at zero, uses winter squad
challenges and preserves normal Scav/PMC relationships. Scav War stays off. The
balanced reinforcement schedule, population caps, diagnostics and daily maintenance
remain. This removes the Halloween hostility override but does not establish that
the reported AI engagement problem is fixed. Rendering and real combat need a raid.

The complete matching Client/SelfHost download is 0.5.14. Its SelfHost DLL/settings
and semantic seasonal/weather patches match the hosted preset; all 351 human files,
27 base pins and the human release fingerprint are unchanged. Existing players close
game/launcher and use Play Outlands. Existing SelfHost operators stop services and
apply the full matching package with backups; exact prior Outlands seasonal values
are recognized, while unknown custom settings refuse. [Seasonal checks](SEASONAL-CHECKS.json).

## Prior Scav War and reinforcement update — 0.5.13

Scav War is now off on the hosted server. Scavs keep normal faction relationships
and remain hostile to infected AI. Infected-kill reputation protection stays active.
Small Scav groups use existing map zones in four-minute reinforcement windows:
six waves through minute 24 on larger maps, three on Ground Zero, two on Factory,
and none on Labs. The increased population caps and PMC patrol schedule remain.

The authoritative headless process removes the selected SAIN preset's distant
AI-versus-AI vision/hearing limits in memory. Human preset files, aim and damage
stay unchanged. New aggregate diagnostics show movement, visible/shootable targets,
weapon readiness, ammunition and native weapon-shot events. A target is not proof
of shooting; a shot event is not proof of a hit. The reported standing/non-firing
AI root cause remains unconfirmed, and a new raid must verify behavior/performance.

The complete matching SelfHost includes the three updated authored DLLs, settings, enabled diagnostics configuration
and fixed headless CRC policy. All 351 managed human files, 27 base pins and the
human release fingerprint remain unchanged. Close game/launcher and use Play
Outlands after deployment. [Combat checks](COMBAT-CHECKS.json) ·
[Wave schedule and host instructions](SPAWN-PRESET.md).

## Prior increased AI population — 0.5.12


Large-map limits gain six AI slots (Reserve and Interchange 34→40), with larger
minimum Scav groups and PMC opening patrols. Reinforcements are more reliable
and arrive up to two minutes earlier, while retaining late-raid coverage.
The module now tunes SPT's actual configured PMC waves as well as map data.
Existing raider chances, difficulty, Halloween, Scav War and economy are preserved.
All 351 human managed files and 27 base pins remain unchanged. Close the game
and launcher and use Play Outlands after activation to refresh cached map data.

SelfHost 0.5.12 includes the matching population DLL/config. Two isolated backend
starts, actual locations HTTP responses, 1,529 cross-build checks and 231 policy
checks passed. More AI is configured; player-visible combat and performance at
the new density still need a raid test. [Details](SPAWN-PRESET.md) ·
[Current population checks](POPULATION-CHECKS.json).

## Prior checkpoint coverage and extracted guide links — 0.5.11

Future maintenance checkpoints now explicitly include four remaining original
server modules: AI population tuning, open Scav transits, minimal hardcore and
prestige requirements. This protects their existing DLLs during recovery; it
does not change the DLLs or gameplay. Existing checkpoints are not rewritten or
retroactively expanded. The native warning archive stays private.

The extracted package README now opens its included guides correctly, points
to the internal package checksum list and links to the online publication record.
The GitHub README keeps its repository-relative links. Every local Markdown
target in the assembled ZIP is checked before the archive is accepted.

This is host-tool source and documentation only. All 86 game-installer files,
the owner layer, download plan, installation lock, plugin policies and human
files remain the frozen 0.5.9 baseline. The complete download is version 0.5.11;
its installer still reports gameplay payload 0.5.9. Existing players keep using
Play Outlands; no client update or game restart is needed for these changes.

See [current downtime checks](DOWNTIME-CHECKS.json). The dated seven-day, ritual,
headless-fix and post-raid reports retain their original scope. The previous
Ground Zero/Customs review found about 59.5 median headless FPS, remaining
159–319 ms hitches of unproven cause, and two Fika inventory failures/resync
requests with no visible inventory problems reported by the player. It cannot
prove native animation warnings disappeared because those logs were pruned.
Fresh Windows installation and shared two-player Ground Zero acceptance remain
separate tests; this maintenance release does not claim either one passed.

## Recovery rehearsal — 2026-10-26

The existing 325-file saved-state checkpoint restored over a separately verified
2,504-file pinned baseline. Two network-isolated backend cold starts passed in
27.97 and 25.89 seconds, preserving all 11 saved profile records’ inventory,
quest, skill, standing and hideout data. Production game containers kept their
identities/start times. This did not create a fresh production checkpoint.

Raw live profile files were not all byte-identical: one headless hideout timer
advanced during its existing background save, reproduced after the isolated
test ended. Its gameplay fields were unchanged; the other 190 files stayed
byte-identical. The rehearsal used no live profile mount, hardlink or probe
write. The four-module coverage fix protects future checkpoints; it does not
expand the tested older checkpoint. Manual encrypted recovery preparation
passed locally, while the previous Drive copy remains unchanged.
[Exact evidence and limits](RECOVERY-CHECKS-2026-10-26.json).

## Prior native warning retention and post-raid review — 0.5.10

The host maintenance tools now preserve a private, bounded copy of native error
logs before Fika prunes old sessions. Up to eight sessions retain two error files
each, with the last 512 KiB per file: at most 8 MiB of log payload plus bounded
metadata. Truncated files are marked. Original logs remain read only; the copies
are never served by the player dashboard or included in GitHub. This is local
diagnostic evidence, not an off-node backup or an inventory/gameplay repair.

This is a host-tool source update. The included game installer and all game/mod
payloads remain the frozen 0.5.9 baseline. No client file, DLL, plugin CRC, spawn
setting or profile changes. Existing matching players keep using Play Outlands;
no client update or game restart is needed for this change. Self-host operators
update the included maintenance source together after reviewing the host guide.

Two later headless raids measured about 59.5 FPS during established busy play:
Ground Zero 59.48 and Customs 59.51 median. No frame of one second or longer was
observed during established play. Smaller 159–319 ms hitches remain; their cause
is unproven. Loading and initial activation are reported separately. The guard
counter reached 16 and 23 with zero policy errors. Native error logs from those
raids had already been pruned, so absence of animation warnings is unverified.

Two Fika inventory errors produced failure/resync requests. The player reported
no visible inventory problems; a resync request alone does not prove recovery.
See [the aggregate raid review](POST-0.4-RAID-REVIEW.json),
[native warning retention](NATIVE-LOG-RETENTION.md) and the current
[host-tool checks](HOST-TOOLS-CHECKS.json). The older dated acceptance records
remain historical evidence. Fresh Windows installation and a shared two-player
Ground Zero acceptance run are still separate tests.

## Prior headless animation guard and hitch diagnostics — 0.5.9

Outlands Headless Raid Diagnostics 0.4.0 skips cosmetic patrol animation checks
only for Fika headless bots and adds bounded timings around bot loading and
activation. It does not suppress warnings or replace animation callbacks. The
matching SelfHost contains the same DLL and headless plugin
validation policy. Human client files are unchanged: 351 managed files and 27
base pins. Existing matching players continue using Play Outlands.

The earlier large frame hitch occurred near spawning, which establishes timing
correlation rather than a confirmed cause. New timings are intended to identify
which work coincides with another hitch. Animation guard behavior, gunplay and frame
performance still require a new raid; this release does not claim all hitches
are fixed. No spawn, difficulty, economy or player profile changes are included.

The cultist summoning ritual stays disabled. Zombies, Halloween, Scav War,
rotating encounters, loot bonuses and optional squad challenges remain enabled.
See [the current host checks](HOST-FIX-CHECKS.json).

The dated seven-day event/recovery report belongs to 0.5.7. RITUAL-CHECKS.json
belongs to 0.5.8. Those are retained historical evidence; neither full rehearsal
was repeated for this host-only update. Fresh Windows installation and the shared
Ground Zero acceptance test remain pending.

## Current file synchronization

[Download Play Outlands 1.4.0](https://github.com/TheOutlandsDev/outlands-spt-modpack/raw/refs/heads/main/Play-Outlands-Public-1.4.0.zip) · [Sync source and self-host update](https://github.com/TheOutlandsDev/outlands-spt-modpack/raw/refs/heads/main/Outlands-File-Sync-1.4.0-Source.zip)

Updater engine 1.2.0 compares the 351 approved client files with the host's
versioned manifest, downloads only missing/different files over Tailscale, verifies
SHA-256, backs up changed originals, and blocks launch on failure. Verified file
downloads survive retries. All 27 frozen base dependencies are checked. Raw
runtime paths, profiles, personal settings and server/headless files never route.
The hosted gameplay baseline is still 2026.10.24.3; this changes the transport,
not gameplay. The current complete Client/SelfHost 0.5.14 download includes the increased population preset. Existing 0.5.1 clients update through Play Outlands.
Self-host operators apply the source update using FILE-SYNC.md, publish their
reviewed inventory and rebuild only the dashboard. Old full-pack updaters remain
supported. A real Windows first-run test and shared raid remain outstanding.

## Moderate AI population

The earlier 0.5.2 spawn preset added four AI slots on larger maps and two on Factory/Ground Zero, plus
one extra regular Scav per eligible wave where group caps allow. Existing PMC
chances and timing stay unchanged. That spawn preset alone preserved difficulty, bosses, zombie
density, loot and client DLLs. The earlier 0.5.3 insurance fix changed one client DLL. That earlier release kept Scav War on; the current 0.5.13 host policy turns it off.
[Exact preset and host instructions](SPAWN-PRESET.md). Caps are ceilings, not a
guarantee of the number alive. This server-side preset is active on node-01 after a backed-up idle
restart; players relaunch afterward to refresh cached raid settings.

## AI and insurance fixes

Client/SelfHost 0.5.9 contains the corrected headless map-limit lookup, 350m
AI activation range and Remote Quests 1.0.3 insurance skip. Players upgrading from before 0.5.3 close the game/launcher and use Play Outlands
to obtain that earlier client fix. This portal release changes no client files.
[Details, tests and remaining raid checks](AI-AND-INSURANCE.md).

## Automatic client update instructions

Client/SelfHost 0.5.9 includes durable in-game update notices, a dashboard reminder
and release-aware admission for stale running games. Close game and launcher and
run Play Outlands before playing after activation. [Behavior, limits and tests](CLIENT-UPDATES.md).

## Prior raid diagnostics and recovery — 0.5.8

The earlier 0.5.8 SelfHost used the headless diagnostics 0.3.0 baseline,
configuration and fixed validation policy. All 351 managed player files and 27
base verification hashes remain unchanged. Matching players use Play Outlands.
The host-kit includes read-only raid metrics, bounded logs and manual encrypted
backup/restore tools. [Details and tested limits](DIAGNOSTICS-AND-RECOVERY.md).

## Player setup and Hub integration — 0.5.8

The host-kit now includes the read-only `/play/` player page and a native Homepage
link-bundle generator for an existing private Hub. The page separates the first
complete Client install from normal Play Outlands updates. Current join,
SelfHost, video and redistribution guides are aligned with this release.
[Player guide](JOIN-OUTLANDS.md) · [SelfHost](SELF-HOSTING.md) ·
[Hub integration](HUB-INTEGRATION.md). The maintained Hub now has four SPT cards in Game Operations, preserving all
33 earlier apps. [Deployment evidence and remaining tests](https://github.com/TheOutlandsDev/outlands-spt-modpack/blob/main/HUB-DEPLOYMENT.json).
Independent hosts apply their own integration separately.

## Rotating operations — 0.5.8

Four weekly campaign phases, distinct daily encounter bonuses, primary/secondary
hotspot briefings and an interactive seven-day forecast are active. Optional squad
challenges are self assessed. Loot chance bonuses stay within 5%; bot caps and
human client hashes are unchanged. [Exact behavior and remaining tests](OPERATIONS.md).


## Ritual disabled — 0.5.8

The cultist summoning ritual is disabled. Halloween, infected AI, autumn,
Scav War, rotating hotspots, loot bonuses and optional squad challenges stay
enabled. This changes one base server setting and the host helper default;
the 351 managed client files and 27 base pins stay unchanged. The dashboard
also recognizes Reserve's native `RezervBase` map name in raid diagnostics.

Existing matching players continue using Play Outlands. Independent hosts
stop the game, launcher, server and headless client, back up, then run the
matching SelfHost installer to apply the preset. The installer preserves
verified configuration backups and refuses conflicting custom settings.
See [the narrow release checks](RITUAL-CHECKS.json).

The seven-day event/recovery rehearsal below was performed for 0.5.7 on
2026-10-25. It remains prior-build evidence; the full rehearsal was not repeated
for this one-setting update. The event DLL and calendar settings are unchanged.

## Offline event and recovery rehearsal — prior 0.5.7 build

All seven event days passed against isolated actual SPT backends across all 12 map
variants. The latest 324-file local checkpoint passed two backend cold starts with
profile inventory/quest/skill/standing data intact and Live Content 1.1.0 restored.
The rehearsal passed 7,604 assertions and changed no production files or services.
[Method, per-day results and remaining gameplay tests](REHEARSAL-RESULTS.json).
The frozen 0.5.7 download is unchanged; these later results update this root status.
Fresh Windows install, shared raid combat, extraction/saves and a physical host
reboot remain untested. Google Drive copies remain manual snapshots.
