# Little Prince: The Tamed Star Adventure

[![Engine](https://img.shields.io/badge/Engine-Unity%206%20(URP%202D)-000000?logo=unity)](https://unity.com/)
[![Genre](https://img.shields.io/badge/Genre-2P%20Couch%20Co--op%20Puzzle%20Platformer-0F766E)](#overview)
[![Play Online](https://img.shields.io/badge/Play%20Online-itch.io%20WebGL-FA5C5C?logo=itch.io)](https://yaoy45678.itch.io/littleprince)

> **Play in browser now:** https://yaoy45678.itch.io/littleprince

## Overview

**Little Prince: The Tamed Star Adventure** is a 2D pixel-art couch co-op puzzle-platformer built in **Unity 6 (URP 2D)** for web browsers. Inspired by Antoine de Saint-Exupéry's *The Little Prince*, two players share a single screen as **the Little Prince** and **the Fox**, combining asymmetrical movement and interaction abilities across **six handcrafted planetary chapters**—from Asteroid B-612 to Earth's quiet river valley.

- **Genre:** 2D Cooperative Puzzle-Platformer (Local Couch Co-op)
- **Playtime:** ~25–40 minutes across 6 chapters (37 modular segments) with an illustrated storybook prologue & epilogue
- **Core Design Pillars:**
  1. **Complementary Dependence** — Neither character can clear a chapter alone; puzzles alternate leadership so both players stay essential.
  2. **Real-Time Communication** — Timed switches, pendulum crossings, and dual canal gates encourage timing callouts and couch co-op coordination.
  3. **Forgiving Experimentation** — Instant checkpoint resets, zero limited-life penalties, and recoverable puzzle objects keep pacing warm and frustration-free.
  4. **Storybook Cohesion** — Pixel art, ambient animations, orchestral music, iris transitions, and concise chapter dialogues deliver an emotional arc about friendship and farewell.

---

## Characters & Controls

Built on **Unity's New Input System** (`MultiPlayerInput.inputactions`), supporting out-of-the-box **Shared Keyboard** play on one laptop/PC as well as **dual Gamepads**.

### Asymmetrical Abilities

| Character | Signature Abilities | Cooperative Role |
| :--- | :--- | :--- |
| **Player 1 — Little Prince** | Single Jump + **Scarf Glide**, **Zipline Ride**, Prince-locked plates & heavy levers | Bridges wide chasms, operates heavy mechanisms and role-locked switches |
| **Player 2 — The Fox** | Agile **Multi-Jump** (with Air-Step VFX), **Bite / Hold Ropes**, Fox-locked plates | Reaches elevated ledges, severs tethered bridges/pulleys, navigates agile relay routes |

### Input Mapping

| Action | Player 1 (Little Prince) | Player 2 (Fox) | Gamepad (P1 / P2) |
| :--- | :---: | :---: | :---: |
| **Move** | `A` / `D` | `←` / `→` | Left Stick / D-Pad |
| **Jump** *(Hold to Glide for P1)* | `W` | `↑` | Button South (`A` / `×`) |
| **Interact / Advance Dialogue** | `E` | `J` | Button West (`X` / `□`) |
| **Grab / Use** *(Hold 0.4s to Drop)* | `Q` | `L` | Button North (`Y` / `△`) |
| **Special 1** *(P2: Bite Rope)* | — | `K` | Button East (`B` / `○`) |
| **Pause / Back** | `Esc` | `Esc` | `Start` / Button East |

---

## Six-Chapter Progression

| Chapter | Planet / Setting | Segments | Signature Cooperative Mechanics |
| :--- | :--- | :---: | :--- |
| **Chapter I** | **Asteroid B-612** (`Level01`) | 8 | Role plates, Fox multi-jump, Prince scarf glide, biteable ropes, rising stone bridges, lift relays, reuniting with the Rose |
| **Chapter II** | **The Golden Desert** (`Level02`) | 8 | Buried plates, co-op stone pushing, quicksand, desert gales & windmill bridges, aligning three sundials to awaken the Pyramid Star-Gate |
| **Chapter III** | **The King's Planet** (`Level03`) | 6 | Royal drawbridges, swinging pendulum platforms, twin gates, and a giant clock tower combining Hold / Latched / Timed relays |
| **Chapter IV** | **The Geographer's Planet** (`Level04`) | 6 | Giant book steps, rotatable map corridors, monsoon winds, ink-flower bridges, pulley balance scale, and the Great Desk (`ÉPHÉMÈRE`) |
| **Chapter V** | **The Lamplighter's Planet** (`Level05`) | 5 | Rapid day/night planetary rotation, phase platforms, shadow bridges & shade wagons, wick-oil relays, lighting the Great Lamp |
| **Chapter VI** | **Earth's Quiet River Valley** (`Level06`) | 4 | Guiding moonlight water across a dry riverbed, rope-pulled ferry raft, dual canal lock gates, and filling the hilltop Night Well |

---

## Key Features & Technical Highlights

- **Shared-Screen Dynamic Camera (`Level01Camera`):** Smoothly tracks both characters' midpoint, adjusts zoom as players separate, and displays directional edge arrows (`TravellerArrow`) when split across upper/lower routes.
- **Deterministic Signal & Puzzle System:** Modular `HoldSignal`, `LatchedSignal`, and `TimedSignal` components with visual glow/outline affordances (`IndicatorGlow`, `InteractionOutline`) and dedicated audio cues.
- **Storybook UI & Polish (`MainMenu.cs`, `LevelHUD.cs`):** Circular Iris Spotlight transitions, non-blocking dynamic input cards, auto-hiding checkpoint progress pips, Settings overlay (Fullscreen, URP Render Scale, Master Volume), and persistent `PlayerPrefs` save progression.
- **Easter Eggs & Secret Keepsakes (`EasterEggs/`):** 6 hidden literary keepsakes across Chapters I–VI (viewable in the Main Menu *Secrets* book), a 5-click Main Menu *Starlight Shower* secret, and an unlockable toggleable **Golden Stardust Trail** cosmetic.
- **WebGL-Optimized Asset Pipeline:** 707 production assets organized into conflict-free modular chapter folders with Sprite Atlas packing, Crunch compression, and pre-baked TMP SDF font atlases.

---

## Getting Started

### Play Online (Recommended)
No installation needed—play directly in your desktop browser with a friend on a shared keyboard or two gamepads:
👉 **[https://yaoy45678.itch.io/littleprince](https://yaoy45678.itch.io/littleprince)**

### Run Locally in Unity
1. Install **Unity 6** (with **Universal Render Pipeline / URP 2D** and optional **WebGL Build Support**).
2. Clone this repository:
   ```bash
   git clone https://github.com/Han0831/Little-Prince-Game.git
   ```
3. Open the project folder in **Unity Hub**.
4. Open the Main Menu scene (or any `Assets/Levels/Level01`–`Level06` scene) and press **Play**.

---

## Team Credits

Developed by a 7-member team for **DST61104 Games Development** (Taylor's University):

- **Han JiaChen** (`Han0831`) — Team Lead, Level Design (2 core chapters), Cross-Chapter Design Cohesion & Bug Fixing
- **Kendric Louis Wu**
- **LIU YAO**
- **Tsen Ken Yee**
- **Lai Weng Yan**
- **Wang HanXiao**
- **Liu ChenHui**
