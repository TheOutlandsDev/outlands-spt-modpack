# The Outlands SPT 0.5.15-rc.1

A local Client + SelfHost release candidate assembled from the verified public
0.5.14 archive and reviewed server fixes. This source tree and the candidate ZIP
contain the same files. The candidate has not been published or deployed.

**Fence and Ref are available everywhere**, alongside each map's two configured
traders. Christmas and winter stay enabled through December 31, 2026; Halloween,
zombies, summoning and Scav War are disabled. The date hook fixes the native SPT
4.0.13 final-minute boundary. Event dates recur annually; this is not an automatic
January 2027 shutdown.

PMC wave tuning and the calendar both retain SPT's native IgnoreMaxBots policy.
The current Customs and standard Ground Zero host settings are included as
experimental presets. Four to eight simultaneous PMCs is a playtest target;
there is no new hard floor or cap guaranteeing that count. Contested Sites stays
outside this baseline. [Preset details](docs/SPAWN-PRESET.md).

## Install and verify

Supply your own legitimate **SPT 4.0.13 / EFT 0.16.9.40087** installation. The
pinned Fika versions remain Client 2.2.5, Server author release 2.2.4 (assembly
2.0.9), and Headless 1.4.13. Start **Start-Outlands.cmd** on Windows and choose:

- **Client:** 356 installation files, including the unchanged 351 managed human
  files. The unchanged 27 base pins and human fingerprint remain required.
- **SelfHost:** 2,510 installation files and 18 narrow seasonal/weather changes.
  Use a dedicated host folder and a separate Client folder for human play.

Read [installer instructions](installer/README.md) and [self-hosting](docs/SELF-HOSTING.md).
The installer previews, checks pinned bytes, requires closed game processes and
backs up profiles and overwritten files before applying. Keep its cache separate
from the game. Supply your own private networking, identity and credentials.

Third-party download/build pins and human files are unchanged. Game files,
private profiles, credentials and operational logs are excluded. MIT covers the
included authored code; third-party content keeps its own terms.

## Candidate validation

[VALIDATION.json](VALIDATION.json) records the current checks and their limits.
[RELEASE-CANDIDATE.json](RELEASE-CANDIDATE.json) identifies the reviewed baseline
and changed files. [Build provenance](installer/AUTHORED-BUILD-PROVENANCE.json)
links each changed DLL to source. [Build instructions](scripts/BUILDING.md) and
[acceptance plan](docs/TEST-PLAN.md) make the remaining checks repeatable.

Module tests, actual-DLL checks, full plan/payload verification and synthetic
PowerShell installer scenarios are separate from a fresh Windows install and
real shared raids. Windows first-connect, Customs/Ground Zero PMC combat,
performance, extraction/save and next-raid persistence remain acceptance tests.
Historical reports and [prior release notes](RELEASE-HISTORY-0.5.14.md) retain
their original scope and do not establish candidate acceptance.
