# 🐦 Flappy Fly — Sky Edition (Unity 6)

[![Build Android APK & Windows](https://github.com/ShankVerse/FLAPPY_FLY-game/actions/workflows/android-apk.yml/badge.svg)](https://github.com/ShankVerse/FLAPPY_FLY-game/actions/workflows/android-apk.yml)
[![Latest Release](https://img.shields.io/github/v/release/ShankVerse/FLAPPY_FLY-game?label=download&color=brightgreen)](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest)

**Flappy Fly** is a 2D endless arcade flyer built in **Unity 6 (`6000.6.12f1`)** with C#, featuring an **iOS 26 Liquid Glass UI**, dynamic **Day → Sunset → Twilight → Dawn** parallax skies, procedural sound & particle juice, player retention systems, and universal **Android Landscape** + **Windows PC** support.

---

## 📥 Download Flappy Fly

**Easiest (no GitHub login needed):** Open the **[Latest Release page](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest)** and download the file for your device under **Assets**:

| Platform | File | Download | How to Play |
| :--- | :--- | :--- | :--- |
| **Android (Phone / Tablet)** | `FlappyBird.apk` | [Download APK](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest/download/FlappyBird.apk) | Tap the APK to install (*allow "Install unknown apps"* if prompted). Plays in **Landscape** (`ARM64` + `ARMv7`). |
| **Windows (PC 64-bit)** | `FlappyBird-Windows.zip` | [Download Windows ZIP](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest/download/FlappyBird-Windows.zip) | Right-click → **Extract All**, then open **`FlappyBird.exe`**. Tap / Click / **Space** to flap. |

> **Alternative (GitHub Actions Artifacts):** Every push to `main` also builds fresh artifacts in **[Actions → Build Android APK & Windows](https://github.com/ShankVerse/FLAPPY_FLY-game/actions/workflows/android-apk.yml)**. Open the latest green run, scroll past **Annotations** down to **Artifacts**, and click **`FlappyBird-Android-APK`** or **`FlappyBird-Windows-PC`** *(requires GitHub sign-in)*.
>
> *Note: Yellow `Shader warning in 'Hidden/Sentis/...'` annotations inside GitHub Actions logs are harmless warnings from Unity's package shaders — as long as the run is green, the download is valid.*

---

## ✨ What's New (Sky Edition — v2.0)

- **iOS Liquid Glass UI (`LiquidGlassUI.cs` + `ProceduralAssets.cs`):** Translucent frosted glassmorphism cards, capsule pills, specular rim highlights, soft elevation shadows, crisp procedural vector icons, and full **Safe Area** notch/cutout support.
- **Responsive Mobile Landscape Framing (`ResponsiveWorld.cs`):** Orientation locked to **Landscape Left / Right**, dynamic camera framing across all horizontal aspect ratios (`16:9`, `18:9`, `19.5:9`, `20:9`, `21:9`, and tablets), full-bleed infinite scrolling parallax layers (sky gradient, glowing sun/moon, twinkling stars, dual clouds, mountains, bushes, ground), and dynamic off-screen pipe spawn/despawn bounds.
- **Living Sky Atmosphere Cycle:** Smooth transitions between **Morning → Sunset → Twilight → Dawn** as your score climbs.
- **Juicy Arcade Feel (`PlayerScript.cs`, `JuiceFX.cs`, `SoundManager.cs`):**
  - Hover-bobbing **Ready** screen before your first tap (no sudden death on Play!).
  - Velocity-driven bird tilt, squash-and-stretch flap impulse, and ceiling clamp.
  - Procedural synthesized audio (`AudioClip.Create`): flap whoosh, pentatonic combo score chimes, medal & new-best arpeggios, hit thud, and glass button ticks with persistent mute toggle.
  - Particle bursts (flap puffs, center-gap sparkles, New Best confetti, crash dust), camera micro-shake, and impact flash.
- **Player Retention Loop (`ScoreManager.cs`):**
  - **Bronze (5+) / Silver (15+) / Gold (30+) / Platinum (50+)** metallic badges.
  - **Next Medal Progress Bar** and animated score count-up on Game Over.
  - **Streak Counter**, **PERFECT!** center-gap bonuses, and **NEW BEST!** celebration.
  - Persistent **Best Score**, **Flights**, and **Total Pipes** stats (`PlayerPrefs`), plus **Pause / Resume** and instant replay.

---

## 📸 Screenshots (Original v1.1)

| Start Screen | Active Gameplay | Game Over |
| :---: | :---: | :---: |
| ![Start Screen](start.png) | ![Active Gameplay](gameplay.png) | ![Game Over Screen](gameover.png) |

---

## 🛠️ Builds & CI/CD

- **Automated Cloud Builds (Android + Windows):** Defined in [.github/workflows/android-apk.yml](.github/workflows/android-apk.yml) using `GameCI` (`unity-builder@v4`). Pushing any `v*` tag automatically publishes both **`FlappyBird.apk`** and **`FlappyBird-Windows.zip`** to [GitHub Releases](https://github.com/ShankVerse/FLAPPY_FLY-game/releases).
- **Local Windows Android Build Helper:** Run `build-android-local.bat` to build `Builds/FlappyBird.apk` locally with Unity's bundled OpenJDK 17 and `C:\WINDOWS\System32` injected automatically.

---

## Credits

Artwork: Basic 2D Side Scroller Art Kit by Jovial Games. Gameplay code & Liquid Glass Edition by Muppa Shashank (`ShankVerse`).
