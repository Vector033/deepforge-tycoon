"""
Deterministic Layer-3 Audio Mastering Pipeline for DeepCore Tycoon.
Processes curated real-foley CC0 + user YouTube SFX playlist recordings via FFmpeg:
  - Strips leading/trailing silence for zero-latency HCI feedback
  - Normalizes mono 44.1kHz 16-bit WAV SFX (mono required by Unity 3D Spatial Audio!)
  - Crossfade-loops 3 Biome Ambience beds (Surface Wind/Birds, Cavern Ambience, Abyssal Lava) + Conveyor hum as stereo OGG
Outputs directly into MiningTycoon3D/Assets/Resources/Audio/{SFX,BGM}/
"""
import os
import subprocess

RAW_ROOT = r"C:\Users\User\.gemini\antigravity\brain\854bdf2d-1814-4569-a395-7cb37eb7a1ea\scratch\audio_raw"
YT = os.path.join(RAW_ROOT, "yt")
K_INT = os.path.join(RAW_ROOT, "cc0", "kenney_interface", "kenney-interface-sounds-master", "addons", "kenney_interface_sounds")
K_RPG = os.path.join(RAW_ROOT, "cc0", "kenney_rpg", "OGG")
RPG = os.path.join(RAW_ROOT, "cc0", "rpg_pack", "RPG Sound Pack")
C100 = os.path.join(RAW_ROOT, "cc0", "cc0_100")
AMB = os.path.join(RAW_ROOT, "ambience")

OUT_SFX = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "MiningTycoon3D", "Assets", "Resources", "Audio", "SFX"))
OUT_BGM = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "MiningTycoon3D", "Assets", "Resources", "Audio", "BGM"))

os.makedirs(OUT_SFX, exist_ok=True)
os.makedirs(OUT_BGM, exist_ok=True)

for d in (OUT_SFX, OUT_BGM):
    for f in os.listdir(d):
        if f.endswith((".wav", ".ogg")):
            os.remove(os.path.join(d, f))

SFX_MAP = [
    ("pickaxe_clink_01", os.path.join(C100, "metal_01.ogg"), 0.45, "highpass=f=180,acompressor=threshold=-14dB:ratio=3"),
    ("pickaxe_clink_02", os.path.join(C100, "metal_02.ogg"), 0.45, "highpass=f=180,acompressor=threshold=-14dB:ratio=3"),
    ("pickaxe_clink_03", os.path.join(C100, "metal_03.ogg"), 0.45, "highpass=f=180,acompressor=threshold=-14dB:ratio=3"),
    ("pickaxe_clink_04", os.path.join(C100, "tools_01.ogg"), 0.45, "highpass=f=160,acompressor=threshold=-14dB:ratio=3"),

    ("crit_impact_01", os.path.join(RPG, "inventory", "metal-ringing.wav"), 0.75, "acompressor=threshold=-12dB:ratio=4"),
    ("crit_impact_02", os.path.join(C100, "gong_01.ogg"), 0.85, "highpass=f=120,acompressor=threshold=-12dB:ratio=3"),

    ("swing_whoosh_01", os.path.join(RPG, "battle", "swing.wav"), 0.40, ""),
    ("swing_whoosh_02", os.path.join(RPG, "battle", "swing2.wav"), 0.40, ""),
    ("swing_whoosh_03", os.path.join(RPG, "battle", "swing3.wav"), 0.40, ""),

    ("dash_whoosh_01", os.path.join(RPG, "battle", "spell.wav"), 0.45, "highpass=f=180"),
    ("dash_whoosh_02", os.path.join(K_RPG, "cloth1.ogg"), 0.40, "asetrate=44100*1.15,aresample=44100"),

    ("ore_shatter_01", os.path.join(YT, "08_jvutSt5ljYY.wav"), 0.85, ""),
    ("ore_shatter_02", os.path.join(C100, "glass_01.ogg"), 0.75, ""),
    ("ore_shatter_03", os.path.join(C100, "slam_01.ogg"), 0.65, ""),

    ("ore_pickup_01", os.path.join(K_INT, "drop_002.wav"), 0.35, ""),
    ("ore_pickup_02", os.path.join(K_INT, "pluck_001.wav"), 0.35, ""),
    ("ore_pickup_03", os.path.join(RPG, "inventory", "metal-small1.wav"), 0.35, ""),

    ("cash_chime_01", os.path.join(RPG, "inventory", "coin.wav"), 0.65, ""),
    ("cash_chime_02", os.path.join(RPG, "inventory", "coin2.wav"), 0.65, ""),
    ("cash_chime_03", os.path.join(K_RPG, "handleCoins.ogg"), 0.65, ""),

    ("dynamite_fuse_01", os.path.join(C100, "noise_01.ogg"), 1.20, "bandpass=f=2400:width_type=q:w=1.2"),
    ("dynamite_boom_01", os.path.join(AMB, "dynamite_deep.wav"), 2.10, ""),
    ("dynamite_boom_02", os.path.join(C100, "explosion.ogg"), 1.80, ""),

    ("golem_shockwave_01", os.path.join(C100, "slam_04.ogg"), 1.10, "lowpass=f=1700,bass=g=5"),
    ("golem_shockwave_02", os.path.join(C100, "slam_05.ogg"), 1.10, "lowpass=f=1700,bass=g=5"),

    ("monster_telegraph_01", os.path.join(RPG, "NPC", "giant", "giant2.wav"), 1.15, "lowpass=f=2600"),
    ("monster_telegraph_02", os.path.join(RPG, "NPC", "giant", "giant4.wav"), 1.15, "lowpass=f=2600"),

    ("monster_hit_01", os.path.join(RPG, "NPC", "giant", "giant5.wav"), 0.55, "lowpass=f=2800"),
    ("monster_hit_02", os.path.join(C100, "hit_01.ogg"), 0.50, ""),
    ("monster_hit_03", os.path.join(C100, "hit_02.ogg"), 0.50, ""),

    ("monster_defeat_01", os.path.join(RPG, "NPC", "ogre", "ogre3.wav"), 1.25, "lowpass=f=2400"),
    ("monster_defeat_02", os.path.join(C100, "slam_03.ogg"), 1.10, "lowpass=f=2000"),

    ("crawler_telegraph_01", os.path.join(RPG, "NPC", "beetle", "bite-small.wav"), 0.55, "highpass=f=220"),
    ("crawler_telegraph_02", os.path.join(RPG, "NPC", "beetle", "bite-small2.wav"), 0.55, "highpass=f=220"),

    ("crawler_hit_01", os.path.join(RPG, "NPC", "beetle", "bite-small3.wav"), 0.45, "highpass=f=260"),
    ("crawler_hit_02", os.path.join(C100, "glass_02.ogg"), 0.45, "highpass=f=320"),

    ("crawler_defeat_01", os.path.join(C100, "glass_03.ogg"), 0.85, "highpass=f=260"),
    ("crawler_defeat_02", os.path.join(C100, "glass_04.ogg"), 0.85, "highpass=f=240"),

    ("player_hurt_01", os.path.join(YT, "01_0T_NR2KY8uI.wav"), 0.65, ""),
    ("player_hurt_02", os.path.join(YT, "02_uUkuYsl5JSY.wav"), 0.55, ""),

    ("foreman_talk_01", os.path.join(YT, "11_zjX6cc6CAjc.wav"), 0.90, ""),
    ("foreman_talk_02", os.path.join(YT, "12_EFLVOrEcUVc.wav"), 0.90, ""),
    ("foreman_talk_03", os.path.join(YT, "13_QucmQ92fU1I.wav"), 0.90, ""),

    ("footstep_01", os.path.join(K_RPG, "footstep00.ogg"), 0.35, "lowpass=f=3200"),
    ("footstep_02", os.path.join(K_RPG, "footstep01.ogg"), 0.35, "lowpass=f=3200"),
    ("footstep_03", os.path.join(K_RPG, "footstep02.ogg"), 0.35, "lowpass=f=3200"),
    ("footstep_04", os.path.join(K_RPG, "footstep03.ogg"), 0.35, "lowpass=f=3200"),
    ("footstep_05", os.path.join(K_RPG, "footstep04.ogg"), 0.35, "lowpass=f=3200"),
    ("footstep_06", os.path.join(K_RPG, "footstep05.ogg"), 0.35, "lowpass=f=3200"),

    ("build_place_01", os.path.join(C100, "tools_03.ogg"), 0.65, ""),
    ("build_place_02", os.path.join(YT, "05_jEheNftCtyQ.wav"), 0.65, ""),
    ("build_demolish_01", os.path.join(C100, "wooden_02.ogg"), 0.65, ""),
    ("build_demolish_02", os.path.join(C100, "metal_05.ogg"), 0.65, ""),

    ("splash_01", os.path.join(YT, "16_LvZN8NacXko.wav"), 0.90, ""),

    ("scanner_ping_01", os.path.join(K_INT, "question_002.wav"), 0.65, ""),
    ("milestone_01", os.path.join(K_INT, "confirmation_002.wav"), 0.95, ""),
    ("milestone_02", os.path.join(C100, "bell_02.ogg"), 1.20, ""),
    ("ui_click_01", os.path.join(K_INT, "select_001.wav"), 0.25, ""),
    ("ui_click_02", os.path.join(K_INT, "select_002.wav"), 0.25, ""),
    ("buzzer_error_01", os.path.join(K_INT, "error_004.wav"), 0.45, ""),
    ("buzzer_error_02", os.path.join(K_INT, "error_006.wav"), 0.45, ""),
    ("collapse_warn_01", os.path.join(C100, "gong_02.ogg"), 1.80, "lowpass=f=2200"),
    ("recall_hum_01", os.path.join(RPG, "battle", "magic1.wav"), 1.35, ""),
]


def run_ff(args):
    r = subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error"] + args, capture_output=True, text=True)
    if r.returncode != 0:
        raise RuntimeError(f"ffmpeg failed: {r.stderr.strip()} | args={args}")


def master_sfx(name, src, max_dur, extra):
    if not os.path.exists(src):
        raise FileNotFoundError(f"Missing raw SFX source: {src}")
    out_path = os.path.join(OUT_SFX, f"{name}.wav")

    def build_and_run(use_silenceremove: bool):
        chain = []
        if use_silenceremove:
            chain.append("silenceremove=start_periods=1:start_duration=0.005:start_threshold=-48dB")
        chain.append(f"atrim=0:{max_dur:.3f}")
        chain.append("asetpts=PTS-STARTPTS")
        if extra:
            chain.append(extra)
        chain.append("loudnorm=I=-15:TP=-1.5:LRA=11")
        chain.append("afade=t=in:st=0:d=0.004")
        run_ff(["-i", src, "-ac", "1", "-ar", "44100", "-af", ",".join(chain), "-c:a", "pcm_s16le", out_path])
        return os.path.getsize(out_path)

    sz = build_and_run(True)
    if sz < 4096:
        sz = build_and_run(False)
    if sz < 2048:
        raise RuntimeError(f"Mastered WAV too small ({sz} bytes): {out_path}")
    return sz


def master_seamless_loop(out_name, src, loop_sec=14.0, xfade=1.8, extra="", target_lufs=-22):
    if not os.path.exists(src):
        raise FileNotFoundError(f"Missing raw loop source: {src}")
    out_path = os.path.join(OUT_BGM, f"{out_name}.ogg")
    p = subprocess.run(
        ["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "default=noprint_wrappers=1:nokey=1", src],
        capture_output=True, text=True
    )
    dur = float(p.stdout.strip()) if p.returncode == 0 and p.stdout.strip() else 6.0
    eff_loop = min(loop_sec, max(2.2, dur - xfade - 0.2))
    eff_xf = min(xfade, eff_loop * 0.28)
    post = f",{extra}" if extra else ""
    fc = (
        f"[0:a]aformat=sample_rates=44100:channel_layouts=stereo{post},asplit=2[a][b];"
        f"[a]atrim=start={eff_xf:.3f}:duration={eff_loop - eff_xf:.3f},asetpts=PTS-STARTPTS[body];"
        f"[b]atrim=start=0:duration={eff_xf:.3f},asetpts=PTS-STARTPTS[head];"
        f"[0:a]aformat=sample_rates=44100:channel_layouts=stereo{post},atrim=start={eff_loop:.3f}:duration={eff_xf:.3f},asetpts=PTS-STARTPTS[tail];"
        f"[tail][head]acrossfade=d={eff_xf:.3f}:c1=tri:c2=tri[seam];"
        f"[seam][body]concat=n=2:v=0:a=1,loudnorm=I={target_lufs}:TP=-2.0:LRA=9[out]"
    )
    run_ff(["-i", src, "-filter_complex", fc, "-map", "[out]", "-c:a", "libvorbis", "-q:a", "5", out_path])
    return os.path.getsize(out_path)


def main():
    total_sfx = 0
    for name, src, dur, extra in SFX_MAP:
        sz = master_sfx(name, src, dur, extra)
        total_sfx += 1
        print(f"SFX_OK {name}.wav ({sz // 1024} KB)")

    c_sz = master_seamless_loop("conveyor_hum", os.path.join(C100, "machine_01.ogg"), loop_sec=3.0, xfade=0.45, extra="lowpass=f=900", target_lufs=-28)
    s_sz = master_seamless_loop("bgm_surface", os.path.join(AMB, "surface_forest.wav"), loop_sec=14.0, xfade=1.8, extra="highpass=f=80", target_lufs=-23)
    v_sz = master_seamless_loop("bgm_cavern", os.path.join(AMB, "cave_ambience.wav"), loop_sec=14.0, xfade=1.8, extra="lowpass=f=3600", target_lufs=-22)
    a_sz = master_seamless_loop("bgm_abyss", os.path.join(AMB, "abyss_lava.wav"), loop_sec=14.0, xfade=1.8, extra="lowpass=f=3200", target_lufs=-21)
    print(f"LOOPS_OK conveyor={c_sz // 1024}KB surface={s_sz // 1024}KB cavern={v_sz // 1024}KB abyss={a_sz // 1024}KB")
    print(f"TOTAL MASTERED: {total_sfx} SFX WAVs + 4 Seamless OGG Loops -> {OUT_SFX}")


if __name__ == "__main__":
    main()
