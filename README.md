# GKken's stutter fixes for SPT

Small client mods for SPT 5.0 that shorten recurring stutters. They smooth out single slow frames and do not raise your average FPS.

| Mod | What it does | Needs |
|---|---|---|
| [GKken-FasterInventoryOpening](src/GKken-FasterInventoryOpening) | prepares the inventory's container views in advance, so the hitch when opening it is shorter | – |
| [GKken-LessModMemoryStutter](src/GKken-LessModMemoryStutter) | less garbage from client mods, cleared in small portions, so the regular short stutters get shorter (pause times measured with a private build) | – |

Tested on one PC only so far (Linux with Proton), on SPT 5.0.0 and 5.0.1. Each mod's page says exactly what was tested. Native Windows is not tested yet.

## Building

You need the .NET 10 SDK and an SPT 5.0 installation that has been started once with BepInEx.

```
dotnet build src/<mod folder> -c Release -p:SPT="C:\path\to\SPT"
```

`SPT` is the folder that contains `BepInEx`. The game's files are only referenced and never included here.

## Licence

[MIT](LICENSE). The code was written with AI assistance (Claude). Not affiliated with Battlestate Games or the SPT team.
