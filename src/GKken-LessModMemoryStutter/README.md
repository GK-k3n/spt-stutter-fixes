# Less Mod Stutter

A client mod for SPT 5.0.0 and 5.0.1 that reduces short, regular stutters caused by the garbage that mods leave in memory.

The files and folders of this mod are called `GKken-LessModMemoryStutter`.

**Please note: this mod patches the runtime that all client mods share (Il2CppInterop, part of BepInEx).** It changes that code in memory only, no files. A fault here could affect other mods too. If you see odd problems, remove this mod first and test again.

## What it does

1. **Less garbage.** Each time the game calls into a mod class, Il2CppInterop normally creates a small helper object. This mod replaces the function `ClassInjectorBase.GetGcHandlePtrFromIl2CppObject` with one that reads the same value directly.
2. **Cleaning in small portions.** During raids it clears the mods' garbage often and in small amounts, instead of rarely and all at once.

Before patching, it checks that the original code looks as expected. After patching, it tests the result on a real object before using it. If anything differs, for example after an update, the value is read the original way and a warning is written to the log. The cleaning in small portions still works then.

## Measured effect

| | Without | With |
|---|---|---|
| Garbage from mods | about 3.1 MB/s | about 1.1 MB/s |
| Typical pause per collection | about 25 ms, 30 ms at most | 5-7 ms, single longer ones up to 36 ms around raid start |
| How often | about every 15 seconds | about every 3 seconds |

The total pause time per minute stays roughly the same. The gain is that most pauses become short enough to be hard to notice. The values come from a few separate raids, not from one direct comparison.

This was measured with a private build of the same code on **one** PC: Linux with Proton, Ryzen 7 7800X3D, 61 GB RAM, RTX 5090, SPT 5.0.0, Fika 3.0.0 and many other mods.

The released file was checked on SPT 5.0.0 and 5.0.1 in one Factory raid per run on a Fika headless client, so without a picture. This check measured the amount of garbage, not the pause times. Only Fika and test tools were installed, on 5.0.0 also Fika Headless Lite. On 5.0.1, 25 empty test components stood in for other mods: 0.4-0.8 MB/s of garbage without this mod, about 0.1 MB/s with it.

The released file was also tested in a normal game with a picture: SPT 5.0.1, one 16-minute offline Factory raid, both parts of the mod switched off and on during the raid. Dynamic Maps 1.4.1, Faster Inventory and a test plugin standing in for many other mods were installed.

| Same raid | Switched off | Switched on |
|---|---|---|
| Garbage from mods | 1.8 MB/s | 1.0 MB/s |
| Typical pause per collection | about 2.3 ms | about 0.9 ms |
| Collections per minute | about 2 | about 15 |
| Total pause per minute | about 5 ms | about 17 ms |
| FPS | 118 | 118 |

In this small setup the pauses were already too short to notice without the mod, so there was no visible difference. The mod is meant for setups with many mods, where single pauses get long. It caused no errors in the log.

- **Not tested:** native Windows.
- With few mods you may notice nothing. The mod does not promise more FPS, and it does not help with stutters that have other causes.

## Requirements and install

You need SPT 5.0.0 or 5.0.1 with the BepInEx that comes with it. No other mods are required.

1. Close the game.
2. Download `GKken-LessModMemoryStutter-0.9.0.zip` from the [releases page](https://github.com/GK-k3n/spt-stutter-fixes/releases) and open it.
3. Copy its `BepInEx` folder into your SPT folder (the one with `EscapeFromTarkov.exe`).
4. Check that this file exists: `BepInEx/plugins/GKken-LessModMemoryStutter/GKken-LessModMemoryStutter.dll`.
5. Start the game. `BepInEx/LogOutput.log` should contain "Mod runtime patched, cross-check passed" and, a little later, "The patch is in use." The second line only says that the patched function is being called.

## Settings

In the F12 menu or in `BepInEx/config/0.gkken.lessmodmemorystutter.cfg`, created on first start.

| Section | Setting | Default | Meaning |
|---|---|---|---|
| General | Enabled | true | The less-garbage part. Off = the runtime works as before. |
| Garbage collection | Collect in small portions | true | The cleaning part, only during raids. |
| Garbage collection | Portion size MB | 4 | Clean after this much new garbage (1 to 32). |

The two parts are independent. To switch off both, set both to `false`. The patched function then reads the value the original way. To rule the mod out completely, uninstall it.

## Uninstall

Close the game, then delete the folder `BepInEx/plugins/GKken-LessModMemoryStutter` and the file `BepInEx/config/0.gkken.lessmodmemorystutter.cfg`. The mod does not change your profile.

## Compatibility

- Ran with Fika 3.0.0 as a client (private build) and on a Fika headless client (released file).
- Mods that switch the game's garbage collection on or off, such as Don't Collect My Garbage, were not tested together with this one.
- It must load before other mods. That is why its GUID starts with `0.`: BepInEx loads plugins in GUID order.
- Mods that patch the same Il2CppInterop function may conflict.

## Privacy

No network access and no data collection. The only file it creates is its own config file; messages go to the normal BepInEx log.

## Build it yourself

The source is at https://github.com/GK-k3n/spt-stutter-fixes. Install the .NET 10 SDK and start the game with SPT once, so that `BepInEx/interop` is filled. Then run this in the source folder, with the path to your SPT folder:

`dotnet build -c Release -p:SPT="C:\SPT"`

The result is `bin/Release/net10.0/GKken-LessModMemoryStutter.dll`. No game files are copied. The released file was built against SPT 5.0.0.

## Licence

MIT, see `LICENSE`. The code was written with AI assistance (Claude). Not affiliated with Battlestate Games, BepInEx or the SPT team.
