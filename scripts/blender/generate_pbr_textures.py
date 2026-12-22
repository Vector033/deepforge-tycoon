"""Procedural 1024x1024 seamless stylized PBR texture generator for DeepForge Tycoon V3.1.

Generates tileable Albedo, Normal (OpenGL/Unity tangent-space), MetallicSmoothness
(R=Metallic, A=Smoothness for Unity URP Lit), and Emission maps into:
    MiningTycoon3D/Assets/Textures/PBR/

Matching Plate 03 (03_TextureAtlas_3D_PBR_Swatches.jpg):
    1. SandstoneGrass
    2. WeatheredTimber
    3. HammeredSteel
    4. DeepSlate
    5. GlacialIce       (+ Emission)
    6. VolcanicBasalt   (+ Emission)
    7. BioCrystal       (+ Emission)
    8. ArcaneRuneMetal  (+ Emission)
"""

import os
import math
import numpy as np
from PIL import Image

SIZE = 1024
SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(PROJECT_ROOT, "MiningTycoon3D", "Assets", "Textures", "PBR")
CONTACT_SHEET_PATH = os.path.join(PROJECT_ROOT, "MiningTycoon3D", "Temp", "v3_1_pbr_contact_sheet.png")


# ---------------------------------------------------------------------------
# Periodic / Toroidal Math & Noise Primitives (100% seamless tiling)
# ---------------------------------------------------------------------------

def make_uv_grid(n: int = SIZE):
    coords = np.linspace(0.0, 1.0, n, endpoint=False, dtype=np.float32)
    yy, xx = np.meshgrid(coords, coords, indexing="ij")
    return xx, yy


def periodic_value_noise(n: int, period: int, seed: int) -> np.ndarray:
    """Bilinear-smoothed periodic value noise on a toroidal [0, 1)^2 grid."""
    rng = np.random.default_rng(seed)
    grid = rng.random((period, period), dtype=np.float32)
    coords = np.linspace(0.0, float(period), n, endpoint=False, dtype=np.float32)
    gy, gx = np.meshgrid(coords, coords, indexing="ij")
    ix0 = np.floor(gx).astype(np.int32) % period
    iy0 = np.floor(gy).astype(np.int32) % period
    ix1 = (ix0 + 1) % period
    iy1 = (iy0 + 1) % period
    fx = gx - np.floor(gx)
    fy = gy - np.floor(gy)
    ux = fx * fx * (3.0 - 2.0 * fx)
    uy = fy * fy * (3.0 - 2.0 * fy)

    v00 = grid[iy0, ix0]
    v10 = grid[iy0, ix1]
    v01 = grid[iy1, ix0]
    v11 = grid[iy1, ix1]
    nx0 = v00 * (1.0 - ux) + v10 * ux
    nx1 = v01 * (1.0 - ux) + v11 * ux
    return nx0 * (1.0 - uy) + nx1 * uy


def periodic_fbm(n: int, base_period: int = 8, octaves: int = 4, seed: int = 100) -> np.ndarray:
    acc = np.zeros((n, n), dtype=np.float32)
    amp = 0.5
    norm = 0.0
    for o in range(octaves):
        acc += amp * periodic_value_noise(n, base_period * (2 ** o), seed + o * 37)
        norm += amp
        amp *= 0.5
    return acc / max(norm, 1e-6)


def periodic_voronoi(
    xx: np.ndarray,
    yy: np.ndarray,
    cells: int,
    jitter: float = 0.85,
    seed: int = 42,
    warp_x: np.ndarray = None,
    warp_y: np.ndarray = None,
):
    """Exact toroidal Voronoi cell grid returning (f1, f2, edge_dist, cell_id_hash, cell_dx, cell_dy)."""
    n = xx.shape[0]
    rng = np.random.default_rng(seed)
    pts_x = (np.arange(cells, dtype=np.float32)[None, :] + 0.5 + (rng.random((cells, cells), dtype=np.float32) - 0.5) * jitter) / cells
    pts_y = (np.arange(cells, dtype=np.float32)[:, None] + 0.5 + (rng.random((cells, cells), dtype=np.float32) - 0.5) * jitter) / cells
    cell_vals = rng.random((cells, cells), dtype=np.float32)

    ux = xx if warp_x is None else np.mod(xx + warp_x, 1.0)
    uy = yy if warp_y is None else np.mod(yy + warp_y, 1.0)

    gx = np.floor(ux * cells).astype(np.int32) % cells
    gy = np.floor(uy * cells).astype(np.int32) % cells

    f1 = np.full((n, n), 10.0, dtype=np.float32)
    f2 = np.full((n, n), 10.0, dtype=np.float32)
    cid = np.zeros((n, n), dtype=np.float32)
    cdx = np.zeros((n, n), dtype=np.float32)
    cdy = np.zeros((n, n), dtype=np.float32)

    for oy in (-1, 0, 1):
        ny = (gy + oy) % cells
        for ox in (-1, 0, 1):
            nx = (gx + ox) % cells
            px = pts_x[ny, nx]
            py = pts_y[ny, nx]
            dx = ux - px
            dy = uy - py
            dx -= np.round(dx)
            dy -= np.round(dy)
            dist = np.sqrt(dx * dx + dy * dy) * cells

            mask1 = dist < f1
            f2 = np.where(mask1, f1, np.minimum(f2, dist))
            f1 = np.where(mask1, dist, f1)
            cid = np.where(mask1, cell_vals[ny, nx], cid)
            cdx = np.where(mask1, dx * cells, cdx)
            cdy = np.where(mask1, dy * cells, cdy)

    edge = np.clip(f2 - f1, 0.0, 2.0)
    return f1, f2, edge, cid, cdx, cdy


def smoothstep(edge0: float, edge1: float, x: np.ndarray) -> np.ndarray:
    t = np.clip((x - edge0) / max(edge1 - edge0, 1e-6), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def hex_rgb(hex_str: str) -> np.ndarray:
    h = hex_str.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)], dtype=np.float32)


def mix_rgb(a: np.ndarray, b: np.ndarray, t: np.ndarray) -> np.ndarray:
    t3 = np.clip(t, 0.0, 1.0)[..., None]
    return a * (1.0 - t3) + b * t3


def height_to_normal(height: np.ndarray, strength: float = 4.0) -> np.ndarray:
    """Sobel-style periodic tangent-space normal map (Unity OpenGL +Y up)."""
    # Periodic central + diagonal Sobel filter via np.roll
    tl = np.roll(np.roll(height, 1, axis=0), 1, axis=1)
    tc = np.roll(height, 1, axis=0)
    tr = np.roll(np.roll(height, 1, axis=0), -1, axis=1)
    ml = np.roll(height, 1, axis=1)
    mr = np.roll(height, -1, axis=1)
    bl = np.roll(np.roll(height, -1, axis=0), 1, axis=1)
    bc = np.roll(height, -1, axis=0)
    br = np.roll(np.roll(height, -1, axis=0), -1, axis=1)

    dx = ((tr + 2.0 * mr + br) - (tl + 2.0 * ml + bl)) * 0.25 * strength
    dy = ((bl + 2.0 * bc + br) - (tl + 2.0 * tc + tr)) * 0.25 * strength

    # Unity tangent space: +X right, +Y up (note image row 0 is top so invert dy for Y-up!)
    nx = -dx
    ny = dy
    nz = np.ones_like(height)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.stack([nx * inv_len * 0.5 + 0.5, ny * inv_len * 0.5 + 0.5, nz * inv_len * 0.5 + 0.5], axis=-1)
    return np.clip(rgb, 0.0, 1.0)


def save_rgb(path: str, arr: np.ndarray):
    img = Image.fromarray((np.clip(arr, 0.0, 1.0) * 255.0).astype(np.uint8), mode="RGB")
    img.save(path, compress_level=6)


def save_metallic_smoothness(path: str, metallic: np.ndarray, smoothness: np.ndarray):
    """Packs Unity URP Lit _MetallicGlossMap: R=Metallic, G=Metallic, B=Metallic, A=Smoothness."""
    m = np.clip(metallic, 0.0, 1.0)
    a = np.clip(smoothness, 0.0, 1.0)
    rgba = np.stack([m, m, m, a], axis=-1)
    img = Image.fromarray((rgba * 255.0).astype(np.uint8), mode="RGBA")
    img.save(path, compress_level=6)


# ---------------------------------------------------------------------------
# 8 Material Generators (Plate 03)
# ---------------------------------------------------------------------------

def gen_sandstone_grass(xx, yy):
    fbm_big = periodic_fbm(SIZE, 6, 4, seed=101)
    fbm_fine = periodic_fbm(SIZE, 24, 3, seed=102)
    # Undulating horizontal sandstone strata layers
    strata_phase = yy * 7.0 + 0.35 * np.sin(xx * 2.0 * math.pi * 2.0) + (fbm_big - 0.5) * 1.15
    strata_wave = 0.5 + 0.5 * np.sin(strata_phase * 2.0 * math.pi)
    strata_step = np.floor(strata_phase) % 3.0
    ledge = smoothstep(0.0, 0.14, np.abs(np.sin(strata_phase * math.pi)))

    # Faceted rock bevel blocks over strata
    _, _, edge, cid, cdx, cdy = periodic_voronoi(
        xx, yy, 7, jitter=0.75, seed=103,
        warp_x=(fbm_big - 0.5) * 0.05, warp_y=(fbm_fine - 0.5) * 0.03
    )
    bevel = smoothstep(0.02, 0.20, edge)

    c_base = hex_rgb("#C29B6B")
    c_light = hex_rgb("#DAB788")
    c_dark = hex_rgb("#936B40")
    c_crevice = hex_rgb("#6E4C2B")
    c_grass = hex_rgb("#6E8B5A")
    c_grass_hi = hex_rgb("#88A76E")

    albedo = mix_rgb(c_dark, c_base, strata_wave)
    albedo = mix_rgb(albedo, c_light, smoothstep(0.65, 0.98, strata_wave) * 0.65 + cid * 0.18)
    albedo = mix_rgb(c_crevice, albedo, ledge * 0.85 + 0.15)
    albedo = mix_rgb(albedo * 0.72, albedo, bevel)
    albedo += (fbm_fine[..., None] - 0.5) * 0.08

    # Stylized grass/moss tufts nestled in strata cracks
    moss_mask = smoothstep(0.62, 0.78, fbm_big) * (1.0 - ledge * 0.7) * smoothstep(0.25, 0.75, fbm_fine)
    albedo = mix_rgb(albedo, mix_rgb(c_grass, c_grass_hi, fbm_fine), moss_mask * 0.85)

    height = (
        0.42 * strata_wave
        + 0.28 * ledge
        + 0.20 * bevel
        + 0.10 * fbm_fine
        + 0.08 * moss_mask
    )
    normal = height_to_normal(height, strength=5.5)
    metallic = np.zeros_like(height)
    smoothness = np.full_like(height, 0.15) + bevel * 0.05 + moss_mask * 0.06
    return albedo, normal, metallic, smoothness, None


def gen_weathered_timber(xx, yy):
    fbm_fine = periodic_fbm(SIZE, 16, 4, seed=201)
    fbm_micro = periodic_fbm(SIZE, 48, 3, seed=202)
    # 4 horizontal planks across V
    planks = 4.0
    plank_v = yy * planks
    plank_idx = np.floor(plank_v)
    plank_f = plank_v - plank_idx
    seam_dist = np.minimum(plank_f, 1.0 - plank_f)
    plank_bevel = smoothstep(0.018, 0.075, seam_dist)

    # Vertical plank end joint staggered per row
    joint_u = np.mod(xx + plank_idx * 0.37, 1.0)
    joint_dist = np.minimum(joint_u, 1.0 - joint_u)
    joint_bevel = smoothstep(0.010, 0.045, joint_dist)
    board_mask = plank_bevel * joint_bevel

    # Per-plank tint & anisotropic wood grain along X
    rng_plank = np.sin(plank_idx * 12.9898 + 78.233) * 0.5 + 0.5
    grain_warp = np.sin(xx * 2.0 * math.pi * 2.0 + plank_idx * 1.7 + fbm_fine * 3.2)
    grain = 0.5 + 0.5 * np.sin((yy * 28.0 + grain_warp * 0.45 + fbm_fine * 1.8) * 2.0 * math.pi)
    grain_sharp = smoothstep(0.25, 0.78, grain)

    # Forged iron rivets near plank end joints
    rivet_y = smoothstep(0.22, 0.30, plank_f) * (1.0 - smoothstep(0.70, 0.78, plank_f))
    # Two rivets flanking the staggered end joint
    r1 = np.sqrt(((joint_u - 0.065) * 4.0) ** 2 + (plank_f - 0.25) ** 2)
    r2 = np.sqrt(((joint_u - 0.065) * 4.0) ** 2 + (plank_f - 0.75) ** 2)
    r3 = np.sqrt(((joint_u - 0.935) * 4.0) ** 2 + (plank_f - 0.25) ** 2)
    r4 = np.sqrt(((joint_u - 0.935) * 4.0) ** 2 + (plank_f - 0.75) ** 2)
    r_min = np.minimum(np.minimum(r1, r2), np.minimum(r3, r4))
    rivet_mask = 1.0 - smoothstep(0.075, 0.105, r_min)
    rivet_dome = np.clip(1.0 - (r_min / 0.105) ** 2, 0.0, 1.0) * rivet_mask

    c_wood = hex_rgb("#8B5A2B")
    c_light = hex_rgb("#A8733E")
    c_dark = hex_rgb("#5E3A19")
    c_seam = hex_rgb("#2C1A0B")
    c_rivet = hex_rgb("#475569")

    albedo = mix_rgb(c_dark, c_wood, grain_sharp)
    albedo = mix_rgb(albedo, c_light, smoothstep(0.72, 0.96, grain) * 0.55 + rng_plank[..., None][..., 0] * 0.12)
    albedo = mix_rgb(c_seam, albedo, board_mask)
    albedo += (fbm_micro[..., None] - 0.5) * 0.05
    albedo = mix_rgb(albedo, c_rivet * (0.85 + 0.35 * rivet_dome)[..., None], rivet_mask)

    height = (
        0.48 * board_mask
        + 0.18 * grain_sharp * board_mask
        + 0.06 * fbm_micro
        + 0.34 * rivet_dome
    )
    normal = height_to_normal(height, strength=5.0)
    metallic = rivet_mask * 0.85
    smoothness = np.full_like(height, 0.22) * (0.5 + 0.5 * board_mask) + rivet_mask * 0.36
    return albedo, normal, metallic, smoothness, None


def gen_hammered_steel(xx, yy):
    fbm_brush = periodic_fbm(SIZE, 12, 4, seed=301)
    # Brushed metal streaks along X
    streak = periodic_fbm(SIZE, 32, 3, seed=302)
    # Periodic hammered dings (Voronoi cell centers -> concave dimples!)
    f1, _, _, cid, _, _ = periodic_voronoi(xx, yy, 9, jitter=0.90, seed=303)
    ding = smoothstep(0.05, 0.52, f1)  # 0 at dent center, 1 at ridge

    # Riveted 2x2 steel plate panels
    pu = np.mod(xx * 2.0, 1.0)
    pv = np.mod(yy * 2.0, 1.0)
    border_d = np.minimum(np.minimum(pu, 1.0 - pu), np.minimum(pv, 1.0 - pv))
    seam = smoothstep(0.012, 0.040, border_d)
    edge_wear = smoothstep(0.035, 0.065, border_d) * (1.0 - smoothstep(0.065, 0.11, border_d))

    # Rivets spaced evenly around each plate perimeter
    rivet_grid = np.zeros_like(xx)
    for rx in (0.10, 0.36, 0.64, 0.90):
        for ry in (0.10, 0.90):
            d = np.sqrt((pu - rx) ** 2 + (pv - ry) ** 2)
            rivet_grid = np.maximum(rivet_grid, np.clip(1.0 - (d / 0.038) ** 2, 0.0, 1.0))
    for ry in (0.36, 0.64):
        for rx in (0.10, 0.90):
            d = np.sqrt((pu - rx) ** 2 + (pv - ry) ** 2)
            rivet_grid = np.maximum(rivet_grid, np.clip(1.0 - (d / 0.038) ** 2, 0.0, 1.0))
    rivet_mask = smoothstep(0.05, 0.25, rivet_grid)

    c_steel = hex_rgb("#475569")
    c_light = hex_rgb("#7C8DA3")
    c_dark = hex_rgb("#2C3748")
    c_brass = hex_rgb("#C99B4B")

    albedo = mix_rgb(c_dark, c_steel, 0.45 + 0.55 * ding)
    albedo = mix_rgb(albedo, c_light, edge_wear * 0.65 + smoothstep(0.55, 0.90, streak) * 0.22)
    albedo *= (0.92 + 0.16 * cid[..., None])
    albedo = mix_rgb(hex_rgb("#1E293B"), albedo, seam)
    albedo = mix_rgb(albedo, mix_rgb(c_brass, c_light, 0.35), rivet_mask)

    height = (
        0.45 * seam
        + 0.26 * ding * seam
        + 0.05 * fbm_brush
        + 0.30 * rivet_grid
    )
    normal = height_to_normal(height, strength=4.5)
    metallic = np.full_like(height, 0.85) * (0.4 + 0.6 * seam) + rivet_mask * 0.07
    smoothness = np.full_like(height, 0.62) * (0.55 + 0.45 * ding) + edge_wear * 0.14 + rivet_mask * 0.12
    return albedo, normal, metallic, smoothness, None


def gen_deep_slate(xx, yy):
    fbm_big = periodic_fbm(SIZE, 8, 4, seed=401)
    fbm_fine = periodic_fbm(SIZE, 32, 3, seed=402)
    # Diagonal slate rock strata + Voronoi fractured slabs
    diag = np.mod(xx * 0.7 + yy * 0.7 + (fbm_big - 0.5) * 0.12, 1.0)
    strata = 0.5 + 0.5 * np.sin(diag * 2.0 * math.pi * 5.0)
    _, _, edge, cid, cdx, cdy = periodic_voronoi(
        xx, yy, 8, jitter=0.82, seed=403,
        warp_x=(fbm_big - 0.5) * 0.06, warp_y=(fbm_big - 0.5) * 0.06
    )
    crack = smoothstep(0.015, 0.13, edge)

    c_slate = hex_rgb("#1E293B")
    c_hi = hex_rgb("#3B4D6B")
    c_dark = hex_rgb("#0F172A")
    c_cyan = hex_rgb("#38BDF8")

    # Faceted directional shading per cell
    facet = np.clip(0.5 + 0.35 * (cdx * 0.6 + cdy * 0.8) + (cid - 0.5) * 0.3, 0.0, 1.0)
    albedo = mix_rgb(c_dark, c_slate, 0.35 + 0.65 * facet)
    albedo = mix_rgb(albedo, c_hi, smoothstep(0.60, 0.95, strata) * 0.42 + smoothstep(0.08, 0.18, edge) * (1.0 - smoothstep(0.18, 0.35, edge)) * 0.35)
    albedo = mix_rgb(c_dark * 0.65, albedo, crack)
    albedo += (fbm_fine[..., None] - 0.5) * 0.04

    # Faint cyan mineral dust flecks inside slate cracks
    cyan_fleck = (1.0 - crack) * smoothstep(0.62, 0.82, fbm_fine) * smoothstep(0.45, 0.72, fbm_big)
    albedo = mix_rgb(albedo, c_cyan, cyan_fleck * 0.65)

    height = (
        0.40 * crack
        + 0.30 * facet * crack
        + 0.18 * strata
        + 0.12 * fbm_fine
    )
    normal = height_to_normal(height, strength=6.0)
    metallic = np.full_like(height, 0.08) + cyan_fleck * 0.20
    smoothness = np.full_like(height, 0.18) + cyan_fleck * 0.25
    return albedo, normal, metallic, smoothness, None


def gen_glacial_ice(xx, yy):
    fbm = periodic_fbm(SIZE, 8, 4, seed=501)
    fbm_fine = periodic_fbm(SIZE, 24, 3, seed=502)
    f1, _, edge, cid, cdx, cdy = periodic_voronoi(
        xx, yy, 7, jitter=0.88, seed=503,
        warp_x=(fbm - 0.5) * 0.04, warp_y=(fbm - 0.5) * 0.04
    )
    # Sharp bright frost fractures + secondary fine cracks
    _, _, edge2, _, _, _ = periodic_voronoi(xx, yy, 15, jitter=0.85, seed=504)
    crack_main = 1.0 - smoothstep(0.01, 0.08, edge)
    crack_sub = (1.0 - smoothstep(0.005, 0.045, edge2)) * 0.55
    cracks = np.clip(crack_main + crack_sub, 0.0, 1.0)

    c_deep = hex_rgb("#0284C7")
    c_mid = hex_rgb("#7DD3FC")
    c_frost = hex_rgb("#F0F9FF")

    facet = np.clip(0.45 + 0.35 * (cdx * 0.7 - cdy * 0.5) + (cid - 0.5) * 0.35, 0.0, 1.0)
    albedo = mix_rgb(c_deep, c_mid, facet * 0.75 + 0.25 * (1.0 - np.clip(f1, 0.0, 1.0)))
    albedo = mix_rgb(albedo, c_frost, cracks * 0.90 + smoothstep(0.65, 0.92, fbm_fine) * 0.20)

    emit = mix_rgb(c_deep * 0.35, c_mid, 0.55 + 0.45 * cracks)
    emit = mix_rgb(emit, c_frost, cracks * 0.75)

    height = 0.50 * facet + 0.35 * (1.0 - cracks) + 0.15 * fbm_fine
    normal = height_to_normal(height, strength=4.2)
    metallic = np.full_like(height, 0.05)
    smoothness = np.full_like(height, 0.82) - cracks * 0.22
    return albedo, normal, metallic, smoothness, emit


def gen_volcanic_basalt(xx, yy):
    fbm = periodic_fbm(SIZE, 8, 4, seed=601)
    fbm_fine = periodic_fbm(SIZE, 28, 3, seed=602)
    _, _, edge, cid, cdx, cdy = periodic_voronoi(
        xx, yy, 6, jitter=0.78, seed=603,
        warp_x=(fbm - 0.5) * 0.07, warp_y=(fbm - 0.5) * 0.07
    )
    # Wide glowing magma fissures + hot core center
    rock_mask = smoothstep(0.08, 0.19, edge)
    lava_mask = 1.0 - rock_mask
    lava_hot = 1.0 - smoothstep(0.00, 0.065, edge)

    c_basalt = hex_rgb("#18181B")
    c_basalt_hi = hex_rgb("#2E2E35")
    c_lava = hex_rgb("#F97316")
    c_hot = hex_rgb("#FBBF24")

    rock_col = mix_rgb(c_basalt, c_basalt_hi, np.clip(0.3 + 0.4 * cid + 0.2 * (cdx - cdy), 0.0, 1.0))
    rock_col += (fbm_fine[..., None] - 0.5) * 0.04
    lava_col = mix_rgb(c_lava, c_hot, lava_hot * (0.65 + 0.35 * fbm_fine))

    albedo = mix_rgb(lava_col, rock_col, rock_mask)
    emit = lava_col * lava_mask[..., None]

    height = 0.65 * rock_mask + 0.22 * smoothstep(0.18, 0.55, edge) + 0.13 * fbm_fine * rock_mask
    normal = height_to_normal(height, strength=6.5)
    metallic = np.full_like(height, 0.05) * rock_mask
    smoothness = np.full_like(height, 0.12) * rock_mask + lava_mask * 0.35
    return albedo, normal, metallic, smoothness, emit


def gen_bio_crystal(xx, yy):
    fbm = periodic_fbm(SIZE, 10, 3, seed=701)
    f1, _, edge, cid, cdx, cdy = periodic_voronoi(xx, yy, 8, jitter=0.92, seed=702)
    ridge = 1.0 - smoothstep(0.01, 0.11, edge)

    c_cyan = hex_rgb("#38BDF8")
    c_violet = hex_rgb("#C084FC")
    c_deep = hex_rgb("#4C1D95")
    c_spec = hex_rgb("#E0F2FE")

    # Iridescent cyan-to-violet gradient driven by cell hash + diagonal wave
    irid = np.clip(0.5 * cid + 0.5 * (0.5 + 0.5 * np.sin((xx + yy + fbm * 0.4) * 2.0 * math.pi)), 0.0, 1.0)
    crystal_col = mix_rgb(c_cyan, c_violet, irid)
    facet_shade = np.clip(0.55 + 0.35 * (cdx * 0.8 + cdy * 0.6), 0.15, 1.0)

    albedo = mix_rgb(c_deep, crystal_col, facet_shade)
    albedo = mix_rgb(albedo, c_spec, ridge * 0.72 + (1.0 - np.clip(f1 * 1.4, 0.0, 1.0)) * 0.25)

    emit = mix_rgb(crystal_col * 0.55, c_spec, ridge * 0.60)

    height = 0.65 * (1.0 - np.clip(f1, 0.0, 1.0)) + 0.25 * facet_shade + 0.10 * ridge
    normal = height_to_normal(height, strength=5.0)
    metallic = np.full_like(height, 0.15)
    smoothness = np.full_like(height, 0.85)
    return albedo, normal, metallic, smoothness, emit


def gen_arcane_rune_metal(xx, yy):
    fbm = periodic_fbm(SIZE, 16, 3, seed=801)
    # Centered geometric sigil tile (repeats cleanly per [0,1)^2)
    cx = xx - 0.5
    cy = yy - 0.5
    r = np.sqrt(cx * cx + cy * cy)
    ang = np.arctan2(cy, cx)

    # Outer forged frame border + corner bevels
    border = np.minimum(np.minimum(xx, 1.0 - xx), np.minimum(yy, 1.0 - yy))
    frame_groove = 1.0 - smoothstep(0.055, 0.075, border) * (1.0 - smoothstep(0.025, 0.040, border))
    outer_seam = smoothstep(0.010, 0.028, border)

    # Concentric arcane rune circles
    ring1 = np.exp(-((r - 0.32) / 0.013) ** 2)
    ring2 = np.exp(-((r - 0.21) / 0.011) ** 2)
    ring_inner = np.exp(-((r - 0.085) / 0.012) ** 2)

    # 8 radial rune spokes between ring2 and ring1
    spoke_wave = np.abs(np.sin(ang * 4.0))
    spoke_line = np.exp(-(spoke_wave / 0.06) ** 2) * smoothstep(0.20, 0.23, r) * (1.0 - smoothstep(0.30, 0.33, r))

    # 4 cardinal rune diamond nodes on ring1
    card_wave = np.abs(np.sin(ang * 2.0))
    card_nodes = np.exp(-(card_wave / 0.12) ** 2) * np.exp(-((r - 0.32) / 0.032) ** 2)

    amber_runes = np.clip(ring1 + spoke_line + card_nodes, 0.0, 1.0)
    magenta_runes = np.clip(ring2 + ring_inner, 0.0, 1.0)
    all_runes = np.clip(amber_runes + magenta_runes, 0.0, 1.0)

    c_titanium = hex_rgb("#3F3F46")
    c_rim = hex_rgb("#64748B")
    c_dark = hex_rgb("#1F1F24")
    c_amber = hex_rgb("#F59E0B")
    c_magenta = hex_rgb("#EC4899")

    plate = mix_rgb(c_dark, c_titanium, 0.55 + 0.35 * outer_seam + (fbm - 0.5) * 0.20)
    plate = mix_rgb(plate, c_rim, (1.0 - frame_groove) * 0.45)
    rune_col = mix_rgb(c_amber, c_magenta, magenta_runes / np.maximum(all_runes, 1e-4))
    albedo = mix_rgb(plate, rune_col, smoothstep(0.15, 0.65, all_runes))

    emit = rune_col * smoothstep(0.12, 0.70, all_runes)[..., None]

    height = (
        0.55 * outer_seam
        + 0.15 * frame_groove
        + 0.08 * fbm
        - 0.32 * smoothstep(0.15, 0.65, all_runes)
    )
    normal = height_to_normal(height, strength=4.8)
    metallic = np.full_like(height, 0.90) * (1.0 - 0.75 * smoothstep(0.20, 0.65, all_runes))
    smoothness = np.full_like(height, 0.72) + 0.14 * smoothstep(0.20, 0.65, all_runes)
    return albedo, normal, metallic, smoothness, emit


def gen_terrain_grass(xx, yy):
    """Stylized lush meadow grass with clover mottling and directional blade grain (seamless 1024px)."""
    fbm_macro = periodic_fbm(SIZE, 6, 4, seed=901)
    fbm_mid = periodic_fbm(SIZE, 20, 4, seed=902)
    # Fine vertical/diagonal stylized grass blade strokes
    blades = periodic_fbm(SIZE, 48, 3, seed=903)
    tufts = smoothstep(0.42, 0.78, fbm_mid * 0.6 + blades * 0.4)

    c_deep = hex_rgb("#264B22")
    c_mid = hex_rgb("#3B6A32")
    c_bright = hex_rgb("#52853D")
    c_warm = hex_rgb("#689246")

    albedo = mix_rgb(c_deep, c_mid, fbm_macro)
    albedo = mix_rgb(albedo, c_bright, tufts * 0.75)
    albedo = mix_rgb(albedo, c_warm, smoothstep(0.68, 0.90, fbm_macro * 0.55 + blades * 0.45) * 0.45)

    height = np.clip(0.35 * fbm_macro + 0.35 * fbm_mid + 0.30 * blades, 0.0, 1.0)
    normal = height_to_normal(height, strength=3.4)
    metallic = np.zeros_like(height)
    smoothness = np.full_like(height, 0.14) + 0.06 * tufts
    return albedo, normal, metallic, smoothness, None


def gen_terrain_dirt_path(xx, yy):
    """Warm packed quarry dirt/gravel trail with scattered smooth pebbles (seamless 1024px)."""
    fbm_macro = periodic_fbm(SIZE, 6, 4, seed=911)
    fbm_grit = periodic_fbm(SIZE, 28, 3, seed=912)
    f1, _, edge, cid, _, _ = periodic_voronoi(xx, yy, 14, seed=913)
    pebbles = smoothstep(0.18, 0.05, f1) * smoothstep(0.45, 0.85, cid)

    c_soil_dark = hex_rgb("#563A23")
    c_soil_mid = hex_rgb("#785537")
    c_soil_light = hex_rgb("#966E4B")
    c_pebble = hex_rgb("#6D6860")

    albedo = mix_rgb(c_soil_dark, c_soil_mid, fbm_macro)
    albedo = mix_rgb(albedo, c_soil_light, smoothstep(0.45, 0.82, fbm_grit) * 0.55)
    albedo = mix_rgb(albedo, c_pebble, pebbles * 0.65)

    height = np.clip(0.45 * fbm_macro + 0.25 * fbm_grit + 0.30 * pebbles, 0.0, 1.0)
    normal = height_to_normal(height, strength=4.2)
    metallic = np.zeros_like(height)
    smoothness = np.full_like(height, 0.12) + 0.08 * pebbles
    return albedo, normal, metallic, smoothness, None


TEXTURE_SPECS = [
    ("SandstoneGrass", gen_sandstone_grass),
    ("WeatheredTimber", gen_weathered_timber),
    ("HammeredSteel", gen_hammered_steel),
    ("DeepSlate", gen_deep_slate),
    ("GlacialIce", gen_glacial_ice),
    ("VolcanicBasalt", gen_volcanic_basalt),
    ("BioCrystal", gen_bio_crystal),
    ("ArcaneRuneMetal", gen_arcane_rune_metal),
    ("TerrainGrass", gen_terrain_grass),
    ("TerrainDirtPath", gen_terrain_dirt_path),
]


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(os.path.dirname(CONTACT_SHEET_PATH), exist_ok=True)
    xx, yy = make_uv_grid(SIZE)

    thumb_tiles = []
    for name, fn in TEXTURE_SPECS:
        albedo, normal, metallic, smoothness, emit = fn(xx, yy)
        p_alb = os.path.join(OUT_DIR, f"{name}_Albedo.png")
        p_nrm = os.path.join(OUT_DIR, f"{name}_Normal.png")
        p_ms = os.path.join(OUT_DIR, f"{name}_MetallicSmoothness.png")
        save_rgb(p_alb, albedo)
        save_rgb(p_nrm, normal)
        save_metallic_smoothness(p_ms, metallic, smoothness)
        if emit is not None:
            p_em = os.path.join(OUT_DIR, f"{name}_Emission.png")
            save_rgb(p_em, emit)

        # Build 2x2 tiled preview tile (256px) to verify zero edge seams
        alb_img = Image.fromarray((np.clip(albedo, 0.0, 1.0) * 255.0).astype(np.uint8))
        tiled = Image.new("RGB", (256, 256))
        q = alb_img.resize((128, 128), Image.Resampling.BILINEAR)
        tiled.paste(q, (0, 0))
        tiled.paste(q, (128, 0))
        tiled.paste(q, (0, 128))
        tiled.paste(q, (128, 128))
        thumb_tiles.append((name, tiled))
        print(f"Generated {name}: Albedo + Normal + MetallicSmoothness" + (" + Emission" if emit is not None else ""))

    # Contact sheet (4 cols x dynamic rows of 2x2-tiled swatches so seams would be obvious)
    rows = (len(thumb_tiles) + 3) // 4
    sheet = Image.new("RGB", (1024, rows * 256))
    for i, (_, tile) in enumerate(thumb_tiles):
        col = i % 4
        row = i // 4
        sheet.paste(tile, (col * 256, row * 256))
    sheet.save(CONTACT_SHEET_PATH)
    print(f"Saved 2x2-tiled contact sheet -> {CONTACT_SHEET_PATH}")


if __name__ == "__main__":
    main()
