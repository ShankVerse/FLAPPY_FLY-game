# 🐦 Flappy Fly — Sky Edition (Unity 6)

[![Build Android APK, Windows & WebGL](https://github.com/ShankVerse/FLAPPY_FLY-game/actions/workflows/android-apk.yml/badge.svg)](https://github.com/ShankVerse/FLAPPY_FLY-game/actions/workflows/android-apk.yml)
[![Latest Release](https://img.shields.io/github/v/release/ShankVerse/FLAPPY_FLY-game?label=download&color=brightgreen)](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest)
[![Play Online](https://img.shields.io/badge/play%20online-Vercel-000000?logo=vercel)](https://flappy-fly-sooty.vercel.app)

**Flappy Fly** is a 2D endless arcade flyer built in **Unity 6 (`6000.6.12f1`)** with C#, featuring a multi-layer **iOS 26 Liquid Glass UI**, underdamped spring animations, dynamic **Morning → Sunset → Twilight → Dawn** parallax skies, procedural sound & particle juice, and universal **Android Landscape**, **Windows PC**, and **WebGL** support.

---

## 🎮 Play Online or Download

**Play instantly in your browser (no download or login):** **[https://flappy-fly-sooty.vercel.app](https://flappy-fly-sooty.vercel.app)**

**Download installers (no GitHub login needed):** Open the **[Latest Release page](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest)** and download the build for your device under **Assets**:

| Platform | File | Download / Play | How to Play |
| :--- | :--- | :--- | :--- |
| **Web (Live — Vercel)** | Browser | [Play Now](https://flappy-fly-sooty.vercel.app) | Opens immediately in browser (`webgl` branch deployed on Vercel). Click / **Space** / **Up Arrow** to flap, **Esc** to Pause. |
| **Android (Phone / Tablet)** | `FlappyBird.apk` | [Download APK](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest/download/FlappyBird.apk) | Tap the APK to install (*allow "Install unknown apps"* if prompted). Plays in **Landscape** (`ARM64` + `ARMv7`). |
| **Windows (PC 64-bit)** | `FlappyBird-Windows.zip` | [Download Windows ZIP](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest/download/FlappyBird-Windows.zip) | Right-click → **Extract All**, then open **`FlappyBird.exe`**. Click / **Space** / **Up Arrow** to flap, **Esc** to Pause. |
| **Web (Self-host ZIP)** | `FlappyBird-WebGL.zip` | [Download WebGL ZIP](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/latest/download/FlappyBird-WebGL.zip) | Extract and deploy directly to **Vercel** (includes `vercel.json` MIME/compression headers) or any static web host. |

> **Alternative (GitHub Actions Artifacts):** Every push to `main` also builds fresh artifacts in **[Actions → Build Android APK, Windows & WebGL](https://github.com/ShankVerse/FLAPPY_FLY-game/actions/workflows/android-apk.yml)**. Open the latest green run, scroll past **Annotations** down to **Artifacts**, and download **`FlappyBird-Android-APK`**, **`FlappyBird-Windows-PC`**, or **`FlappyBird-WebGL`** *(requires GitHub sign-in)*.

---

## ✨ What's New (v2.1 — Liquid Glass Overhaul)

- **Multi-Layer iOS Liquid Glass UI (`LiquidGlassUI.cs`, `ProceduralAssets.cs`):** Separated soft elevation shadows, frosted micro-grain bodies, and un-tinted luminous specular top-edge rims/borders across Start Menu, HUD, Pause Modal, Settings/Audio Modal, and Game Over card.
- **Unscaled-Time Spring Animations & Tactile Buttons (`LiquidGlassAnimator.cs`):** Underdamped iOS-style bounce-in / scale-fade-out transitions for all menus, modals, and badges, plus responsive pointer/touch press squish and desktop hover sheen (`Time.unscaledDeltaTime`, smooth even when paused).
- **Complete Controls & Settings Modal (`ScoreManager.cs`, `PlayerScript.cs`):**
  - Clean Start Menu launch flow with live hovering bird over parallax clouds; gameplay stays paused until Play + first tap.
  - Full Settings Modal with Master Volume slider, Mute toggle, Camera Shake & FX toggle, Stats Reset confirmation, and Windows Fullscreen/Windowed + Resolution switcher (`1920x1080`, `1920x1200`, `1280x720`).
  - Desktop controls: Left-Click / `Space` / `Up Arrow` to flap, `Esc` to Pause/Resume/Close Settings, and Windows-only Quit buttons (hidden on Android/WebGL).
  - Full deterministic in-place reset on Restart & Main Menu (`Time.timeScale = 1f`, pipes, bird physics, popups, particles, audio, and sky phase).
- **Responsive Mobile Landscape (`ResponsiveWorld.cs`):** Locked to `LandscapeLeft` & `LandscapeRight`, edge-to-edge parallax across `16:9`, `16:10`, `19.5:9`, `20:9`, and `21:9`, with full Safe Area fitting and edge-to-edge modal dimming.
- **WebGL & Vercel Ready (`Assets/WebGLTemplates/LiquidGlass/`, `vercel.json`):** Full-viewport Liquid Glass WebGL loader template and preconfigured `vercel.json` MIME/compression headers.

---

## 📸 Screenshots (Original v1.1)

| Start Screen | Active Gameplay | Game Over |
| :---: | :---: | :---: |
| ![Start Screen](start.png) | ![Active Gameplay](gameplay.png) | ![Game Over Screen](gameover.png) |

---

## 🛠️ Builds & CI/CD

- **Automated Cloud Builds (Android + Windows + WebGL):** Defined in [.github/workflows/android-apk.yml](.github/workflows/android-apk.yml) using `GameCI` (`unity-builder@v4`). Pushing any `v*` tag automatically publishes **`FlappyBird.apk`**, **`FlappyBird-Windows.zip`**, and **`FlappyBird-WebGL.zip`** to [GitHub Releases](https://github.com/ShankVerse/FLAPPY_FLY-game/releases).
- **Local Build Entrypoints (`Assets/Editor/BuildScript.cs`):**
  - `BuildScript.BuildAndroidAPK` → `Builds/FlappyBird.apk` (also via `build-android-local.bat`)
  - `BuildScript.BuildWindowsPC` → `Builds/Windows/FlappyBird.exe`
  - `BuildScript.BuildWebGL` → `Builds/WebGL/` (with `vercel.json` bundled)

---

## Credits

Artwork: Basic 2D Side Scroller Art Kit by Jovial Games. Gameplay code & Liquid Glass Edition by Muppa Shashank (`ShankVerse`).
