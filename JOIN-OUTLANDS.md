# Join the maintained Outlands SPT server

Use the **0.5.14 Client** setup on Windows. You need your own legitimate copy of
Escape from Tarkov and a separate, working **SPT 4.0.13 / EFT 0.16.9.40087**
installation. Outlands pins Fika Core to **2.2.5**. For a server you run yourself,
see the [SelfHost guide](SELF-HOSTING.md).

## Set up a new client

1. Request SPT access in [Outlands Discord](https://discord.gg/cNqhhUdFW).
   The maintainer approves access and privately supplies the necessary
   [Tailscale](https://tailscale.com/download) access and connection files.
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

## Update a matching client

Use **Play Outlands** for subsequent sessions. If it reports a missing profile,
contact the maintainer. If it reports an old or incompatible base, return to
the 0.5.14 Client installer with a supported SPT copy. Unknown DLLs and failed
integrity checks need review before you proceed. Keep private connection
details, profile data, access screenshots and full logs out of public issues.

## Load your first shared raid

Use the account supplied or approved by your host. For the maintained Outlands
setup, select **Use Headless Host** in Fika. Start with a two-player Ground Zero
raid. Confirm both players load, then check extraction and inventory or quest
progress back at the menu. Start another raid to confirm the lobby and headless
host are ready for the next run.

A GitHub download and Discord membership give you access to the public files
and community. The maintainer approves hosted access separately.
