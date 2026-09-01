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

A single item the game refuses to unload (no room for that calibre, for instance) no longer stops the whole run; the rest still gets processed and the notification says how many were skipped.

Revolvers and the MSGL are left alone. Their rounds sit in the cylinder, which the game treats differently from a normal magazine and offers no unload action for — before 2.2.0 the mod tried anyway and reported a failure on every press.



Installation



As usual, unzip to your SPT folder
