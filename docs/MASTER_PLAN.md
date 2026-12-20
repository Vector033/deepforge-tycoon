# DeepCore Tycoon — Master Blueprint (204365 HCI Term Project)

> **Status:** APPROVED ARCHITECTURE (Locked via `/grill-me` on 2026-12-20)
> **Planner Session:** Neon (Architecture, HCI/UX Design, QA Review)
> **Execution Sessions:** Hydrogen (Phases A ➔ E via `docs/HYDROGEN_HANDOFF_PROMPTS.md`, `< 50%` context per phase)

---

## 0. Research & Environment Audit Summary

### 0.1 Course Rubric & Lecture Alignment (`HCI_204365_Term_Project.pdf` + `doc/*.pdf`)
- **Course / Deadline:** 204365 Human-Computer Interaction (Individual, **30% total grade**, Mango Canvas, due **8 Jan 2570 / 2027, 23:59**).
- **Rubric Breakdown:**
  1. **System-Wide Design Thinking (8%)** — Empathize, Define, Ideate, Prototype, Test + clear causal chain from user insights to game features.
  2. **3D Game Build — 4 Scenes (10%)** — Playable 4-scene build (Windows Desktop `.exe` + optional WebGL), smooth FPS, cohesive loop & UX.
  3. **UX/UI Theories & Principles Application (8%)** — Accurate theoretical mapping backed by annotated in-game screenshots.
  4. **GenAI Transparency & Dev Tools Documentation (4%)** — Complete `docs/PROMPTS_AND_TOOLS_LOG.md` naming every AI tool, model, prompt, engine, IDE, and library.
- **Direct Lecture Integration (`doc/*.pdf`):**
  - `CH1 - HCI.pdf`: HCI goals (Usability, Safety, Utility, Effectiveness, Efficiency); **Gibson vs. Don Norman Affordance** (`Actual Affordance`, `Perceived Affordance` via Signifiers, avoiding Hidden/False Affordances, intentional **Anti-Affordance** on locked gates).
  - `Chapter2_HCI.pdf`: Concept-first design, Color Wheel harmonies, **60-30-10 Color Ratio Rule** (60% terrain/architecture, 30% machinery/structures, 10% interactive/emissive accents).
  - `Chapter3_HCI.pdf`: Scannable text (*"ยาวไปไม่อ่าน"*), Sans-serif vs. Display typography hierarchy, visual gauges over dense tables, **Rule of Thirds**, **Leading Lines**, **White/Negative Space**, **Repetition**, and audio mood/SFX cues.
  - `Chapter 5.pdf` & `clean_Design_Thinking_and_Empathy_Mapping.pdf`: UX = **Perception (การรับรู้)** + **Feeling (ความรู้สึก)**; IDEO 5-step iterative Design Thinking; **Persona (Identity)** paired with **Empathy Map (Behavior X-ray: Says, Thinks, Does, Feels + See, Hear + Pains, Gains)**.
  - `Chapter 6.pdf` & `clean_สรุป_HCI_บทที่_2-3_Define___Ideate.pdf`: Customer/User Persona + **4 Step Sketch** (`Note taking -> Idea writing -> Crazy 8's -> Solution Sketch`).
  - `GENAI_2.pdf`: Hallucination, knowledge cutoff, and bias verification discipline (documented in `docs/PROMPTS_AND_TOOLS_LOG.md`).

### 0.2 Reference Video & Wiki Telemetry (`youtu.be/yN87TgZtj_4` & `umt.miraheze.org`)
- **Video Analyzed:** *"SPENDING 100 DAYS In Ultimate Mining Tycoon (FULL MOVIE)"* by Fleexi (`50:38`, 24 chapters).
  - *Evidence Note:* Full English captions (`.vtt`, 416 KB) and chapter timeline extracted via `watch`; raw video frames returned YouTube `HTTP 403` (Deno/yt-dlp n-challenge), so visual layout derives from the transcript's explicit UX callouts, the *Ultimate Mining Tycoon* Miraheze Wiki, and Unity `craft-game-floors` standards.
- **Core Reference Loop (Wiki + Transcript):** Mine ores (`[01:05]`, starter backpack caps at 8 ores) ➔ Deposit into Factory Hopper (`[04:22]`) ➔ Process via Conveyor / Ore Cleaner (`[07:37]`) / Smelter (`[08:33]`) / Multiplier (`[31:01]`) ➔ Sell at Seller (`[08:08]`) ➔ Upgrade Pickaxe (`[06:36]`, `[13:45]`), Backpack (`[07:14]`), Dynamite (`[05:24]`, `[17:35]`) ➔ Unlock deeper tiers (`[09:21]`).
- **4 Real Player UX Pain Points Observed in Transcript (Directly Fueling Our HCI Design):**
  1. **Ambiguous Tutorial Prompts** (`[02:25]`, `[05:00]`): *"Wait, what does that mean, man? ... the game should give me a bit more tutorial, man. I don't even know what I'm doing still."* ➔ **Fix:** Single-line top-right Objective Tracker + world-space leading beams/arrows.
  2. **Poor Spatial Mapping After Buying Machines** (`[07:37]`): *"So, we've got an ore cleaner. Where's it at? Where's the ore cleaner at?"* ➔ **Fix:** **Slot/Pad-Based Tycoon** — standing on a glowing pad and pressing `E` materializes the machine directly on that pad with pop-in VFX.
  3. **Opaque Difficulty Lockout** (`[09:21]`): *"This area is too difficult... Why is it saying it's too difficult?"* ➔ **Fix:** Explicit Anti-Affordance HUD tooltip (`Requires Crystal Pickaxe — Power 25`) + lock icon + metallic clang.
  4. **Conveyor Jams & Free-Build Confusion** (`[11:42]`): *"Why is the bar stuck here? Am I stupid? ... This is a bit confusing now."* ➔ **Fix:** Fixed, guaranteed-flow **Deterministic Waypoint Conveyor Spine** where each unlocked machine cleanly snaps into the processing chain.

### 0.3 Current Workspace & Toolchain Audit
| Component | Verified State | Required Action |
|---|---|---|
| **Workspace Root** | `c:\Users\User\Desktop\HCI_204365_Term_Project` | Store Blender scripts in `scripts/blender/`, docs in `docs/` |
| **Unity Project** | `MiningTycoon3D` — **Unity `6000.7.1f1`** (`1920x1080` default) | Snapshot `Temp/restore/` before pipeline/UI changes |
| **Render Pipeline** | Currently **Built-in RP** (`m_CustomRenderPipeline: {fileID: 0}`), empty `Assets/` | **Phase B0:** Install `com.unity.render-pipelines.universal`, create HDR URP Asset + Global Volume (`ACES` + `Bloom` + `Color Adjustments`) |
| **Input & UI Packages** | `activeInputHandler: 0`; `com.unity.ugui` & `com.unity.inputsystem` not yet installed | **Phase B0:** Install `com.unity.ugui` + `com.unity.inputsystem` (`Active Input Handling = Both`), import **TMP Essential Resources** (`TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false)`) |
| **Unity-MCP Bridge** | `com.ivanmurzak.unity.mcp` `2.1.1` installed; `.agent/skills` (`unity-mcp-cli`) active (`http://localhost:22642`) | Use CLI Skills mode (~8 tokens/skill), enable `screenshot-game-view` for QA/HCI report captures |
| **Blender** | `C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe` | Run headless `blender --background --python` in Phase A to generate all 18 Hero + Biome `.fbx` models |

---

## 1. Locked Architecture Decisions (Resolved via `/grill-me`)

| # | Design Branch | Locked Decision | Downstream Impact |
|---|---|---|---|
| 1 | **3D Assets & FPS Controller** | **100% Blender `bpy` Low-Poly Kits + Custom URP-Native FPS Controller** | Zero manual Asset Store imports; full control over `<2,500 tris` poly budgets, `Palette.cs` cohesion, and Starter Assets `NestedParent_Unpack` hierarchy parity. |
| 2 | **UI Framework** | **`uGUI` + `TextMeshPro` (`com.unity.ugui`) unified** | Single UI pipeline across Screen-Space Overlay (Menus/HUD/Shop) and 3D World-Space Pad billboards + floating `+$` text. |
| 3 | **Language Split** | **English In-Game UI + Thai HCI Academic Report (with English UX/UI terms)** | Crisp scannable HUD with standard TMP SDF font (zero Thai vowel-clipping risk); course deliverables written in natural academic Thai for Mango Canvas. |
| 4 | **Conveyor Simulation** | **Deterministic Waypoint Conveyor** | Smooth belt travel + automatic visual mesh swap (`Raw ➔ Cleaned ➔ Ingot`), **0% jam risk**, `60+ FPS`, directly solves Reference Video Pain Point #4. |
| 5 | **Pacing & Grading Support** | **8–12 Min Full Progression + Tucked "Grader Fast-Track" Drawer in Pause Menu** | Snappy organic loop from Scene 1 ➔ 4 + Prestige, plus unobtrusive instructor Demo Cash / Scene Jump tools inside `Esc` Pause menu. |
| 6 | **Hotbar `[1–3]` Depth** | **Full Functional Trio** | `[1]` Tiered Pickaxe (hitstop + combo pitch + Anti-Affordance lock), `[2]` Arc-Thrown AoE Dynamite (+ Scene 3 Cracked Wall), `[3]` 3D Pulse Ore Scanner (6s emissive highlight + distance beacons in dark caverns). |
| 7 | **Build Target & Audio** | **Windows Desktop `.exe` Primary + C# Procedural Audio Synthesizer (+ Optional WebGL)** | Zero external audio copyright/missing-clip risks; dynamic combo pitch & mixer `MusicVol`/`SFXVol` sliders out of the box; WebGL tested as bonus if Unity WebGL module is present. |

---

## 2. System-Wide Design Thinking (8% Rubric)

### 2.1 Empathize: Target User Persona & Empathy Map

#### User Persona (Customer/User Persona — *Identity Axis*)
| Attribute | Profile |
|---|---|
| **Name / Archetype** | **"Beam" (บีม)** — 20-year-old Computer Science Undergraduate & Casual PC Tycoon Player |
| **Gaming Habits** | Plays 20–40 min study breaks on Windows laptop (Mouse + Keyboard); enjoys *Roblox Mining Tycoon*, *Minecraft*, *Satisfactory* light loops |
| **Tech & Accessibility** | Plays in bright dorm rooms or late at night; prefers readable HUDs, adjustable mouse sensitivity, and instant visual cues over walls of text |
| **Core Goals** | Feel steady "mine ➔ upgrade ➔ automate" dopamine hits within 2 minutes; reach endgame prestige in a single 8–12 min session without reading a wiki |
| **Frustrations** | Getting lost in dark caves, forgetting where a bought machine went, getting blocked by hard rocks with no explanation, cluttered menus |

#### Empathy Map (*Behavior X-Ray Axis* — Synthesized from Video Telemetry & Target Cohort)
| Quadrant | Observed / Synthesized Insights |
|---|---|
| **SAYS** | *"Where did the Ore Cleaner I just bought go?"* · *"Why can't I break this blue rock?"* · *"Just show me what to buy next!"* |
| **THINKS** | *"Is my backpack full yet?"* · *"Should I upgrade my Pickaxe or buy the Smelter first?"* · *"Hope my ores don't get stuck on the belt."* |
| **DOES** | Clicks rapidly on nearest glowing ore; runs straight toward bright colored pads; opens Shop only when cash spikes; tests `WASD`/`E`/`Left-Click` intuitively |
| **FEELS** | **Satisfied** when ores pop, chime, and turn into floating `+$` numbers; **Confused/Anxious** when tutorials are vague or progress stalls |
| **SEES** *(External)* | Low-poly colorful ores, glowing ground purchase pads, moving conveyor belts, HUD progress bars, lighting shifts between surface and deep caves |
| **HEARS** *(External)* | Rising pitch pickaxe clinks, ore shatter pops, conveyor hum, cash register *cha-ching*, muffled dynamite rumble |
| **PAINS** | 1) Ambiguous onboarding, 2) Broken spatial mapping on machine purchases, 3) Unclear tier lockouts, 4) Conveyor jams / visual clutter in dark caverns |
| **GAINS** | 1) Zero-confusion spatial slot pads, 2) Crisp `<100ms` audiovisual mining & cash feedback, 3) Clear 3-tier depth progression to a satisfying Prestige climax |

### 2.2 Define: Problem Statement & HMW
- **Problem Statement:** Casual PC players enjoy first-person mining tycoons for tactile progression, but frequently abandon them early due to ambiguous onboarding, hidden machine placement, unexplained tier lockouts, and high cognitive load in factory menus.
- **How Might We (HMW):** How might we design a 4-scene stylized low-poly 3D FPS Mining Tycoon where **spatial affordances, `<100ms` multisensory feedback, and progressive disclosure** make the entire *Mine ➔ Refine ➔ Automate ➔ Descend* loop self-explanatory without text-heavy tutorials?

### 2.3 Ideate: Core Concept, 4-Step Sketch & 4-Scene User Flow
- **Game Title:** **DeepCore Tycoon**
- **Controls:** `WASD` Move, `Mouse` Look, `Left-Click` Use Equipped Tool, `E` Interact / Deposit / Buy Pad / Enter Gate, `1–3` Hotbar (`1` Pickaxe, `2` Dynamite, `3` Ore Scanner), `Tab` Upgrade Shop, `Esc` Pause & Grader Fast-Track.
- **4-Step Sketch (`Chapter 6`):**
  1. *Note Taking:* 4 real pain points + 4 locked scenes.
  2. *Idea Writing:* Free-grid belts vs. slot-pad tycoon vs. drone haulers vs. minecart rails.
  3. *Crazy 8's:* (1) World hopper gauge · (2) Glowing Green/Red floor pads · (3) Hitstop + rising pitch pickaxe · (4) 3D Pulse Ore Scanner (`3`) · (5) Deterministic fixed-spine conveyor · (6) Colorblind shape glyphs · (7) Scene 3 Cracked Crystal Wall · (8) Live 3D rotating diorama menu.
  4. *Solution Sketch:* Unified **Slot/Pad Tycoon + Deterministic Conveyor Spine** combining #2–#8 across 4 biomes.

```mermaid
flowchart TD
    S1["Scene 1: 01_MainMenu_Hub<br/>Live 3D Quarry Diorama + Orbit Cam<br/>Play / Continue / Controls & Accessibility"]
    S1 -->|Click Play or Continue| S2

    subgraph CORE_LOOP["Core Gameplay Loop (Repeats & Evolves Across Scenes 2-4)"]
        direction LR
        M["1. Mine Ores<br/>Pickaxe (1) / Dynamite (2) / Scanner (3)"] --> B["2. Fill Backpack<br/>HUD Fill Bar + Full Alert"]
        B --> H["3. Deposit at Hopper (E)<br/>Batch Eject onto Conveyor"]
        H --> R["4. Deterministic Conveyor<br/>Cleaner -> Smelter -> Splitter -> Seller"]
        R --> C["5. Earn Cash (+$)<br/>Buy World Pads (E) or Shop (Tab)"]
        C --> M
    end

    S2["Scene 2: 02_SurfaceQuarry<br/>Daylight Outdoor Quarry (Tin & Iron)<br/>Starter Plot: Hopper -> Conveyor -> Smelter -> Seller"]
    S2 --> CORE_LOOP
    S2 -->|"Buy Depth Gate Pad ($500) + Press E"| S3

    S3["Scene 3: 03_CrystalCavern<br/>Bioluminescent Underground (Cobalt & Crystal)<br/>Upgraded Plot: + Ore Cleaner + Splitter/Multiplier + Dynamite Wall"]
    S3 -->|"Buy Cavern Elevator Pad ($2,500) + Press E"| S4
    S3 -.->|"Return Lift"| S2

    S4["Scene 4: 04_AbyssalCore<br/>High-Contrast Magma Core (Uranium & Unobtainium)<br/>Mega-Refinery + Auto-Miner + Final Core Extractor"]
    S4 -->|"Complete Core Goal ($10,000)"| WIN["Prestige / Victory Summary Overlay<br/>Run Stats + Prestige (+25% Value) or Main Menu"]
    WIN -->|Prestige Loop| S2
    WIN -->|Return| S1

    PAUSE["Pause / Upgrade Shop Overlay (Esc / Tab)<br/>Gear | Explosives | Plot & Depth | Accessibility | Grader Fast-Track"]
    S2 -.->|Tab / Esc| PAUSE
    S3 -.->|Tab / Esc| PAUSE
    S4 -.->|Tab / Esc| PAUSE
```

### 2.4 Wireframe Specs & Economy Pacing (`8–12 Min` Target)
- **Economy Progression Table:**
  - **Ores:** Tin (`$15`, Power `5`), Iron (`$30`, Power `10`) in S2 · Cobalt (`$80`, Power `20`), Crystal (`$150`, Power `25`) in S3 · Uranium (`$350`, Power `50`), Unobtainium (`$700`, Power `75`) in S4.
  - **Processing Multipliers:** Raw (`×1.0`) ➔ Ore Cleaner (`×1.5`, S3/S4) ➔ Smelter (`×2.0`, S2–S4) ➔ Splitter/Multiplier (`×2.0`, S3/S4) ➔ Max Refined Value `×6.0`!
  - **Shop Upgrades (`Tab` — 3 Tabs × 3 Cards max):**
    - *Gear:* Pickaxe T2 Crystal (`$300`, Power `25`), Pickaxe T3 Core (`$1,800`, Power `80`), Backpack Upgrades (`8 -> 16` `$150`, `16 -> 32` `$600`, `32 -> 64` `$1,800`).
    - *Explosives:* Dynamite Pack ×3 (`$120`), Blast Radius+ (`$450`), Fuse/Cooldown Boost (`$900`).
    - *Plot & Depth:* Scanner Range+ (`$250`, `20m -> 40m`), Conveyor Speed+ (`$400`, `1.5x`), Auto-Sell Bonus (`$1,200`, `+25%`).
  - **World Purchase Pads (`E`):**
    - S2: Basic Smelter (`$150`), Conveyor Boost (`$250`), Depth Gate to S3 (`$500`).
    - S3: Ore Cleaner (`$600`), Smelter Mk2 (`$900`), Splitter/Multiplier (`$1,400`), Cavern Elevator to S4 (`$2,500`).
    - S4: Auto-Miner Rig (`$3,000`), Mega-Refinery Upgrade (`$5,000`), Final Core Extractor (`$10,000` ➔ Victory/Prestige).
- **UI Layouts (`uGUI` + `TMP`, `1920x1080` Canvas Scaler Match `0.5`):**
  - **Main Menu (`01_MainMenu_Hub`):** Live 3D quarry diorama (5°/s orbit), left-third dark scrim (`#0F172A` 75%), `360×64px` Play/Continue CTA, `360×54px` Controls & Accessibility Settings toggle (Sensitivity `0.2–3.0`, `MusicVol`/`SFXVol`, Colorblind Icon Mode, Reduce Screen Shake), Quit.
  - **FPS HUD:** Top-left Cash (`$`) + Depth Pill; Top-right 1-line Objective Tracker + `[Tab] Shop / [Esc] Pause`; Center Dynamic Crosshair + Ore HP Bar + Context `[E]` prompt; Bottom-left Animated Backpack Fill Bar (`12/16`, yellow `>80%`, red `100% FULL`); Bottom-center 3-slot Hotbar (`[1] Pickaxe`, `[2] Dynamite`, `[3] Scanner`).
  - **Pause Menu (`Esc`):** `Time.timeScale = 0`, unscaled UI tweens, Resume / Settings / Main Menu + collapsible **"Grader Fast-Track"** drawer (`+$1,000 Demo Cash`, `+$10,000 Demo Cash`, `Jump to Scene 2 / 3 / 4`, `Unlock All Gear`).
  - **World-Space Pad UI:** Billboard `1.8m` above glowing pad (`2.2m × 2.2m`): Icon + Machine Name + Cost + Green (`#22C55E` + `✓`) / Red (`#EF4444` + `✕` + delta) / Slate (`#64748B` + Lock).

---

## 3. UX/UI Theories & Principles Matrix + 18-Shot Report List (8% Rubric)

| UX/UI Theory | Sub-Concept | Implementation in *DeepCore Tycoon* | Screenshot Shot ID |
|---|---|---|---|
| **Norman's Design Principles** (`CH1`) | Actual & Perceived Affordance | Protruding beveled ore veins, sloped Hopper funnel, raised glowing floor pads | `Shot_01_Affordance_OreHopper.png` |
| | Signifiers | Dynamic crosshair icons, glowing pad rings + billboards, glowing fissures on S3 Dynamite wall | `Shot_02_Signifiers_CrosshairWall.png` |
| | Anti-Affordance | Red padlock + explicit text (`Need Crystal Pickaxe — Power 25`) + metallic spark rejection | `Shot_03_AntiAffordance_LockedOre.png` |
| | Feedback (`<100ms`) | White flash + crack + 50ms hitstop + chip burst + rising pitch clink; floating `+$` + coin chime | `Shot_04_Feedback_MiningAndSeller.png` |
| | Spatial Mapping & Constraints | Pad purchase spawns machine directly on pad; fixed deterministic conveyor spine prevents jams | `Shot_05_SpatialMapping_PadBuild.png` |
| **Nielsen's 10 Heuristics** | #1 Visibility of System Status | Animated Backpack bar (`100% FULL` pulse), Ore HP bar, Depth pill, Conveyor flow | `Shot_06_Nielsen1_BackpackFull.png` |
| | #2 Match System & Real World | Real industrial metaphors (Hopper, Smelter coals, Dynamite fuse, Cavern Elevator) | `Shot_07_Nielsen2_RefineryMetaphor.png` |
| | #3 User Control & Freedom | `Esc` Pause + Return Lift between scenes + Grader Fast-Track drawer | `Shot_08_Nielsen3_PauseAndReturn.png` |
| | #5 Error Prevention | Disabled unaffordable pads + exact `$` delta; Dynamite fuse warning ring | `Shot_09_Nielsen5_ErrorPrevention.png` |
| | #6 Recognition Over Recall | Always-visible `[1][2][3]` hotbar + `[E]` contextual prompts + 1-line Objective | `Shot_10_Nielsen6_HotbarObjective.png` |
| **Fitts's Law** | Target size & distance | `360×64px` Menu buttons, `240×52px` Shop Buy buttons, generous `2.2m` pad trigger | `Shot_11_Fitts_MenuShopTargets.png` |
| **Hick's Law** | Choice latency cap | Shop capped at 3 tabs × max 3 cards; Hotbar capped at 3 tools | `Shot_12_Hicks_Shop3Cards.png` |
| **Gestalt Principles** | Proximity & Similarity | Corner-grouped HUD zones; uniform pad & billboard visual language | `Shot_13_Gestalt_HUDLayout.png` |
| | Figure-Ground & Common Fate | Emissive ores pop off dark rock; animated belt chevrons show flow direction | `Shot_14_Gestalt_CavernContrast.png` |
| **Cognitive Load Theory** | Progressive Disclosure | S2 (Mine+Smelter) ➔ S3 (+Cleaner/Splitter/Dynamite) ➔ S4 (+AutoMiner/Core) | `Shot_15_CogLoad_Progression3Scenes.png` |
| **Game Accessibility** | Colorblind Dual-Coding | Distinct 3D silhouettes + geometric rarity glyphs (`○`/`◆`/`★`) + `✓`/`✕` pad badges | `Shot_16_A11y_ColorblindCompare.png` |
| | Motor & Sensory Comfort | Mouse Sensitivity, `MusicVol`/`SFXVol`, Reduce Shake toggle, crisp `>=18px` TMP text | `Shot_17_A11y_SettingsPanel.png` |
| **Graphic Design** (`CH2`/`CH3`) | 60-30-10 Rule & Leading Lines | 60% terrain / 30% machinery / 10% glowing accents; belt & beacon leading lines | `Shot_18_ColorRule_AbyssalCore.png` |

---

## 4. Design-Before-Modeling Blender Asset Blueprint (`blender-pipeline`)

### 4.1 Three-Line Art Bible & `Palette.cs` Tokens
1. **Style:** *Tactile Stylized Low-Poly Industrial Mining* — faceted beveled silhouettes, zero default gray materials, matte terrain vs. crisp steel machinery & emissive mineral accents.
2. **Biome Palettes (60-30-10):**
   - **S1 & S2 (Surface Quarry):** 60% `#C29B6B` Sandstone / `#6E8B5A` Grass · 30% `#475569` Steel / `#8B5A2B` Timber · 10% `#F59E0B` Amber + `#CBD5E1`/`#B45309` Tin/Iron.
   - **S3 (Crystal Cavern):** 60% `#1E293B` Deep Slate · 30% `#334155` Reinforced Steel · 10% `#38BDF8` Cobalt + `#C084FC` Crystal.
   - **S4 (Abyssal Core):** 60% `#18181B` Basalt · 30% `#3F3F46` Titanium · 10% `#84CC16` Uranium + `#F97316` Magma + `#EC4899` Unobtainium.
   - **Semantic:** Affordable `#22C55E` · Unaffordable `#EF4444` · Locked `#64748B` · Scrim `#0F172A` (75% alpha).
3. **Mood:** Warm sunlit quarry + horizon fog (`0.002`) ➔ Cool bioluminescent crystal point lights ➔ High-contrast volcanic rim lighting + HDR ACES Bloom.

### 4.2 Hero & Biome Asset Spec Table (All `< 2,500 tris`)
| # | File (`Assets/Models/*.fbx`) | Scene | Budget | Dimensions (m) | Key Silhouette & Material Slots | Pivot & Collider Rules |
|---|---|---|---|---|---|---|
| 1 | `Tool_Pickaxe_T1_Iron.fbx` | S2–S4 | `<500` | `0.15×0.75×0.45` | Timber handle + beveled iron head | Pivot grip bottom; no collider |
| 2 | `Tool_Pickaxe_T2_Crystal.fbx` | S3–S4 | `<700` | `0.18×0.78×0.50` | Steel shaft + glowing cyan/violet crystal blades | Pivot grip bottom; no collider |
| 3 | `Tool_Pickaxe_T3_Core.fbx` | S4 | `<900` | `0.20×0.82×0.55` | Titanium frame + plasma orange/magenta edge | Pivot grip bottom; no collider |
| 4 | `Tool_DynamiteBundle.fbx` | S2–S4 | `<550` | `0.16×0.32×0.16` | 3 crimson sticks + dark straps + amber fuse | Pivot center; `CapsuleCollider` on thrown prefab |
| 5 | `Tool_OreScanner.fbx` | S2–S4 | `<600` | `0.22×0.26×0.18` | Handheld radar dish + glowing cyan screen | Pivot grip bottom; no collider |
| 6 | `OreNode_Tier1_TinIron.fbx` | S2 | `<650` | `1.6×1.4×1.6` | Boulder base + cubic metallic nuggets | Pivot `Y=0`; 1 `SphereCollider` |
| 7 | `OreNode_Tier2_CrystalCobalt.fbx` | S3 | `<850` | `1.6×1.9×1.6` | Dark slate base + tall hexagonal crystal spires | Pivot `Y=0`; 1 `CapsuleCollider` |
| 8 | `OreNode_Tier3_Abyssal.fbx` | S4 | `<1000` | `1.8×1.8×1.8` | Jagged basalt + glowing cracked core shards | Pivot `Y=0`; 1 `SphereCollider` |
| 9 | `OreChunk_Raw.fbx` / `Cleaned.fbx` / `Ingot.fbx` | S2–S4 | `<150` ea | `0.35×0.35×0.35` | Icosphere (Raw) / Octahedron (Cleaned) / Trapezoid Bar (Ingot) | Pivot center; no Rigidbody needed (waypoint driven) |
| 10 | `Machine_RefineryHopper.fbx` | S2–S4 | `<950` | `2.4×2.2×2.4` | Wide sloped amber-trim funnel over iron chute | Pivot `Y=0`; 1 `BoxCollider` + trigger |
| 11 | `Machine_ConveyorSegment.fbx` | S2–S4 | `<450` | `1.6×0.6×3.0` | Steel side rails + dark belt + glowing chevrons | Pivot `Y=0`; 1 `BoxCollider` |
| 12 | `Machine_OreCleaner.fbx` | S3–S4 | `<1250` | `2.2×2.4×2.6` | Archway wash-hood (`#38BDF8` accents) | Pivot `Y=0`; 2 side pillar `BoxCollider`s |
| 13 | `Machine_SmelterFurnace.fbx` | S2–S4 | `<1450` | `2.4×2.8×2.8` | Chimney furnace + glowing fire mouth (`#F97316`) | Pivot `Y=0`; hollow side `BoxCollider`s |
| 14 | `Machine_SplitterMultiplier.fbx` | S3–S4 | `<1150` | `2.4×2.2×2.6` | Crystal laser prism arch (`#C084FC`) | Pivot `Y=0`; side `BoxCollider`s; prism child in wrapper |
| 15 | `Machine_SellerTerminal.fbx` | S2–S4 | `<1100` | `2.4×2.6×2.2` | Receiver vault + green cash monitor (`#22C55E`) | Pivot `Y=0`; 1 `BoxCollider` |
| 16 | `Machine_AutoMiner.fbx` | S4 | `<1650` | `2.6×3.4×2.6` | Tripod drill rig + spinning lime auger (`#84CC16`) | Pivot `Y=0`; 1 `BoxCollider`; auger in wrapper |
| 17 | `Prop_DepthGate.fbx` & `Prop_CavernElevator.fbx` | S2–S4 | `<1550` ea | `4.0×4.2×2.2` | S2 Blast-door mine arch; S3 Industrial lift cage | Pivot `Y=0`; door in wrapper |
| 18 | `Prop_PurchasePad.fbx` | S2–S4 | `<300` | `2.2×0.14×2.2` | Beveled octagonal frame + recessed emissive plate | Pivot `Y=0`; 1 trigger `BoxCollider` |
| 19 | `Env_LowPolyKit.fbx` *(Bonus Props)* | S1–S4 | `<800` ea | Modular | Stylized Pine Tree, Quarry Boulder, Cavern Stalactite/Pillar, Cracked Dynamite Wall, Basalt Spire | Pivot `Y=0`; trunk/simple colliders only |

- **Blender Export Contract:** Metric `1.0`, `Ctrl+A` Apply All Transforms, outside normals (`Shift+N`), Bevel `0.03–0.05`, FBX `MESH` only, `-Z Forward`, `Y Up`, `Apply Modifiers = True`, `Smoothing = Face`, `Bake Space Transform = True`.

---

## 5. Unity 6 URP + `Unity-MCP` Execution Guardrails & 5-Phase Order

### Mandatory Guardrails (Every Hydrogen Session)
1. **Context Cap `< 50%`:** Execute **1 Phase per fresh Hydrogen session**; update `docs/PROGRESS.md` and `docs/PROMPTS_AND_TOOLS_LOG.md` at phase end.
2. **Never Edit in Play Mode:** Confirm Play Mode is stopped before any `rql` / scene / asset mutation.
3. **Separate C# & Editor Batch Commands:** Edit/create `.cs` scripts first ➔ run `unity-mcp-cli compile` (verify 0 errors) ➔ then run `rql` scene mutations.
4. **Parent Wrapper Rule:** Every animated object (pickaxe swing, sliding blast door, spinning prism/auger, bobbing pad ring, ore hit scale-punch) lives inside an empty parent wrapper GameObject.
5. **URP Particle & Collider Hygiene:** Always use `Universal Render Pipeline/Particles/Unlit` for ParticleSystems (zero pink quads) and verify zero duplicate colliders.
6. **Art & Lighting Floor:** Zero `Default-Material` or literal `Color.` constants outside `Palette.cs`; HDR enabled on URP Asset; `renderPostProcessing = true` on every Main Camera; Global Volume with `ACES`, `Bloom`, `Color Adjustments`.
7. **Restore Point:** Snapshot modified scenes/settings into `MiningTycoon3D/Temp/restore/` before major edits.

### 5-Phase Execution Order
- **Phase A:** Headless Blender `bpy` script generates & validates all 18+ Hero/Env `.fbx` models into `MiningTycoon3D/Assets/Models/`.
- **Phase B:** Unity 6 URP setup (`com.unity.render-pipelines.universal`, `com.unity.ugui`, `com.unity.inputsystem`, HDR URP Asset, TMP Essentials) + all core C# scripts (`Palette`, `GameManager`, `AudioSynth`, `PlayerFPSController`, `MiningToolController`, `OreNode`, `ConveyorSpine`, `TycoonPad`, `HUD/Shop/Pause` controllers) compiling with 0 errors.
- **Phase C:** Build all 4 playable scenes (`01_MainMenu_Hub`, `02_SurfaceQuarry`, `03_CrystalCavern`, `04_AbyssalCore`) with lighting, fog, Global Volumes, slot/pad conveyor lines, Dynamite wall, Ore Scanner pulse, and cross-scene progression.
- **Phase D:** UI/UX polish (`Ease.Tween` unscaled animations, floating `+$`, Colorblind Icon Mode, Grader Fast-Track drawer, `craft-game-floors` visual scorecard `>= 3/5`), capture all **18 HCI Report screenshots** into `docs/screenshots/`, and build **Windows Desktop `.exe`** (+ optional WebGL check).
- **Phase E:** Author final Thai Academic HCI Report (`docs/HCI_TERM_PROJECT_REPORT.md` covering Parts 1, 2, 3 with embedded screenshots) + finalize `docs/PROMPTS_AND_TOOLS_LOG.md` (4% rubric) ready for PDF export and Mango Canvas submission.
