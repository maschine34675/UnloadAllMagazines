using Comfort.Common;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using EFT.Utilities;
using HarmonyLib;
#if SPT50
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Attributes;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnloadAllMagazines.Patches
{
    internal class UnloadAllMagazinesButtonPatch : ModulePatch
    {
        private const string ButtonName = "UnloadAllMagazinesButton";
        private static readonly List<GameObject> _buttons = new List<GameObject>();
        private static bool _running;

#if !SPT50
        private static readonly FieldInfo _fieldController =
            AccessTools.Field(typeof(GridSortPanel), "_controller");
        private static readonly FieldInfo _fieldStash =
            AccessTools.Field(typeof(GridSortPanel), "_item");
#endif

        protected override MethodBase GetTargetMethod()
            => AccessTools.Method(typeof(GridSortPanel), "Show");

        [PatchPostfix]
        static void Postfix(GridSortPanel __instance)
        {
            var sortButton = __instance._button;
            var parent = sortButton.transform.parent;

            var existing = parent.Find(ButtonName);
            GameObject go;

            if (existing == null)
            {
                go = UnityEngine.Object.Instantiate(sortButton.gameObject, parent);
                go.name = ButtonName;
                go.transform.SetSiblingIndex(sortButton.transform.GetSiblingIndex());

                var sprite = ResourcesCache.Pop<Sprite>("Characteristics/Icons/UnloadAmmo");
                var label = go.GetComponentInChildren<TextMeshProUGUI>();

                if (sprite != null)
                {
                    foreach (var img in go.GetComponentsInChildren<Image>())
                    {
                        if (img.gameObject != go && img.sprite != null)
                        {
                            img.sprite = sprite;
                            img.preserveAspect = true;
                            break;
                        }
                    }
                    if (label != null)
                        label.text = string.Empty;
                }
                else
                {
                    if (label != null)
                        label.text = "MAG";
                }
            }
            else
            {
                go = existing.gameObject;
            }
            var tooltip = go.GetComponent<ButtonTooltip>();
            if (tooltip == null)
                tooltip = go.AddComponent<ButtonTooltip>();
            tooltip.TextProvider = DescribeAction;

            var unloadButton = go.GetComponent<Button>();

            PruneButtons();
            if (!_buttons.Contains(go))
                _buttons.Add(go);

            go.SetActive(Plugin.AnythingEnabled);
            unloadButton.interactable = !_running;

            unloadButton.onClick.RemoveAllListeners();
            var panel = __instance;
#if SPT50
            unloadButton.onClick.AddListener(new Action(() => OnClick(panel, unloadButton)));
#else
            unloadButton.onClick.AddListener(() => OnClick(panel, unloadButton));
#endif
        }
        internal static void RefreshButtons()
        {
            PruneButtons();
            foreach (var button in _buttons)
                button.SetActive(Plugin.AnythingEnabled);
        }
        static void PruneButtons()
        {
            for (int i = _buttons.Count - 1; i >= 0; i--)
                if (_buttons[i] == null)
                    _buttons.RemoveAt(i);
        }

        static void OnClick(GridSortPanel panel, Button button)
        {
#if SPT50
            var controller = panel._controller;
            var stash      = panel._item;
#else
            var controller = _fieldController.GetValue(panel) as InventoryController;
            var stash      = _fieldStash.GetValue(panel) as CompoundItem;
#endif

            if (controller == null || stash == null)
            {
                Plugin.Log.LogWarning("Inventory not opened.");
                return;
            }

            if (!Plugin.AnythingEnabled)
            {
                NotificationManager.DisplayWarningNotification(
                    "Every unload option is disabled in the mod settings.",
                    ENotificationDurationType.Default);
                return;
            }

            if (_running)
            {
                NotificationManager.DisplayWarningNotification(
                    "Already unloading.",
                    ENotificationDurationType.Default);
                return;
            }

            RunUnload(controller, stash, button);
        }
        static async void RunUnload(InventoryController controller, CompoundItem stash, Button button)
        {
            _running = true;
            button.interactable = false;

            try
            {
                await UnloadAllAsync(controller, stash);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error: {ex}");
                NotificationManager.DisplayWarningNotification(
                    "Unloading was interrupted by an error, see the BepInEx log.",
                    ENotificationDurationType.Default);
            }
            finally
            {
                _running = false;
                if (button != null)
                    button.interactable = true;
            }
        }

        static async Task UnloadAllAsync(InventoryController controller, CompoundItem stash)
        {
            var wants = new Wants(
                Plugin.UnloadMagazines.Value,
                Plugin.UnloadChamberedRounds.Value,
                Plugin.UnpackAmmoPacks.Value);

            var targets = new UnloadTargets();
            Collect(stash, targets, wants);

            int magazines = 0;
            int chambers = 0;
            int ammoPacks = 0;
            int failed = 0;
            string firstError = null;

            foreach (var mag in targets.Magazines)
            {
                if (mag.Cartridges.Count <= 0) continue;

                string error = await TryUnload(() => Managed(controller.UnloadMagazine(mag, false)));
                if (error == null)
                {
                    magazines++;
                    continue;
                }

                failed++;
                if (firstError == null) firstError = error;
                WarnIfLeftPartiallyLoaded(mag);
                break;
            }

            string chamberSound = null;

            foreach (var chambered in targets.ChamberRounds)
            {
                string sound = chambered.Round.ItemSound;

                string error = await TryUnload(
                    () => EjectChamberedRound(controller, chambered.Weapon, chambered.Round));
                if (error == null)
                {
                    chambers++;
                    if (chamberSound == null) chamberSound = sound;
                    chambered.Weapon.RaiseRefreshEvent();
                    continue;
                }
                failed++;
                if (firstError == null) firstError = error;
            }
            if (chamberSound != null && Singleton<GUISounds>.Instantiated)
                Singleton<GUISounds>.Instance.PlayItemSound(chamberSound, EInventorySoundType.drop);

            foreach (var box in targets.AmmoPacks)
            {
                if (box.Count <= 0) continue;
                string error = await TryUnload(() => Managed(controller.UnloadAmmoInstantly(box, false)));
                if (error == null)
                {
                    ammoPacks++;
                    continue;
                }
                failed++;
                if (firstError == null) firstError = error;
            }

            Report(magazines, chambers, ammoPacks,
                targets.LockedSkipped, targets.JammedSkipped, failed, firstError, wants);
        }
        static Task<IResult> EjectChamberedRound(InventoryController controller, Item weapon, Ammo round)
        {
            var operation = ItemManipulator.QuickFindAppropriatePlace(
                round, controller, BuildChamberDestinations(controller, weapon),
                ItemManipulator.EMoveItemOrder.UnloadAmmo | ItemManipulator.EMoveItemOrder.IgnoreItemParent,
                simulate: true);

            return Managed(controller.TryRunNetworkTransaction(operation));
        }
#if SPT50
        static Il2CppSystem.Collections.Generic.IEnumerable<CompoundItem> BuildChamberDestinations(
            InventoryController controller, Item weapon)
        {
            var inventory = controller.Inventory;
            var destinations = new Il2CppSystem.Collections.Generic.List<CompoundItem>(3);
#else
        static IEnumerable<CompoundItem> BuildChamberDestinations(InventoryController controller, Item weapon)
        {
            var inventory = controller.Inventory;
            var destinations = new List<CompoundItem>(3);
#endif
            if (weapon.GetNotMergedParent() is CompoundItem container)
                destinations.Add(container);

            if (inventory.Equipment != null) destinations.Add(inventory.Equipment);
            if (inventory.Stash != null) destinations.Add(inventory.Stash);

#if SPT50
            return destinations.Cast<Il2CppSystem.Collections.Generic.IEnumerable<CompoundItem>>();
#else
            return destinations;
#endif
        }

#if SPT50
        static async Task<IResult> Managed(Il2CppSystem.Threading.Tasks.Task<IResult> task)
        {
            try
            {
                return await task.AsManaged();
            }
            catch (Exception ex) when (task.IsFaulted)
            {
                Plugin.Log.LogDebug(ex.Message);
                throw new Exception(task.Exception.GetBaseException().Message);
            }
        }
#else
        static Task<IResult> Managed(Task<IResult> task) => task;
#endif
        static void WarnIfLeftPartiallyLoaded(Magazine mag)
        {
            int stacks = 0;
            foreach (var unused in mag.Cartridges.Items) stacks++;

            if (stacks < 2) return;

            Plugin.Log.LogError(
                $"{mag.Template._name} ({mag.Id}) is left holding {stacks} "
                + "ammo stacks after a failed unload. Make room and unload it by hand before "
                + "quitting - a partially unloaded magazine can leave the profile unable to load.");

            NotificationManager.DisplayWarningNotification(
                "Ran out of room mid-magazine. Free up space and unload that magazine by hand "
                + "before quitting, see the BepInEx log.",
                ENotificationDurationType.Long);
        }
        static async Task<string> TryUnload(Func<Task<IResult>> unload)
        {
            string error;
            try
            {
                var result = await unload();
                if (!result.Failed)
                    return null;

                error = result.Error ?? "unknown error";
            }
#if SPT50
            catch (Il2CppException ex)
            {
                Plugin.Log.LogDebug(ex.Message);
                error = ex.Message.Split('\n')[0].Trim();
            }
#endif
            catch (Exception ex)
            {
                error = ex.Message;
            }

            Plugin.Log.LogWarning($"Skipped one item: {error}");
            return error;
        }

        static void Report(int magazines, int chambers, int ammoPacks,
            int lockedSkipped, int jammedSkipped, int failed, string firstError, Wants wants)
        {
            var parts = new List<string>(3);
            if (wants.Magazines)
                parts.Add($"{magazines} magazine{(magazines == 1 ? "" : "s")}");
            if (wants.Chambers)
                parts.Add($"{chambers} chambered round{(chambers == 1 ? "" : "s")}");
            if (wants.AmmoPacks)
                parts.Add($"{ammoPacks} ammo pack{(ammoPacks == 1 ? "" : "s")}");

            string summary = JoinWithAnd(parts) + " unloaded.";

            if (lockedSkipped > 0)
                summary += $" {lockedSkipped} locked item{(lockedSkipped == 1 ? " was" : "s were")} skipped.";

            if (jammedSkipped > 0)
                summary += $" {jammedSkipped} jammed weapon{(jammedSkipped == 1 ? " was" : "s were")} skipped.";

            if (failed > 0)
            {
                summary += $" {failed} could not be unloaded ({firstError}).";
                Plugin.Log.LogWarning($"{failed} item(s) failed, first error: {firstError}");
                NotificationManager.DisplayWarningNotification(summary, ENotificationDurationType.Default);
                return;
            }

#if SPT50
            NotificationManager.DisplaySingletonNotification(summary, ENotificationDurationType.Default);
#else
            NotificationManager.DisplayMessageNotification(summary, ENotificationDurationType.Default);
#endif
        }

        static void Collect(CompoundItem item, UnloadTargets targets, Wants wants)
        {
            var grids = item.Grids;
            if (grids != null)
                foreach (var grid in grids)
                    foreach (var gridItem in grid.Items)
                        Visit(gridItem, targets, wants);

            var slots = item.Slots;
            if (slots != null)
                foreach (var slot in slots)
                    Visit(slot.ContainedItem, targets, wants);
        }

        static void Visit(Item candidate, UnloadTargets targets, Wants wants)
        {
            if (candidate == null) return;
            if (candidate is AmmoBox box)
            {
                if (!wants.AmmoPacks || box.Count <= 0) return;

                if (IsLockedForModification(box))
                {
                    targets.LockedSkipped++;
                    return;
                }

                targets.AmmoPacks.Add(box);
                return;
            }
            if (candidate is Magazine mag)
            {
                if (!wants.Magazines || mag.Cartridges.Count <= 0) return;

                if (IsLockedForModification(mag))
                {
                    targets.LockedSkipped++;
                    return;
                }

                targets.Magazines.Add(mag);
                return;
            }
            if (candidate is IWeapon weapon)
                CollectChamberedRounds(weapon, targets, wants);

            if (candidate is CompoundItem sub)
                Collect(sub, targets, wants);
        }

        static void CollectChamberedRounds(IWeapon weapon, UnloadTargets targets, Wants wants)
        {
            if (!wants.Chambers) return;
            if (weapon is RocketLauncher) return;
            bool locked = IsLockedForModification(weapon.Item);
            bool jammed = weapon.Item.GetRootItem() is Weapon root
                          && root.MalfState.State != Weapon.EMalfunctionState.None;
            var chambers = weapon.Chambers;
            if (chambers == null) return;

            foreach (var chamber in chambers)
            {
                if (!(chamber.ContainedItem is Ammo round) || round.IsUsed) continue;
                if (locked)
                {
                    targets.LockedSkipped++;
                    return;
                }

                if (jammed)
                {
                    targets.JammedSkipped++;
                    return;
                }

                targets.ChamberRounds.Add(new ChamberedRound(weapon.Item, round));
            }
        }
        static bool IsLockedForModification(Item item)
        {
            foreach (var parent in item.GetAllParentItemsAndSelf(onlyMerged: true))
                if (parent.PinLockState == EItemPinLockState.Locked)
                    return true;

            return false;
        }

        static string DescribeAction()
        {
            var wants = new Wants(
                Plugin.UnloadMagazines.Value,
                Plugin.UnloadChamberedRounds.Value,
                Plugin.UnpackAmmoPacks.Value);
            if (wants.AmmoPacks && !wants.Magazines && !wants.Chambers)
                return "Unpack all ammo packs";

            var parts = new List<string>(3);
            if (wants.Magazines) parts.Add("magazines");
            if (wants.Chambers)  parts.Add("chambered rounds");
            if (wants.AmmoPacks) parts.Add("ammo packs");
            return parts.Count == 0 ? "Unload all magazines" : "Unload all " + JoinWithAnd(parts);
        }
        static string JoinWithAnd(List<string> parts)
        {
            if (parts.Count == 0) return string.Empty;
            if (parts.Count == 1) return parts[0];

            return string.Join(", ", parts.GetRange(0, parts.Count - 1).ToArray())
                   + " and " + parts[parts.Count - 1];
        }

        private readonly struct Wants
        {
            public readonly bool Magazines;
            public readonly bool Chambers;
            public readonly bool AmmoPacks;

            public Wants(bool magazines, bool chambers, bool ammoPacks)
            {
                Magazines = magazines;
                Chambers = chambers;
                AmmoPacks = ammoPacks;
            }
        }

        private readonly struct ChamberedRound
        {
            public readonly Item Weapon;
            public readonly Ammo Round;

            public ChamberedRound(Item weapon, Ammo round)
            {
                Weapon = weapon;
                Round = round;
            }
        }

        private sealed class UnloadTargets
        {
            public readonly List<Magazine> Magazines = new List<Magazine>();
            public readonly List<ChamberedRound> ChamberRounds = new List<ChamberedRound>();
            public readonly List<AmmoBox> AmmoPacks = new List<AmmoBox>();
            public int LockedSkipped;
            public int JammedSkipped;
        }
        internal class ButtonTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IEventSystemHandler
        {
#if SPT50
            public ButtonTooltip(IntPtr pointer) : base(pointer) { }

            [HideFromIl2Cpp]
#endif
            public Func<string> TextProvider { get; set; }

            public void OnPointerEnter(PointerEventData _)
            {
                if (TextProvider == null) return;
                var context = ItemUiContext.Instance;
                if (context != null)
#if SPT50
                    ShowText(context.Tooltip, TextProvider());
#else
                    context.Tooltip.Show(TextProvider(), null, 0f, null);
#endif
            }

#if SPT50
            private static void ShowText(SimpleTooltip tooltip, string text)
            {
                tooltip.SetText(text);
                tooltip.Show(tooltip._defaultOffset, 0f, false);

                var label = tooltip._label;
                var color = label.color;
                color.a = 1f;
                label.color = color;

                var layout = tooltip._layoutElement;
                if (layout != null)
                    layout.preferredWidth = tooltip._defaultWidth;
            }
#endif

            public void OnPointerExit(PointerEventData _) => CloseTooltip();
            private void OnDisable() => CloseTooltip();

            private void CloseTooltip()
            {
                var context = ItemUiContext.Instance;
                if (context != null)
                    context.Tooltip.Close();
            }
        }
    }
}
