using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnloadAllMagazines.Codebase;
using UnloadAllMagazines.Patches;

namespace UnloadAllMagazines
{
    [BepInPlugin("com.maschine.UnloadAllMagazines", "maschine-UnloadAllMagazines", PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginVersion = "2.2.0";

        public static ManualLogSource Log;

        public static ConfigEntry<bool> UnloadMagazines;
        public static ConfigEntry<bool> UnloadChamberedRounds;
        public static ConfigEntry<bool> UnpackAmmoPacks;
        public static bool AnythingEnabled
            => UnloadMagazines.Value || UnloadChamberedRounds.Value || UnpackAmmoPacks.Value;

        private void Awake()
        {
            Log = Logger;
            UnloadMagazines = Config.Bind("General", "UnloadMagazines", true,
                Tagged("Unload Magazines", 20,
                    "Empty every magazine in the container, including the ones loaded in weapons."));

            UnloadChamberedRounds = Config.Bind("General", "UnloadChamberedRounds", true,
                Tagged("Unload Chambered Rounds", 15,
                    "Also eject the round sitting in the barrel of every weapon in the container. "
                    + "The round is kept, not destroyed - it goes into whatever the weapon is lying "
                    + "in, the same way unloading a magazine works. Jammed weapons and anything you "
                    + "locked with the padlock are skipped."));

            UnpackAmmoPacks = Config.Bind("General", "UnpackAmmoPacks", false,
                Tagged("Unpack Ammo Packs", 10,
                    "Also unpack sealed ammo packs. Like the vanilla unload action this consumes the pack itself, "
                    + "and loose rounds take up far more room than the pack did - make sure you have the space. "
                    + "Packs you locked with the padlock are skipped."));
            Config.SettingChanged += (_, __) => UnloadAllMagazinesButtonPatch.RefreshButtons();

            new UnloadAllMagazinesButtonPatch().Enable();

            Log.LogInfo($"UnloadAllMagazines {PluginVersion} loaded.");
        }

        private static ConfigDescription Tagged(string displayName, int order, string description)
        {
            return new ConfigDescription(
                description,
                null,
                new ConfigurationManagerAttributes { DispName = displayName, Order = order });
        }
    }
}
