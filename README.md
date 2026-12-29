# GKken's stutter fixes for SPT

Small client mods for SPT 5.0 that shorten recurring stutters. They smooth out single slow frames and do not raise your average FPS.

| Mod | What it does | Needs |
|---|---|---|
| [GKken-FasterInventoryOpening](src/GKken-FasterInventoryOpening) | prepares the inventory's container views in advance, so the hitch when opening it is shorter | – |

Tested on one PC only so far (Linux with Proton): on clean SPT 5.0.0 and 5.0.1 and together with Fika 3.0.0. Native Windows is not tested yet.

## Building

You need the .NET 10 SDK and an SPT 5.0 installation that has been started once with BepInEx.

```
dotnet build src/GKken-FasterInventoryOpening -c Release -p:SPT="C:\path\to\SPT"
```

`SPT` is the folder that contains `BepInEx`. The game's files are only referenced and never included here.

## Licence

[MIT](LICENSE). The code was written with AI assistance (Claude). Not affiliated with Battlestate Games or the SPT team.
