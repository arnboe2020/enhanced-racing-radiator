# Enhanced Racing Radiator

> **Disclaimer:** About 80% of this mod was written with Google AI Studio.

An MSCLoader mod for **My Summer Car** that makes the aftermarket Racing Radiator actually handle sustained high-RPM abuse without boiling over or blowing coolant out of the cap.

## What it does

- Boosts cooling power when the **Racing Radiator** is installed, bolted, and filled with coolant.
- Lets the engine warm up normally to operating temperature (~82–88 °C), then sheds excess heat fast enough to stay under **95 °C** (`94.5 °C` max) even when banging off the rev limiter.
- Leaves the **stock radiator** untouched.
- Still overheats normally if the radiator isn't bolted in or has no coolant.

## Install (Players)

1. Make sure [MSCLoader](https://www.nexusmods.com/mysummercar/mods/147) is installed.
2. Download `EnhancedRacingRadiator.dll` from Releases.
3. Drop it into your `My Summer Car\Mods` folder.

When you load your save, the MSCLoader console will print:

```text
[EnhancedRacingRadiator] Mod loaded and working! Racing Radiator capped under 95°C.
[EnhancedRacingRadiator] Satsuma cooling system hooked (Racing Radiator boost active).
```

## Build from source (VS Code)

Requires the .NET SDK (`dotnet` CLI) and a local copy of My Summer Car with MSCLoader.

```text
enhanced-racing-radiator/
├── .vscode/
│   ├── extensions.json
│   └── tasks.json
├── src/
│   ├── Cooling/
│   │   ├── CoolingFsmBinding.cs
│   │   └── RacingRadiatorController.cs
│   └── EnhancedRacingRadiatorMod.cs
├── .gitignore
├── EnhancedRacingRadiator.csproj
└── README.md
```

1. Open the repo folder in VS Code.
2. If your game isn't in `C:\Program Files (x86)\Steam\steamapps\common\My Summer Car`, update `MscManagedDir` and `MscModsDir` in `EnhancedRacingRadiator.csproj`.
3. Press `Ctrl+Shift+B` (or run `dotnet build -c Release`).
4. The compiled `EnhancedRacingRadiator.dll` is automatically copied into your `Mods` folder after building.

## Testing

- **Console check:** Load a save and check the MSCLoader console for the two `[EnhancedRacingRadiator]` lines and no errors.
- **Stock radiator:** Confirm engine temps still behave like vanilla when the stock radiator is mounted.
- **Racing radiator (empty):** Drain coolant or leave hoses loose and confirm it still overheats.
- **Racing radiator (filled):** Warm up the car and hold it on the rev limiter—temp should settle around 88–94.5 °C without boiling or spraying coolant.
