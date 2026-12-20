# DeepCore Tycoon V2 — Seamless Open-World Architecture Addendum

> **Status:** LOCKED VIA `/grill-me` (2026-12-20)
> **Rule:** Build & ship playable V2 `Builds/Windows/DeepCoreTycoon.exe` for user playtest FIRST. **Hold final 18 HCI report screenshots and Phase E report until the user plays and approves V2.**

---

## 1. Revised 4-Scene Seamless Open-World Structure (100% Compliant with 204365 4-Scene Rubric)

| # | Scene Name (`Assets/Scenes/`) | Role & Gameplay | Key HCI Principle Showcased |
|---|---|---|---|
| 1 | `01_MainMenu_Hub.unity` | Live 3D Valley Panorama with distant low-poly mountain ring + Play / Continue / Controls & Accessibility (`Sensitivity`, `MusicVol/SFXVol`, `Colorblind Mode`, `Reduce Shake`) | Fitts's Law, Accessibility, Rule of Thirds |
| 2 | `02_TrainingOutpost.unity` | Fast 60s interactive onboarding quarry: 1 Tin ore ➔ 1 Build Socket (`[B]`) ➔ 1 Cracked Rock (`[2]` Dynamite) ➔ 1 Dummy Crawler (telegraph demo) + **Express Tunnel Portal** to enter Open World immediately | Solves Reference Video Pain #1 (Onboarding), Progressive Disclosure |
| 3 | `03_DeepCore_OpenWorld.unity` | **Seamless Open-World Core Scene (ZERO loading screens between Base & Depths!):**<br>• **Surface Valley Base (`Y = 0m`):** Sculpted low-poly valley rim + **10-Socket Modular Build Grid (`[B]` Build Mode)** + Hopper ➔ Auto-Connect Conveyor ➔ Seller + Shop & Mine Entrance<br>• **Depth 1 — Upper Quarry Tunnel (`Y = 0m to -18m`):** Tin & Iron veins + Breakable Soft Rock walls<br>• **Depth 2 — Bioluminescent Crystal Cavern (`Y = -18m to -42m`):** Cobalt & Crystal veins, stalactites, Cracked Seal, **Crystal Crawler** monsters<br>• **Depth 3 — Abyssal Magma Core (`Y = -42m to -68m`):** Volcanic basalt chasm, glowing magma vents, Uranium & Unobtainium veins, **Magma Golem** guardians + Abyssal Core Shard | Spatial Mapping (`[B]` Grid), Norman Signifiers (red monster telegraph, 0:30 collapse alarm), Nielsen #3/#5 (100% refund demolish, safe `[H]` Recall & safe collapse evac) |
| 4 | `04_CoreSanctuary_Victory.unity` | **3D Interactive Core Reactor Trophy Hall:** Unlocked upon building the `$10,000` Final Core Extractor at Central Base. Displays spinning 3D Core Reactor, run stats (Cash, Ores, Monsters Defeated, Time), and interactive **Prestige Pedestal (`+25%` Value)** | Milestone Payoff (`craft-game-floors`), Closure & Replayability |

---

## 2. Four New Core V2 Systems

### 2.1 Modular Factory Build Grid + Auto-Connect (`[B]` Build Mode)
- **Central Base Plot (`03_DeepCore_OpenWorld`):** 10 modular floor sockets (`Socket_01`..`Socket_10`) arranged along an expandable serpentine/U-shaped conveyor spine between the fixed **Refinery Hopper** and **Seller Terminal** (plus 2 side **Auto-Miner** pads).
- **Controls:** Press **`[B]`** near Base to toggle Build Mode (HUD displays compact bottom toolbar: `[1]` Ore Cleaner `$350 ×1.5`, `[2]` Smelter `$200 ×2.0`, `[3]` Crystal Splitter `$800 ×2.0`, `[4]` Turbo Booster `$300 1.5× Speed`, `[5]` Auto-Miner `$2,200`, `[6]` Core Extractor `$10,000 [WIN]`, **`[X]` Demolish (100% Refund)**).
- **UX:** Hovering an empty socket renders a translucent green/red hologram preview of the selected machine; clicking places it with `Ease.OutBack` pop-in + sparks. Auto-Connect automatically routes the deterministic conveyor spline through all built machines (0% jams!).

### 2.2 Seamless Descending Mine + 5:00 Mine Collapse Timer & `[H]` Recall
- **Continuous Descending Ramp/Tunnel:** Gently sloped wide cavern ramp (`slope <= 24°`, smooth `CharacterController` walk/sprint both ways) with clear depth signposts (`-15m Quarry`, `-35m Crystal Depth`, `-60m Abyssal Core`) and glowing directional lantern beacons.
- **Breakable Rock Walls (`BreakableRockBlock`):** Block rich hidden pockets along the cave walls; breakable with matching Pickaxe tier or Dynamite `[2]`, and **fully regenerate** on every Mine Collapse!
- **Mine Collapse Timer (`5:00` Cycle):**
  - Top-center compact timer pill (`MINE RESET: 04:32`).
  - At `0:30`: turns amber/red + subtle seismic camera tremor (respects Reduce Shake) + siren cue + reminder `[H] Recall to Base`.
  - At `0:00`: dramatic cave-in fade ➔ safely teleports player back to Surface Base (`Y=0`) **keeping all backpack ores** ➔ regenerates all ore veins, breakable rock blocks, and cave monsters!
- **Instant `[H]` Recall to Base:** 1.5s channel bar returning player to Surface Base anytime from deep underground (also available in Grader Fast-Track to test Collapse immediately!).

### 2.3 Cave Monsters & Friendly Combat (`CaveMonsterAI` + Player HP)
- **2 Stylized Low-Poly Monsters:**
  1. **`Monster_CrystalCrawler.fbx`** (Depth 2 Crystal Cavern): Fast spider/beetle silhouette with glowing cyan/amethyst spines (`HP 60`, damage `20`, drops bonus `Crystal` ore directly into backpack on defeat!).
  2. **`Monster_MagmaGolem.fbx`** (Depth 3 Abyssal Core): Heavy horned basalt brute with glowing magma chest core (`HP 140`, damage `30`, drops bonus `Unobtainium` ore on defeat!).
- **HCI-First Combat Feedback:**
  - Patrols near rare ore clusters ➔ detects player within aggro range (`10m`) ➔ stops & projects a **glowing red Telegraph Ring + charge audio cue (`0.75s`)** before lunging (clear Norman Signifier!).
  - Player can strike with **Pickaxe (`[1]`)** or blast with **Dynamite (`[2]`)** (hit flash, knockback, damage numbers, death shatter VFX).
  - **Player HP (`100/100`):** Shown as compact heart/shield bar above Backpack when damaged (auto-regenerates slowly at Surface Base!). At `0 HP`: **safe Emergency Evac to Surface Base with 0 lost ores** (zero frustration for casual persona!).

### 2.4 Visual, VFX, UI Pill & Audio Polish (All 5 Pillars)
- **3D World Richness:** Replace flat perimeter box walls with ringed **modular sculpted low-poly cliffs, mountain horizon silhouette, tunnel arches, ceiling stalactites, glowing wall crystal clusters, and volcanic magma vents**.
- **Machine VFX & Belt Motion:** Animated scrolling chevron emissive offset on conveyors; rising smoke/ember particles on Smelters; cyan mist droplets on Ore Cleaners; gold coin spark burst at Seller Terminal; sparks on Pickaxe hits.
- **World-Space Dark Pill Backdrops:** Add semi-transparent `#0F172A` (`82%` alpha) rounded panel sprites behind **every** `TycoonPad` / `BuildSocket` billboard, `OreNode` Colorblind rarity badge (`○`/`◆`/`★`), and `Monster` HP bar so text pops crisply against both bright sandstone and dark basalt.
- **Audio & Biome BGM:** Soften harsh high-frequency synth edges (`ProceduralAudioManager`) + add gentle looping procedural **Biome Ambient BGM** that crossfades dynamically by player `Y` depth (`Surface Wind/Acoustic Pad ➔ Cavern Crystal Shimmer ➔ Abyssal Deep Bass Pulse`), bound to `MusicVol` / `SFXVol` sliders.

---

## 3. New V2 Blender Hero & Environment Asset Spec Table (`< 2,500 tris` each)

| # | File (`MiningTycoon3D/Assets/Models/*.fbx`) | Usage | Budget (Tris) | Dimensions (m) | Silhouette & Material Slots | Pivot & Animation Wrapper |
|---|---|---|---|---|---|---|
| 23 | `Monster_CrystalCrawler.fbx` | S2 Tutorial & S3 Depth 2 | `<900` | `1.5×0.9×1.7` | Faceted slate carapace + 6 angled legs + glowing cyan eyes & crystal back spikes | Pivot `Y=0`; child `Crawler_Body` for bob/lunge |
| 24 | `Monster_MagmaGolem.fbx` | S3 Depth 3 (Abyssal) | `<1,200` | `2.0×2.6×1.6` | Broad basalt shoulders + glowing magma chest core & eyes + heavy fists | Pivot `Y=0`; child `Golem_Upper` for stomp/slam |
| 25 | `Env_CliffWall_Modular.fbx` | S1, S2, S3 Valley Rim | `<600` | `10.0×8.0×4.5` | Layered faceted canyon cliff face (Sandstone + Grass cap + Slate strata) | Pivot `Y=0`, flat back |
| 26 | `Env_TunnelArch.fbx` | S3 Mine Entrance & Ramp | `<500` | `6.5×5.2×4.0` | Timber/steel braced mine portal & cave rib arch with hanging lantern (`Mat_AmberTrim`) | Pivot `Y=0`, open center pass-through |
| 27 | `Env_StalactiteCluster.fbx` | S3 Depth 2 & 3 Ceiling | `<350` | `2.4×3.2×2.4` | 3 sharp inverted slate/basalt spikes + small emissive crystal tips | Pivot top (`Z=0` ceiling anchor) |
| 28 | `Env_MagmaPoolVent.fbx` | S3 Depth 3 Floor | `<400` | `4.0×0.9×4.0` | Cracked basalt crater rim surrounding recessed glowing `Mat_MagmaEmissive` core | Pivot `Y=0` |
| 29 | `Env_BreakableRockBlock.fbx` | S2 & S3 Diggable Pockets | `<350` | `3.2×2.8×1.4` | Stacked rough rock barrier with glowing ore/fissure seams | Pivot `Y=0` |
| 30 | `Prop_BuildSocket.fbx` | S2 & S3 Central Base Grid | `<320` | `2.6×0.14×2.6` | Industrial square corner brackets + recessed cyan/amber hologram grid plate | Pivot `Y=0` |
| 31 | `Prop_CoreReactorHall.fbx` | S4 Victory Sanctuary | `<1,800` | `5.5×6.5×5.5` | Monumental octagonal containment pedestal + 3 angled energy pylons + spinning floating Core crystal (`Core_Crystal` child!) | Pivot `Y=0`; `Core_Crystal` child wrapper |
