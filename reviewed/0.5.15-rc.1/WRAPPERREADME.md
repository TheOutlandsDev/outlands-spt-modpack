# Reviewed 0.5.15-rc.1 snapshot

Reviewed publication snapshot dated **November 16, 2026**. This is a release
candidate for review; **the stable public download remains 0.5.14**. This snapshot
does not promote a stable release or claim release readiness.

The [package source](package/README.md) contains exactly the 376 files frozen on
November 10. The [matching candidate ZIP](The-Outlands-SPT-0.5.15-rc.1.zip) has the
same paths and bytes. Its SHA-256 remains:

```text
c8b65962036c3cca4b3936e7927afe8fe7e627cc7f047cea6615d471a6422873
```

The package includes Ref everywhere alongside Fence, the reviewed PMC cap-policy
fixes and experimental Customs/Ground Zero presets, Christmas/winter settings,
and the SPT seasonal final-minute boundary fix. Four to eight concurrent PMCs is
a playtest target, not a guaranteed spawn floor or cap. Contested Sites is excluded.

The newer November 13 notification, render and automatic-GC host fixes are
**not installed by this frozen candidate**. Their separately reviewed source and
operator instructions belong in [host stability](../host-stability/README.md).
Do not mix that source into this package or replace its payload without creating
and reviewing a new version with matching hashes and role policies.

[Isolated backend boot](ISOLATED-BOOT.md) and its
[aggregate results](ISOLATED-BOOT-RESULTS.json) record the later successful native
Linux backend check. No headless game client or player joined that test. Fresh
Windows installation/shortcuts/first connection and shared Customs/Ground Zero
raids remain pending, including combat, performance, extraction/save and next-raid
persistence. Follow the [acceptance plan](package/docs/TEST-PLAN.md).

Package README files and validation receipts retain their historical preparation
status. References inside them to a local, unpublished candidate describe that
frozen November 10 record. This wrapper supplies the November 16 publication
context without rewriting the original evidence. The boot aggregate also retains
its original historical publication/deployment fields. The copied boot report
changes only its relative acceptance-plan link to the new `package/` location;
the aggregate JSON and original local evidence are unchanged.

[Snapshot manifest](SNAPSHOT-MANIFEST.json) records every package file and the
unchanged archive. [Privacy checks](PRIVACY-CHECKS.json) describe the bounded scan.
[SHA256SUMS](SHA256SUMS) covers this staged snapshot except the checksum file
itself. Build and verification commands are in the [reviewed-source index](../README.md).

Supply your own legitimate compatible game/SPT installation. Game libraries,
profiles, credentials and raw operational logs are excluded. Authored code retains
its MIT license; third-party downloads and the named licensed-source exception
retain their existing notices and terms.
