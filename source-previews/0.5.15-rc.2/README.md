# Outlands SPT 0.5.15-rc.2 source preview

Selected original modules from 0.5.15-rc.2 for SPT 4.0.13, EFT 0.16.9.40087
and Fika 2.2.5. This preview contains source, project files, an AI preset,
and offline checks. The full RC2 installer is still under review. For playable
Client and SelfHost packages, see the [stable 0.5.14 download](../../README.md#current-download).

| Component | Changes in the candidate |
| --- | --- |
| [Prestige Requirements](PrestigeRequirements/) | Six server tier checks use PMC level and exact ruble totals in the stash and its containers. |
| [Remote Quests 1.0.4](RemoteQuests/) | Shows the exact stash ruble total for prestige while preserving ordinary quest item counts. |
| [Flea Payout Logging](FleaPayoutLogging/) | Reports the native flea payout queue result in server diagnostics. It observes the existing payout call. |
| [AI Population Tuning](AiPopulationTuning/) | Includes the candidate's map population preset and offline policy checks. |

## Development checks

Build against a separately obtained, compatible SPT installation. Keep generated
files in a temporary workspace or outside the checkout. The server project
references use the SPT server assembly directory for `OutlandsSptRoot` and
the parent installation directory for `SptRoot`.

```text
dotnet build FleaPayoutLogging/Outlands.FleaPayoutLogging.csproj -p:OutlandsSptRoot=<spt-server-assembly-directory>
dotnet run --project PrestigeRequirements/tests/Codex.PrestigeRequirements.Tests.csproj -p:OutlandsSptRoot=<spt-server-assembly-directory>
dotnet run --project AiPopulationTuning/tests/PopulationTests.csproj -p:SptRoot=<spt-installation-directory> -- <spt-installation-directory> AiPopulationTuning/config/config.json
python3 RemoteQuests/build.py --runtime <compatible-game-folder> --sdk-root <sdk-9.0.316-directory> --dotnet <dotnet-9-host> --output <temporary-output-directory>
```

The server builds and six prestige tier checks passed locally. The AI harness
passed 231 checks against compatible local data. The Remote Quests build
checked pinned assembly contracts, stub UI, and Harmony hooks. Flea Payout
Logging was compile-checked. Clean Windows installation, connected-player UI,
in-game flea payouts, raid extraction and save persistence remain pending for
the candidate.

Verify the source inventory with `sha256sum --strict --check SHA256SUMS`.

The [MIT license](LICENSE) covers the original source here. Use your own
legitimate game installation and dependencies.
