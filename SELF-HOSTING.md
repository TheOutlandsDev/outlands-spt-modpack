# Host your own Outlands SPT server

Use the **0.5.14 SelfHost** setup for an independent server and the matching
**0.5.14 Client** setup for players. Each installation needs a legitimate
compatible **SPT 4.0.13 / EFT 0.16.9.40087** base. The release pins Fika Core
**2.2.5**, Fika Server author release **2.2.4**, and Fika Headless **1.4.13**.
Independent operators arrange their own accounts, access and networking.

## Install the matching host and client

1. Get [Client + SelfHost 0.5.14](README.md#current-download). Extract the ZIP
   outside the game folders and close the game, launcher and any server
   processes for the installation you are preparing.
2. Open **Start-Outlands-SelfHost.cmd**. Choose **D** to download and check the
   required files. Point the helper at a dedicated compatible SPT folder for
   the server and headless role. Keep that folder separate from your human
   Client folder, even if both are on the same machine.
3. Open the helper again and choose **I**. Check the target folder. Continue
   without entering **INSTALL** to preview the changes, or type **INSTALL** to
   apply them. Open the helper again and use **V** to verify the installation.
4. Prepare your own player Client installation with **Start-Outlands-Client.cmd**.
   Have each player use that same Client release and supply their own compatible
   game base.

The [0.5.14 publication record](PUBLICATION-0.5.14.json) lists **2,509 SelfHost
files** and the package checksum. Its seasonal defaults are winter and
Christmas, with Halloween, infected spawns and Scav War disabled. Some bundled
guides still describe older versions or settings. Follow this page for 0.5.14.

The host kit includes dashboard and updater source, maintenance tools and Docker
references. The supplied packages include the original modules and managed
policies. If you change DLLs or managed settings, review and regenerate the
matching Client inventory and host policies before distributing your changes.

## Configure your private host

- Use your own server address, Fika headless identity and legitimate game
  installation. Configure the backend listener, advertised server URL and
  headless network settings for your environment. The package has four private
  host identity templates for your own settings. If you split the backend and
  headless across machines, each must advertise an address players can reach.
- Choose who can reach the backend and raid host. If using Tailscale, approve
  the relevant users and devices and limit access to the necessary services.
  Keep admin tools private and share the player connection profile only with
  approved players.
- Keep profiles, saves, server credentials and runtime data outside your public
  checkout. Back up profiles and configuration before changing versions.

Start the SPT backend first and confirm the expected mods load. Start the
headless client and check that Fika reports Ready. Then test a remote player's
connection, a shared Ground Zero raid, both players extracting, saved progress
and a second raid. Record the exact build and results when sharing a walkthrough.

[Fika headless setup](https://wiki.project-fika.com/advanced-features/headless-client/remote-headless-client) ·
[Tailscale device approval](https://tailscale.com/docs/features/access-control/device-management/device-approval) ·
[Tailscale access controls](https://tailscale.com/docs/features/access-control)
