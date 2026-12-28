# Join the maintained Outlands SPT server

## Update a matching client

**Already on the host’s current setup?** Connect Tailscale and open **SPT Launcher**.
Select your usual profile. A missing `outlands.trader.tab-lifetime` UI fix alone
no longer blocks a player on the maintained server. Without the fix you may
still hit the post-raid trader tab problem.

**Need an update?** Close the game and launcher. Use the host-approved
**Play Outlands** shortcut for a compatible managed update. SPT Launcher
does not download or repair files. If the updater reports an incompatible
base, stop and check which build the host requires.

**Still seeing a client mismatch?** Send the maintainer the time of the
attempt and only the relevant FikaModHandler error in private. The maintainer
can compare missing, mismatched and unexpected plugins with the active rules.
Keep profile data, connection details and full logs private. Do not remove
required mods or copy DLLs from another release.

## Set up a new client

Request access through [Outlands Discord](https://discord.gg/cNqhhUdFW).
You need a legitimate copy of Escape from Tarkov and a separate working
**SPT 4.0.13 / EFT 0.16.9.40087** installation. The maintained server uses
**Fika Core 2.3.9** as of December 27. Obtain the matching private client
instructions and connection files from the maintainer before installing.

## Public 0.5.14 setup for matching groups

The following steps apply only if your host confirms **0.5.14 / Fika Core 2.2.5**.
For a server you run yourself, see the [SelfHost guide](SELF-HOSTING.md).

1. Confirm your host’s private connection and Tailscale requirements.
2. Get [Client + SelfHost 0.5.14](README.md#current-download). Extract the ZIP
   outside your game folders and close the game and launchers. Some bundled
   notes refer to 0.5.9. Use the 0.5.14 steps on this page.
3. Open **Start-Outlands-Client.cmd**. Choose **D** to download and check the
   required files. Enter the path to your separate compatible SPT installation.
4. Open the Client helper again and choose **I** to install. Check the target
   folder carefully. The installer asks you to type **INSTALL** to apply
   changes. To preview, continue without entering that word. Applied installs
   verify the payload and back up profiles and files that will be overwritten.
   Open the helper again and choose **V** to verify the installation.
5. Apply the approved connection setup in private. In the Client helper,
   **C** opens connection setup for the JSON from your host. Type **CONNECT**
   only after checking the preview and the target. Follow the maintainer's
   instructions for the updater profile. Keep both files private.
6. Connect Tailscale and close any open game or launcher processes. Open
   **Play Outlands** from the Windows desktop. A successful Client install
   creates that shortcut. The included shortcut installer also supports a
   matching existing Client setup. Play Outlands verifies the managed client,
   brings changed or missing files up to date, and opens SPT Launcher.

## Load your first shared raid

Use the account supplied or approved by your host. For the maintained Outlands
setup, select **Use Headless Host** in Fika. Start with a two-player Ground Zero
raid. Confirm both players load, then check extraction and inventory or quest
progress back at the menu. Start another raid to confirm the lobby and headless
host are ready for the next run.

A GitHub download and Discord membership give you access to the public files
and community. The maintainer approves hosted access separately.
