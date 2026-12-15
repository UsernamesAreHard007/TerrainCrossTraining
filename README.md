# Terrain Cross Training (AuroraPatch mod)

**Targets Aurora C# 3.3.1.** (Source port of the original 2.7.1 Terrain Cross Training mod. Because Aurora's obfuscated names change between releases, 2.7.1 builds will not load on 3.3.1, and this port avoids hard-coding 3.3.1 obfuscated names altogether.)

Removes the additional terrain-specialization training-cost surcharge when cross-training ground formations between **Mountain** and **Rift Valley** environments:

| Formation Specialization | Training Body Terrain | Vanilla Behavior | Modded Behavior |
|---|---|---|---|
| **Mountain Warfare** | *Rift Valley*-family body | Surcharge applied | **Base training cost only** (surcharge removed) |
| **Rift Valley Warfare** | *Mountain*-family body | Surcharge applied | **Base training cost only** (surcharge removed) |

Standard training costs still apply—this does not make the training task free. Native-terrain discounts remain vanilla, and Jungle, Desert, gravity, temperature, pressure, combat modifiers, and all other training rules are completely unchanged.

> [!CAUTION]
> **Do not report bugs on a modded save file.** Never submit bug reports to the Aurora developer using a save file created or played with this (or any other) mod installed.

## What problem it solves

In vanilla Aurora, training ground formations on planetary bodies that do not match their terrain specialization incurs an extra training-cost penalty. While high-altitude mountains and deep rift valleys present distinct tactical environments, the rugged verticality and rough terrain overlap enough that cross-training between the two shouldn't carry a heavy logistical penalty. This mod waives that cross-training surcharge between Mountain and Rift Valley families while keeping all other environmental penalties intact.

## Install

1. Ensure **AuroraPatch** is already installed in your Aurora folder (providing `AuroraPatch.exe` and `0Harmony.dll`).
2. Download the release `.zip` and extract it into `<Aurora>\Patches\` so that the `.dll` sits inside `<Aurora>\Patches\TerrainCrossTraining\`.
3. Launch Aurora via `AuroraPatch.exe`.

## Building from source

If you prefer to compile the mod yourself:

1. Ensure the **.NET Framework 4.8 targeting pack** and **.NET SDK** are installed.
2. Clone or download this repository, open a terminal in the project folder, and run:
   ```powershell
   dotnet build -c Release -p:AuroraRoot="C:\Path\To\Aurora"
