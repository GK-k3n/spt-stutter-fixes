using System;
using System.Diagnostics;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using EFT;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace GKken.LessModMemoryStutter;

/// <summary>
/// Reduces short, regular stutters: less garbage in the runtime shared by all mods (Il2CppInterop),
/// and garbage collection in small portions. It does not change the game itself or the code of other mods.
/// </summary>
// The GUID starts with "0." on purpose: BepInEx loads plugins in GUID order, and this one has to come before other mods.
[BepInPlugin("0.gkken.lessmodmemorystutter", "GKken-LessModMemoryStutter", "0.9.0")]
[BepInProcess("EscapeFromTarkov.exe")]
public sealed class Plugin : BasePlugin
{
    internal static ManualLogSource Logger;
    internal static ConfigEntry<bool> Enabled, SmallPortions;
    internal static ConfigEntry<int> PortionSize;

    public override void Load()
    {
        Logger = Log;
        Enabled = Config.Bind("General", "Enabled", true, "Avoids the garbage in the shared mod runtime. Off = the runtime works as it does without this mod.");
        SmallPortions = Config.Bind("Garbage collection", "Collect in small portions", true, "During raids, clears the garbage of the mods often and in small amounts instead of rarely and all at once.");
        PortionSize = Config.Bind("Garbage collection", "Portion size MB", 4, new ConfigDescription("Collect after this much new garbage.", new AcceptableValueRange<int>(1, 32)));
        string reason;
        try { reason = InteropPatch.Apply(new Harmony("com.gkken.lessmodmemorystutter")); }
        catch (Exception e) { reason = e.ToString(); }
        var ticker = AddComponent<Ticker>(); // only after the patch, which uses the old way until the cross-check has passed
        try
        {
            if (reason == null && !InteropPatch.Verify(ticker, ticker.Pointer)) reason = "cross-check failed";
            if (reason != null) Logger.LogWarning($"The mod runtime keeps its original way, it does not match this mod: {reason}");
            else
            {
                InteropPatch.Active = Enabled.Value;
                Ticker.Watch = true;
                Enabled.SettingChanged += (_, _) => { InteropPatch.Active = Enabled.Value; Logger.LogInfo("Enabled: " + Enabled.Value); };
                Logger.LogInfo("Mod runtime patched, cross-check passed, enabled: " + Enabled.Value);
            }
        }
        catch (Exception e) { InteropPatch.Active = false; Logger.LogError($"The mod runtime keeps its original way: {e}"); }
        SmallPortions.SettingChanged += (_, _) => Logger.LogInfo("Small portions: " + SmallPortions.Value);
    }
}

public sealed class Ticker : MonoBehaviour
{
    internal static bool Watch;

    private readonly PortionCollector _collector = new();
    private long _nextCheck;
    private int _frames;
    private bool _on;

    public Ticker(IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        try
        {
            if (Watch && ++_frames == 300)
            {
                Watch = false;
                if (InteropPatch.Called) Plugin.Logger.LogInfo("The patch is in use.");
                else Plugin.Logger.LogWarning("The patch is not in use, this mod was loaded too late.");
            }
            if (!Plugin.SmallPortions.Value) { _on = false; return; }
            long now = Stopwatch.GetTimestamp();
            if (now >= _nextCheck)
            {
                _nextCheck = now + Stopwatch.Frequency;
                bool raid = InRaid();
                if (raid && !_on) _collector.Reset();
                _on = raid;
            }
            if (_on) _collector.Frame(Plugin.PortionSize.Value * 1048576L);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Small portions switched off: {e}");
            enabled = false;
        }
    }

    // Only once the raid is really running (loading is over), and not in the hideout.
    [HideFromIl2Cpp]
    private static bool InRaid()
    {
        if (!Singleton<AbstractGame>.Instantiated || !Singleton<GameWorld>.Instantiated) return false;
        var game = Singleton<AbstractGame>.Instance;
        if (game == null || game.Status != GameStatus.Started) return false;
        var world = Singleton<GameWorld>.Instance;
        return world != null && world.TryCast<HideoutGameWorld>() == null;
    }
}
