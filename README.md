# DeepCore Tycoon — The Forge Edition

**Stylized Low-Poly 3D FPS Mining & Staged-Forge Tycoon Game** built for **204365 Human-Computer Interaction (HCI)** using **Unity 6 (`6000.7.1f1`, URP `17.7.0`)**, **Blender `5.3.1`**, and **FFmpeg**.

![Main Menu & 3-Slot Save Manager](docs/screenshots/Shot_11_Fitts_MenuShopTargets.png)

---

## Documentation & Submission Artifacts

- **Thai Academic HCI Report (30% Rubric):** [`docs/HCI_TERM_PROJECT_REPORT.md`](docs/HCI_TERM_PROJECT_REPORT.md) — Complete Design Thinking process, 4-Scene & Game System docs, UX/UI Theories Matrix, and **18 live Play-Mode screenshot analyses**.
- **GenAI Transparency Log:** [`docs/PROMPTS_AND_TOOLS_LOG.md`](docs/PROMPTS_AND_TOOLS_LOG.md) — Full trace of every AI tool, model, prompt summary, modified file, and verification result.
- **Screenshot Gallery:** [`docs/screenshots/`](docs/screenshots/) (`18` Full HD `1920×1080` captures).

---

## Quick Start

### Option 1: Play Windows Build Directly
Run the prebuilt standalone executable:
```text
Builds/Windows/DeepCoreTycoon.exe
```

### Option 2: Open in Unity Editor
1. Open **Unity Hub** (`Unity 6000.7.1f1`).
2. Add and open `MiningTycoon3D/`.
3. Open `Assets/Scenes/01_MainMenu_Hub.unity` and press **Play**.

---

## 4 Required Scenes & Gameplay Progression

| Scene | Role & Highlights |
| :--- | :--- |
| `01_MainMenu_Hub` | Live 3D quarry preview, 1-click **Continue Save** telemetry, **3-Slot Save Drawer** (with Overwrite/Delete confirmations), Settings (`Sensitivity`, `% Volume`, `FOV 60°–100°`, `Colorblind Mode`, `Reset Defaults`), & `[F1]` Guide. |
| `02_TrainingOutpost` | Controlled onboarding tutorial: learn 3-hit Pickaxe combo, `[Q]` Dash, Refinery Hopper deposit, starter machines, and step through the Express Mine Portal. |
| `03_DeepCore_OpenWorld` | Seamless 5-layer open world (`Surface Valley` ➔ `Deep Mine Shaft -18m` ➔ `Crystal Cavern -30m` ➔ `Frostspire Vault -36m` ➔ `Abyssal Caldera -56m`), **Staged Forge U-Pad (10 Sockets)**, `10` Ores (`○ ◆ ▲ ★ ✦`), `T1–T6` Pickaxes, armored monsters & boss weakpoints. |
| `04_CoreSanctuary_Victory` | Endgame Trophy Hall unlocked after building **Core Extractor (`$35,000 + 5✦`)**, run telemetry board, and 2-step **Prestige** confirmation (`+25% Ore Value`, Core cash cost `1.6^P`). |

| Staged Forge Refinery Chain | Multi-Zone Progression |
| :---: | :---: |
| ![Staged Forge](docs/screenshots/Shot_07_Nielsen2_RefineryMetaphor.png) | ![Progression](docs/screenshots/Shot_15_CogLoad_Progression3Scenes.png) |

---

## Controls & Grader Fast-Track

| Input | Action |
| :--- | :--- |
| `W A S D` / `Shift` / `Space` | Move, Sprint, Jump |
| `Mouse` | First-Person Look (`Sensitivity` & `FOV 60°–100°` configurable) |
| `Left-Click (LMB)` | 3-Hit Pickaxe Combo / Combat / Place Machine in Build Mode |
| `Q` | Combat Dash (`0.30s` invulnerability frames) |
| `E` | Interact (Foreman Moro NPC, Hopper, Portal, Fallen Forge Altar) |
| `1` / `2` / `3` | Hotbar (`Pickaxe`, `Dynamite Bomb`, `Ore Scanner Pulse`) |
| `B` / `1–8` / `X` | Toggle Factory Build Mode / Select Machine / Demolish (100% Refund) |
| `H` *(Hold)* | Emergency Recall back to Surface Refinery Base (keeps all ores) |
| `Tab` / `F1` / `Esc` | Upgrade Shop / Controls & Staged Forge Guide / Pause & Manual Save |

> **Grader Fast-Track:** Press **`[Esc]`** during gameplay and expand **`GRADER FAST-TRACK TOOLS`** in the Pause Menu to grant Cash/Essence, unlock all gear, jump directly between Scenes `S1–S4`, or trigger a Mine Collapse test.
