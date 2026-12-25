# Classic Movement

Completely removes the inertia and the slowed-down movement SPT ships with, and replaces it with the much faster movement from Tarkov 12.10.

[Mod Page](https://sp-mod.com/mod/1860/classic-movement)

[Server source code](https://github.com/TheBoogle/ClassicMovementServer)

## SPT 5.0 (SPTushonka)

Version `2.0.0` is the SPT 5.0 port. The client moved from Mono/BepInEx 5 to IL2CPP/BepInEx 6, so the mod was rebuilt around that:

* The movement states are real IL2CPP classes now, created with `[GameClass]` and injected into the game.
* All patches go through `SPTushonka.Reflection.Patching.ModulePatch`.
* The config is still served by the server half and pulled on startup, now with `System.Text.Json`.
* `NostalgiaMode` (old animations) is still accepted in the config but no longer does anything. The old animation patches have no equivalent in 1.3.5.

## Requirements

* SPT 5.0.x (Tarkov `1.3.5.1.48982`)
* The server half of this mod, `ClassicMovementServer`

Fika is optional. When Fika is loaded, the sprint patrol flag is set the way the old Fika patch did it.

## Installation

Extract the release zip into your SPT install root, the folder that contains `EscapeFromTarkov.exe` and `SPT_Runtime`.

```
BepInEx/plugins/ClassicMovement/ClassicMovement.dll
SPT_Runtime/user/mods/ClassicMovementServer/ClassicMovementServer.dll
SPT_Runtime/user/mods/ClassicMovementServer/Config/settings.jsonc
```

## Configuration

The settings live in `SPT_Runtime/user/mods/ClassicMovementServer/Config/settings.jsonc` and are read when the server starts.

| Setting | Default | What it does |
| --- | --- | --- |
| `NoInertia` | `true` | Replaces the modern movement states with the 12.10 ones. The heart of the mod. |
| `QuickTilting` | `true` | Leaning uses the old instant tilt instead of the inertia-driven one. |
| `DoBushesSlowYouDown` | `false` | When off, bushes no longer slow you down. |
| `BotsUseOldMovement` | `true` | Whether AI also uses the old movement states. |
| `DoesAimingSlowYouDown` | `true` | When off, aiming no longer reduces movement speed. |
| `RemoveJitteryRotation` | `false` | Removes the camera roll and rotation jitter. Might look odd in some poses. |
| `NostalgiaMode` | `false` | No longer supported on 5.0. |

If the client cannot reach the server, it falls back to these defaults so the mod still works.

## Building

You need the .NET 10 SDK. The game assemblies come from NuGet, so a game install is not required to compile.

```
dotnet build ClassicMovement/ClassicMovement.csproj -c Release
```

The packages come from the SP-Tushonka feed (`nuget.sp-tushonka.com`); the `nuget.config` in this repo already points at it.
