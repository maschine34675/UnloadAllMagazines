Overview



Originally, this was part of my debugging tools, but I found it so useful during normal gameplay that I spun it off from it.

It adds a simple button that unloads all magazines in stash, including those loaded in weapons.

The ammo gets dumped in the same way as the regular unload action -> same container the magazine is in, if not possible (because it’s in a magcase) the parent container.

Since 2.2.0 the button also ejects the round left in the barrel of each weapon. It can additionally unpack sealed ammo packs, which is off by default. See Configuration below.



Configuration



All three options live under General in the F12 menu (BepInEx ConfigurationManager) or in
BepInEx/config/com.maschine.UnloadAllMagazines.cfg.

UnloadMagazines (default: on)
Empty every magazine in the container, including the ones loaded in weapons. This is the original behaviour of the mod.

UnloadChamberedRounds (default: on)
Also eject the round sitting in the barrel of every weapon in the container, including weapons inside cases and underbarrel grenade launchers. The round is kept, not destroyed — the same thing the in-raid "Unload chamber" keybind does — and it lands in whatever the weapon is lying in, just like the ammo from a magazine does. Jammed weapons are skipped, because the game refuses to pull a round out of one; so is the RShG-2, which has no regular way to unload at all.

UnpackAmmoPacks (default: off)
Also unpack sealed ammo packs. This uses the same call as the vanilla "Unload ammo" context menu entry, which means the empty pack is consumed exactly like it is in vanilla. Loose rounds take up considerably more room than the pack did, so make sure there is space before running it on a full stash.

Turning all of them off hides the button. Toggling any of them applies immediately, no need to reopen the window.

The tooltip and the result notification follow whatever is enabled, so you can tell at a glance which mode the button is in.



Notes



Items you locked with the padlock are left alone, and so is anything a locked item counts as part of — a locked weapon protects its magazine, for instance. The mod mirrors the game's own rule here, so it skips exactly what the game would refuse, and reports how many in the notification.

If the game refuses to unload a magazine — usually because there is no room left for that calibre — the mod leaves the remaining magazines alone and tells you. Chambered rounds and ammo packs, if enabled, are still attempted. It deliberately does not push on through the other magazines: running out of room mid-magazine is what leaves a magazine half empty, and a magazine left holding several separate ammo stacks can make the profile refuse to load on the next start. That is a server-side flaw the mod can trigger but not prevent, so it stops early and names such a magazine in the BepInEx log.

Revolvers and the MSGL are left alone. Their rounds sit in the cylinder, which the game treats differently from a normal magazine and offers no unload action for — before 2.2.0 the mod tried anyway and reported a failure on every press.



SPT version



Version 3.0.0 is for SPT 5.0 and does not run on older versions. For SPT 4.1 use version 2.2.1.
Settings and the config file are the same as in 2.2.1.

The source still builds for SPT 4.1 too; only the SPT 5.0 build is released.



Installation



As usual, unzip to your SPT folder
