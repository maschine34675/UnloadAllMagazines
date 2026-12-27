using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnloadAllMagazines.Codebase;
using UnloadAllMagazines.Patches;
#if SPT50
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
#endif

namespace UnloadAllMagazines
{
    [BepInPlugin("com.maschine.UnloadAllMagazines", "maschine-UnloadAllMagazines", PluginVersion)]
#if SPT50
    [BepInDependency("com.sptushonka.core", ">=5.0.0")]
    public class Plugin : BasePlugin
#else
    public class Plugin : BaseUnityPlugin
#endif
    {
        public const string PluginVersion = "3.0.0";

#if SPT50
        public static new ManualLogSource Log;
#else
        public static ManualLogSource Log;
#endif

        public static ConfigEntry<bool> UnloadMagazines;
        public static ConfigEntry<bool> UnloadChamberedRounds;
        public static ConfigEntry<bool> UnpackAmmoPacks;
        public static bool AnythingEnabled
            => UnloadMagazines.Value || UnloadChamberedRounds.Value || UnpackAmmoPacks.Value;

#if SPT50
        public override void Load()
        {
            Log = base.Log;
#else
        private void Awake()
        {
            Log = Logger;
#endif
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

#if SPT50
            ClassInjector.RegisterTypeInIl2Cpp<UnloadAllMagazinesButtonPatch.ButtonTooltip>();
#endif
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
