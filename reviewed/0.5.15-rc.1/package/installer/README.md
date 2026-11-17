# The Outlands SPT 0.5.15-rc.1 installer

This is a local release candidate, not a published stable release. Supply a
legitimate SPT 4.0.13 / EFT 0.16.9.40087 installation. Pinned versions: Fika Client
2.2.5, Fika Server author release 2.2.4 (assembly 2.0.9), Headless 1.4.13.

Run Start-Outlands.cmd on Windows. Keep the extracted package and download cache
outside the game folder. Choose Client for human play or SelfHost for a dedicated
headless/server folder. Use separate folders even on the same PC.

Client installs 356 files: the unchanged 351 managed human files plus Fika Core
and four mod patchers. It omits headless-only plugins, server mods and personal
BepInEx settings. The unchanged 27 base verification pins remain prerequisites.
SelfHost installs 2,510 files, including the same human baseline, host plugins,
server modules, bundles and sanitized host templates. It applies 18 narrow
seasonal/weather changes without redistributing whole game config documents.

Fence and Ref are always available, plus each map's two configured traders.
Christmas/winter are enabled; Halloween, zombies, summoning and Scav War are off.
The date hook preserves the full final day of December. Dates are annual and
need operator changes if a January 2027 end is desired. Experimental Customs and
Ground Zero presets target better PMC presence; 4–8 concurrent PMCs is not
software-enforced. Contested Sites is excluded.

Downloads use the unchanged pinned author sources. Five WTT DLLs compile from
pinned author sources using a portable SDK; provide the compatible game root
when prompted. Missing files or hashes block installation. The existing repaired
MIT Flea Simulator exception retains source and upstream license. Do not share
assembled third-party payloads without permission under their respective terms.

Installation previews first. Apply requires closed game, launcher, server and
headless processes; verifies dependencies and payload; backs up profiles and
all overwrite candidates; quarantines only exact recognized obsolete files;
and copies verified bytes. Unknown/modified extra DLLs and custom gameplay drift
block installation. Preserve backups and use Verify after installation.

Configure private values using [PLAYING.md](PLAYING.md). Independent operators
supply their own host identities, profiles, API keys and networking. Hosted
Outlands access requires the operator's approval and private profile. Existing
matching humans retain their file hashes; close game/launcher and reopen Play
Outlands after a host update to refresh cached map data.

[Current validation](VALIDATION.json), [plan](download-plan.json),
[lock](setup-lock.json), [authored build provenance](AUTHORED-BUILD-PROVENANCE.json),
[attribution](THIRD-PARTY-NOTICES.md). Synthetic installer fixtures do not prove
Windows shortcuts, remote asset transfer or shared extraction/save persistence.
