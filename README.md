# Terrain Cross Training (AuroraPatch mod)

**Targets Aurora C# 3.3.1.** (Source port of the original 2.7.1 Terrain Cross Training mod. Because Aurora's obfuscated names change between releases, 2.7.1 builds will not load on 3.3.1, and this port avoids hard-coding 3.3.1 obfuscated names altogether.)

Allows **Mountain Warfare** and **Rift Valley Warfare** ground formations to receive their normal native-terrain training discount when cross-training on the other terrain family as well:

| Formation Specialization | Training Body Terrain | Vanilla Behavior | Modded Behavior |
|---|---|---|---|
| **Mountain Warfare** (ID `5`) | *Rift Valley*-family body (ID `13`) | Normal / non-native training cost | **Native-terrain training discount applied** |
| **Rift Valley Warfare** (ID `9`) | *Mountain*-family body (ID `3`) | Normal / non-native training cost | **Native-terrain training discount applied** |

Standard base training costs still apply—this does not make the training task free. Native-terrain discounts on a unit's own primary terrain remain vanilla, and Jungle, Desert, gravity, temperature, pressure, combat modifiers, and all other training rules are completely unchanged.

> [!CAUTION]
> **Do not report bugs on a modded save file.** Never submit bug reports to the Aurora developer using a save file created or played with this (or any other) mod installed.

## What problem it solves

In vanilla Aurora, ground formations only receive their terrain-specialization training discount when trained on a planetary body matching their exact terrain family. While high-altitude mountains and deep rift valleys present distinct tactical environments, the rugged verticality and rough terrain overlap enough that cross-training between the two shouldn't forfeit the specialization discount. This mod extends the native-terrain discount across Mountain and Rift Valley families while keeping all other environmental penalties intact.

## Install

1. Ensure **AuroraPatch** is already installed in your Aurora folder (providing `AuroraPatch.exe` and `0Harmony.dll`).
2. Download the release `.zip` and extract it into `<Aurora>\Patches\` so that `TerrainCrossTraining.dll` sits inside `<Aurora>\Patches\TerrainCrossTraining\`.
3. Launch Aurora via `AuroraPatch.exe` and confirm the log shows:
   ```text
   [TerrainCrossTraining] Active on g1.a. Mountain Warfare also receives its native-terrain discount on Rift Valleys: yes. Rift Valley Warfare also receives its native-terrain discount on Mountains: yes. No other training-cost rules are changed.

## Building from source

If you prefer to compile the mod yourself:

1. Ensure the **.NET Framework 4.8 targeting pack** and **.NET SDK** are installed.
2. Clone or download this repository, open a terminal in the project folder, and run:
   ```powershell
   dotnet build -c Release -p:AuroraRoot="C:\Path\To\Aurora"