using System;
using System.Collections.Generic;
using System.Diagnostics;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GKken.FasterInventoryOpening;

/// <summary>
/// Every time the inventory opens, the game clones the slot template for rig, pockets, backpack and secure container
/// (four clones, about 25 ms within one frame) and throws the clones away on closing. This mod creates the same clones
/// beforehand, one at a time with pauses in between. Filling, attaching and destroying them is still done by the game.
/// </summary>
[BepInPlugin("com.gkken.fasterinventoryopening", "GKken-FasterInventoryOpening", "0.9.0")]
[BepInProcess("EscapeFromTarkov.exe")]
public sealed class Plugin : BasePlugin
{
    internal static ManualLogSource Logger;
    internal static ConfigEntry<bool> Enabled;

    public override void Load()
    {
        Logger = Log;
        Enabled = Config.Bind("General", "Enabled", true, "Creates the inventory slot views in advance. Off = same behaviour as without this mod.");
        try
        {
            new Harmony("com.gkken.fasterinventoryopening").Patch(
                AccessTools.DeclaredMethod(typeof(ContainersPanel), nameof(ContainersPanel.InstantiateSlotView), new[] { typeof(EquipmentSlot) }),
                prefix: new HarmonyMethod(typeof(SlotViewPool), nameof(SlotViewPool.Take)));
            AddComponent<PoolTicker>();
            Logger.LogInfo("Ready, enabled: " + Enabled.Value);
        }
        catch (Exception e) { Logger.LogError($"Mod stays inactive: {e}"); }
    }
}

public static class SlotViewPool
{
    private const int MinSize = 4, MaxSize = 8;
    private static readonly Stack<SlotView> _ready = new();
    private static SlotView _template;
    private static int _target = MinSize, _inRow, _reported;
    private static long _lastRequest;
    private static bool _broken;

    /// <summary>Hands out a prepared clone instead of the game's own. If none is left, the game clones as usual.</summary>
    public static bool Take(ContainersPanel __instance, EquipmentSlot __0, ref SlotView __result)
    {
        if (_broken || !Plugin.Enabled.Value) return true;
        try
        {
            // Dogtag and armband use a different template and are left to the game
            if (__0 is EquipmentSlot.Dogtag or EquipmentSlot.ArmBand) return true;
            var template = __instance._defaultSlotTemplate;
            if (template == null || _template == null || _template.Pointer != template.Pointer) return true; // another window with its own template
            long start = Stopwatch.GetTimestamp();
            _inRow = start - _lastRequest < Stopwatch.Frequency / 2 ? _inRow + 1 : 1; // body on the right-hand side: four more
            _lastRequest = start;
            _target = Math.Clamp(Math.Max(_target, _inRow), MinSize, MaxSize);
            while (_ready.Count > 0)
            {
                var view = _ready.Pop();
                if (view == null) continue; // already destroyed by the game
                if (template.gameObject.activeSelf) view.gameObject.SetActive(true);
                __result = view;
                if (_reported < 4) { _reported++; Plugin.Logger.LogInfo($"Used prepared slot view for {__0}: {Ms(start)} ms"); }
                return false;
            }
        }
        catch (Exception e) { ShutDown(e); }
        return true;
    }

    /// <summary>At most one clone per call, never shortly after the inventory was opened.</summary>
    internal static void Refill()
    {
        if (_broken) return;
        try
        {
            if (!Plugin.Enabled.Value) { if (_ready.Count > 0) Clear(); return; }
            long start = Stopwatch.GetTimestamp();
            if (start - _lastRequest < Stopwatch.Frequency) return;
            if (_template == null)
            {
                if (_ready.Count > 0) Clear();
                _template = FindTemplate();
                return;
            }
            if (_ready.Count >= _target) return;
            var clone = Object.Instantiate(_template);
            var go = clone.gameObject;
            go.SetActive(false); // it only comes alive when the inventory opens, as in the original game
            Object.DontDestroyOnLoad(go);
            _ready.Push(clone);
            if (_reported < 4) Plugin.Logger.LogInfo($"Slot view created: {Ms(start)} ms, pool size {_ready.Count}");
        }
        catch (Exception e) { ShutDown(e); }
    }

    // The template belongs to the game's inventory screen, which exists from the main menu on.
    private static SlotView FindTemplate()
    {
        if (!CommonUI.Instantiated) return null;
        var screen = CommonUI.Instance?.InventoryScreen;
        if (screen == null) return null;
        var panel = screen._itemsPanel;
        if (panel == null) return null;
        var containers = panel._containers;
        return containers == null ? null : containers._defaultSlotTemplate;
    }

    internal static void Clear()
    {
        while (_ready.Count > 0) { var view = _ready.Pop(); if (view != null) Object.Destroy(view.gameObject); }
    }

    private static void ShutDown(Exception e)
    {
        _broken = true;
        Plugin.Logger.LogError($"Switched off, the game's original behaviour is used from now on: {e}");
        try { Clear(); } catch { }
    }

    private static string Ms(long since) => ((Stopwatch.GetTimestamp() - since) * 1000.0 / Stopwatch.Frequency).ToString("0.0");
}

public sealed class PoolTicker : MonoBehaviour
{
    private float _next;
    public PoolTicker(IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (now < _next) return;
        _next = now + .4f;
        SlotViewPool.Refill();
    }
}
