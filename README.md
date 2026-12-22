# 🐦 Flappy Fly — 2D Arcade Flyer (Unity 6)

**Flappy Fly** is a handcrafted 2D endless arcade game built from scratch in **Unity 6 (`6000.6.12f1`)** using custom **C#** gameplay scripts, 2D rigidbody physics, and a responsive multi-platform UI. Developed solo as an original Game Jam entry for **Windows PC** and **Android Mobile**.

---

## 📸 In-Game Screenshots

| Start Screen | Active Gameplay | Game Over & Instant Restart |
| :---: | :---: | :---: |
| ![Start Screen](start.png) | ![Active Gameplay](gameplay.png) | ![Game Over Screen](gameover.png) |

---

## 🎮 Download & Play

Download the latest playable builds directly from **[Releases (`v1.1`)](https://github.com/ShankVerse/FLAPPY_FLY-game/releases/tag/v1.1)**:

| Platform | Release Asset | Compatibility & Controls |
| :--- | :--- | :--- |
| **Android Mobile** | `FlappyFly.apk` | Android 7.0+ (Universal ARM64 & ARMv7, Landscape) — **Tap screen** to flap |
| **Windows PC** | `FlappyFly-Windows.zip` | Windows 10 / 11 (64-bit) — Extract & run `FlappyFly.exe` (`Space` / `Left Click`) |

---
## 🛠️ Handcrafted Unity Architecture & Systems

Every core mechanic and pipeline stage in **Flappy Fly** was built and tuned directly inside the **Unity Editor** and **Visual Studio** without relying on pre-built game templates:

* **2D Physics & Flap Controller (`Player`):** Custom `Rigidbody2D` gravity tuning, upward velocity impulse on input, and collision detection against obstacles and ground boundaries.
* **Procedural Pillar Spawner (`PipeSpawner`):** Continuous instantiation of castle-pillar obstacle pairs with randomized vertical gap heights, timed spawn intervals, and off-screen object cleanup for stable frame rates.
* **Trigger-Based Scoring & UI Loop (`ScoreManager`):** Real-time HUD score counter (`OnTriggerEnter2D` scoring zones), clean `Start Panel` initialization, and zero-latency `Game Over` restart state.
* **Multi-Aspect Landscape Canvas:** Configured Unity `Canvas Scaler` (`1920×1080` reference resolution, `Scale With Screen Size`) and anchored HUD elements so scores and panels scale across 16:9, 18:9, and 20:9 displays without UI clipping.
* **Automated Android CI/CD Pipeline:** Custom **GitHub Actions** workflow (`GameCI` + `IL2CPP`) that compiles universal `ARM64` + `ARMv7` Android APKs directly from Unity source code on every push.

---

## Credits

Artwork: Basic 2D Side Scroller Art Kit by Jovial Games. Gameplay code by Muppa Shashank.

---

## 📂 Repository Structure

```text
FLAPPY_FLY-game/
├── Assets/
│   ├── Scenes/          # Primary playable game scene (SampleScene.unity)
│   └── ...              # 2D character sprites, castle obstacles, parallax clouds, and prefabs
├── ProjectSettings/     # Unity 6 player, 2D physics, orientation, and Android build settings
└── .github/workflows/   # Automated Unity Android APK build and GitHub Release workflow
