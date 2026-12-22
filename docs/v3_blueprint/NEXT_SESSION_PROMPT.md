# Prompt for New Session on Your Other Machine

## Step 0 — Safe Pull (Zero Risk to Your Unpushed Local Work)
Run this in your existing repo folder on the other machine. It pulls **only** `docs/v3_blueprint/` without switching branches or touching your uncommitted/unpushed changes:

**PowerShell (Windows):**
```powershell
git fetch origin docs/v3-design-blueprint; git checkout origin/docs/v3-design-blueprint -- docs/v3_blueprint
```

**Bash / macOS / Linux:**
```bash
git fetch origin docs/v3-design-blueprint && git checkout origin/docs/v3-design-blueprint -- docs/v3_blueprint
```

---

## Copy-Paste Prompt for the Fresh Agent Session

````markdown
/grill-me /plan /caveman /ponytail-senior-dev /tokeneconomizer

Respond in concise English (save tokens). We are upgrading **DeepForge Tycoon** (`MiningTycoon3D`, Unity `6000.7.1f1` URP + Headless Blender 5.x `bpy`) by merging my **unpushed local game progress on this machine** with the approved **V3.1 Master Plan** in `docs/v3_blueprint/`.

### 1. Audit Both Sources First (Zero Code Edits Yet)
1. **Inspect my unpushed local changes on this machine:** Run read-only checks (`git status -sb`, `git log --oneline origin/main..HEAD`, `git diff --stat`, and inspect modified/new C# scripts, Unity scenes/prefabs, and Blender scripts) so you know everything I already built that is not in GitHub yet.
2. **Read the primary target blueprint:** Read `docs/v3_blueprint/DEEPFORGE_V3_PLAN.md` in full and inspect all 11 approved visual plates in `docs/v3_blueprint/plates/` (`01`–`09`, `11`, `12`).
   - Covers: Multi-Layer 5-Zone Map (`01`), 3D Biome Moods (`02`), 8 Stylized Faceted PBR Texture Swatches (`03`), 4 Monsters/Bosses (`04`–`05`), 6 Pickaxes (`06`), 10 Ores (`07`), 24 FPS Frame-by-Frame Animations (`08`–`09`), 6-Shot Seamless FPS Zone Walk-Through (`11`), and True Staged Forge Pipeline 3D Tycoon Machines (`12`).
   - Optional Plate 10 (`10_MapBlueprint_Detailed_V3_1.jpg`) prompt is in Section 8 of `DEEPFORGE_V3_PLAN.md` if needed.

### 2. Reconciliation Rule & `/grill-me` Interview (Mandatory Before Planning/Coding)
- **Primary Priority Rule:** Treat `docs/v3_blueprint/DEEPFORGE_V3_PLAN.md` as the **primary design target**. Preserve any working local systems/fixes on this machine that still fit cleanly, upgrade/refactor anything lower-tier to match V3.1 (organic 5-zone map, Staged Forge Pipeline with `OreProcessFlags` + `HeatTimer`, PBR textures, 4 articulated monsters/bosses, 6 pickaxes, 10 ores, 24 FPS animations), and **never assume how to resolve a conflict**.
- After your audit, show me a compact **Local Progress vs. V3.1 Plan Gap & Conflict Table**, then run **`/grill-me` one question at a time** (with a `(Recommended)` option first) to lock how we merge every overlapping system, scene, asset, or mechanic.

### 3. Build a Merged Phased Plan (Wait for Approval Before Mutating Code)
Once `/grill-me` finishes, write a concise merged implementation plan covering:
- **Phase 1 — Blender PBR Textures & V3 FBX Kit:** `1024px` Stylized Faceted PBR maps (Plate 03) + UV-unwrapped FBXs (6 Pickaxes, 10 Ores + 5 `OreChunk` meshes, 9 articulated Tycoon Machines, 4 rigged Monsters/Bosses, organic cave ribs, Frostspire/Fallen Forge twin-hands altar, Caldera bridges), preserving any local assets we decided to keep.
- **Phase 2 — Unity C# Staged Forge Pipeline, Expanded Catalog & Boss AI:** Merge local script changes with `OreProcessFlags` (`Washed`, `Smelted`, `Forged`, `RuneInfused`, `Duplicated`), `HeatTimer` (`8.0s` + Turbo Roller `+4.0s`), `-30%` Unwashed Slag penalty, Cold Forge Press amber signifier, 1x-capped Quantum Duplicator physical clone, `+25%` Masterwork Assay bonus, Forge Essence, 10 Ores, 6 Pickaxes, and `IceGolem` / `CalderaForgeQueen` boss AI.
- **Phase 3 — 5-Zone Seamless Open-World & 24 FPS Animations:** Rebuild/merge `03_DeepCore_OpenWorld` (`DeepCoreSceneBuilder.cs`) per Sections 1–2 of `DEEPFORGE_V3_PLAN.md` (`slope <= 18.5°`, Layer 2B Frostspire Vault + Altar, Layer 3 Caldera ring + 4 bridges + Recall pads) + 24 FPS keyframe animations (Plates 08–09).
- **Phase 4 — Verification & Build:** 0 compile errors, 0 pink URP particles, `60+ FPS`, FPS transition shots matching Plate 11.

### 4. Optional Skills & Strict Guardrails
- Optional verified `skills.sh` installs (ask first): `gamedev-skills/awesome-gamedev-agent-skills@level-design` (31.8K), `roble3/cc-blender-skill@blender-export` (4.7K), `el4cteo/blender-skills@blender-export-pipelines` (3.1K).
- Never edit Unity scenes in Play Mode; compile C# cleanly before scene builder runs; zero literal `Color` constants outside `Palette.cs`; preserve HCI accessibility features (Colorblind glyphs `○ ◆ ▲ ★ ✦`, Reduce Shake, Grader Fast-Track, `[H]` Recall, safe 0-ore-loss evac).
- Always ask before `git push` or destructive resets so my local work is never lost.
````
