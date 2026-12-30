# Sephiria Companion

[Русская версия](README.ru.md)

A second-screen companion for **Sephiria**, built and tested on **AYN Thor**. Other dual-screen Android handhelds may also work with a compatible PC game build running locally.

Choose one setup per game installation. The **DroidDeck** package includes its own game mod. The standalone **Android app** uses the HTTP version of the mod.

![A cat beside an AYN Thor running Sephiria](docs/screenshots/ayn-thor-and-cat.jpg)

The interface supports **English and Russian**. Item names and descriptions follow the game's language.

## Features

- HUD with health, mana, currency, experience, dashes, potions and a room minimap.
- Floor map with room travel and an animated current-room highlight.
- Backpack with drag and drop, tablet rotation and visible bonuses/penalties.
- Item descriptions, artifact levels and combo tiers.

## Screenshots

Captured on AYN Thor. The game was set to Russian; the companion interface was set to English.

![Sephiria on the AYN Thor upper screen](docs/screenshots/ayn-thor-gameplay.png)

| HUD | Floor map |
| :---: | :---: |
| ![HUD](docs/screenshots/hud.png) | ![Floor map](docs/screenshots/map.png) |
| **Backpack** | **Combos** |
| ![Backpack](docs/screenshots/backpack.png) | ![Combos](docs/screenshots/combos.png) |

## Install

### DroidDeck 0.9.1

1. Copy `SephiriaCompanion-<version>.ddcompanion` to `Download/DroidDeck/Companions` on the device.
2. On the lower screen, open **Companion → Packages → All companions** and import the package.
3. Enable **Sephiria Companion** for Sephiria and restart the game if it is running.

DroidDeck installs the mod files automatically. No separate APK is required.

### Standalone Android app

1. Copy the release archive's **AddOns** folder into the game directory, next to **Sephiria.exe**.
2. Install **SephiriaCompanion-<version>.apk** on the handheld.
3. Start Sephiria, load a save, open the companion and tap **Refresh**.

Requires Android 8.0+ and a compatible PC version of Sephiria with its built-in AddOn loader. The game runtime and Android app must share localhost networking. Restart the game after replacing the AddOn.

## Build from source

On Windows, install **PowerShell 7**, **.NET SDK 8**, **JDK 17**, and the **Android SDK** with **platform android-34** and **Build Tools 34.0.0**. Set `JAVA_HOME` and `ANDROID_SDK_ROOT`, then run:

```powershell
.\scripts\build.ps1 -GameDirectory "PathToSephiria"
```

Alternatively, pass `-JavaHome` and `-AndroidSdk` explicitly. Output: `artifacts/package-<version>/`, an APK and a ZIP.

Game libraries are referenced from your installation and are not distributed. The build creates a local development signing key under `tools/`; keep it for future APK updates. Toolchains, keys and build output are excluded from Git.

To build only the DroidDeck package, use PowerShell 7, .NET SDK 8 and an installed PC copy of the game.

```powershell
.\scripts\build-droiddeck.ps1 -GameDirectory "PathToSephiria"
```

---

Developed with AI assistance using **Codex**.
