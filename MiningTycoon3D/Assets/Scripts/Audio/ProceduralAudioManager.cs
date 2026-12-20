using System;
using DeepCore.Core;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace DeepCore.Audio
{
    /// <summary>
    /// Zero-dependency procedural audio synthesizer generating soft-saturated AudioClips via AudioClip.Create
    /// with 5ms+ fade envelopes, 3-depth Biome Ambient BGM crossfade, and MusicVol / SFXVol volume control.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        private const int SampleRate = 44100;

        [SerializeField] private AudioMixer optionalMixer;

        private AudioSource _sfxSource;
        private AudioSource _loopHumSource;
        private AudioSource _bgmSurfaceSource;
        private AudioSource _bgmCavernSource;
        private AudioSource _bgmAbyssSource;

        private AudioClip _pickaxeClip;
        private AudioClip _shatterClip;
        private AudioClip _fuseClip;
        private AudioClip _boomClip;
        private AudioClip _scannerClip;
        private AudioClip _conveyorHumClip;
        private AudioClip _cashChimeClip;
        private AudioClip _buzzerClip;
        private AudioClip _milestoneClip;
        private AudioClip _uiClickClip;

        // V2 SFX & 3-Biome Ambient BGM Clips
        private AudioClip _monsterTelegraphClip;
        private AudioClip _monsterHitClip;
        private AudioClip _monsterDefeatClip;
        private AudioClip _playerHurtClip;
        private AudioClip _collapseWarningClip;
        private AudioClip _buildPlaceClip;
        private AudioClip _buildDemolishClip;
        private AudioClip _recallHumClip;

        private AudioClip _bgmSurfaceClip;
        private AudioClip _bgmCavernClip;
        private AudioClip _bgmAbyssClip;

        private float _musicVol = 0.7f;
        private float _sfxVol = 0.85f;
        private bool _hasMixerMusicParam;
        private bool _hasMixerSfxParam;

        private float _surfaceWeight = 1f;
        private float _cavernWeight;
        private float _abyssWeight;
        private Transform _depthTracker;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _loopHumSource = gameObject.AddComponent<AudioSource>();
            _loopHumSource.playOnAwake = false;
            _loopHumSource.loop = true;
            _loopHumSource.spatialBlend = 0f;

            _bgmSurfaceSource = CreateLoopingBgmSource();
            _bgmCavernSource = CreateLoopingBgmSource();
            _bgmAbyssSource = CreateLoopingBgmSource();

            if (optionalMixer != null)
            {
                _hasMixerMusicParam = optionalMixer.GetFloat("MusicVol", out _);
                _hasMixerSfxParam = optionalMixer.GetFloat("SFXVol", out _);
            }

            GenerateAllClips();

            _loopHumSource.clip = _conveyorHumClip;
            _bgmSurfaceSource.clip = _bgmSurfaceClip;
            _bgmCavernSource.clip = _bgmCavernClip;
            _bgmAbyssSource.clip = _bgmAbyssClip;

            _bgmSurfaceSource.Play();
            _bgmCavernSource.Play();
            _bgmAbyssSource.Play();

            if (GameManager.Instance != null)
                ApplyVolumes(GameManager.Instance.MusicVolume, GameManager.Instance.SFXVolume);
            else
                ApplyVolumes(_musicVol, _sfxVol);
        }

        private AudioSource CreateLoopingBgmSource()
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        public void SetDepthTracker(Transform target) => _depthTracker = target;

        private void Update()
        {
            if (GameManager.Instance != null && _loopHumSource != null)
            {
                bool shouldHum = GameManager.Instance.CurrentState == GameState.Playing && !GameManager.Instance.IsModalOverlayOpen;
                if (shouldHum && !_loopHumSource.isPlaying)
                    _loopHumSource.Play();
                else if (!shouldHum && _loopHumSource.isPlaying)
                    _loopHumSource.Pause();
            }

            UpdateBiomeBgmCrossfade();
        }

        private void UpdateBiomeBgmCrossfade()
        {
            float targetSurface = 1f;
            float targetCavern = 0f;
            float targetAbyss = 0f;

            if (_depthTracker == null && Camera.main != null)
                _depthTracker = Camera.main.transform;

            string activeScene = SceneManager.GetActiveScene().name;
            if (activeScene == GameManager.SceneMainMenu || activeScene == GameManager.SceneTrainingOutpost || activeScene == GameManager.SceneSurfaceQuarry)
            {
                targetSurface = 1f;
            }
            else if (activeScene == GameManager.SceneCrystalCavern)
            {
                targetSurface = 0f; targetCavern = 1f;
            }
            else if (activeScene == GameManager.SceneAbyssalCore || activeScene == GameManager.SceneCoreSanctuaryVictory)
            {
                targetSurface = 0f; targetAbyss = 1f;
            }
            else if (_depthTracker != null)
            {
                float y = _depthTracker.position.y;
                if (y >= -5f)
                {
                    targetSurface = 1f;
                }
                else if (y >= -32f)
                {
                    targetSurface = 0f;
                    targetCavern = 1f;
                }
                else
                {
                    targetSurface = 0f;
                    targetAbyss = 1f;
                }
            }

            float dt = Time.unscaledDeltaTime * 1.5f;
            _surfaceWeight = Mathf.MoveTowards(_surfaceWeight, targetSurface, dt);
            _cavernWeight = Mathf.MoveTowards(_cavernWeight, targetCavern, dt);
            _abyssWeight = Mathf.MoveTowards(_abyssWeight, targetAbyss, dt);

            ApplyBgmLayerVolumes();
        }

        private void ApplyBgmLayerVolumes()
        {
            float masterMusic = _hasMixerMusicParam ? 0.36f : _musicVol * 0.36f;
            if (_bgmSurfaceSource != null) _bgmSurfaceSource.volume = masterMusic * _surfaceWeight;
            if (_bgmCavernSource != null) _bgmCavernSource.volume = masterMusic * _cavernWeight;
            if (_bgmAbyssSource != null) _bgmAbyssSource.volume = masterMusic * _abyssWeight;
        }

        public void ApplyVolumes(float musicVol, float sfxVol)
        {
            _musicVol = Mathf.Clamp01(musicVol);
            _sfxVol = Mathf.Clamp01(sfxVol);

            if (optionalMixer != null && _hasMixerMusicParam)
                optionalMixer.SetFloat("MusicVol", _musicVol <= 0.001f ? -80f : Mathf.Log10(_musicVol) * 20f);
            if (optionalMixer != null && _hasMixerSfxParam)
                optionalMixer.SetFloat("SFXVol", _sfxVol <= 0.001f ? -80f : Mathf.Log10(_sfxVol) * 20f);

            ApplyBgmLayerVolumes();
            if (_loopHumSource != null)
                _loopHumSource.volume = _hasMixerSfxParam ? 0.11f : _sfxVol * 0.11f;
            if (_sfxSource != null)
                _sfxSource.volume = _hasMixerSfxParam ? 1f : _sfxVol;
        }

        public void PlayPickaxeClink(int comboIndex)
        {
            if (_sfxSource == null || _pickaxeClip == null) return;
            float basePitch = 0.92f + Mathf.Clamp(comboIndex, 0, 8) * 0.07f;
            _sfxSource.pitch = basePitch + UnityEngine.Random.Range(-0.04f, 0.04f);
            _sfxSource.PlayOneShot(_pickaxeClip, 0.75f);
        }

        public void PlayOreShatter()
        {
            if (_sfxSource == null || _shatterClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.95f, 1.08f);
            _sfxSource.PlayOneShot(_shatterClip, 0.85f);
        }

        public void PlayDynamiteFuse()
        {
            if (_sfxSource == null || _fuseClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_fuseClip, 0.55f);
        }

        public void PlayDynamiteBoom()
        {
            if (_sfxSource == null || _boomClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.92f, 1.04f);
            _sfxSource.PlayOneShot(_boomClip, 0.95f);
        }

        public void PlayScannerPing()
        {
            if (_sfxSource == null || _scannerClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_scannerClip, 0.75f);
        }

        public void PlayCashChime()
        {
            if (_sfxSource == null || _cashChimeClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            _sfxSource.PlayOneShot(_cashChimeClip, 0.8f);
        }

        public void PlayBuzzerError()
        {
            if (_sfxSource == null || _buzzerClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_buzzerClip, 0.7f);
        }

        public void PlayMilestoneSting()
        {
            if (_sfxSource == null || _milestoneClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_milestoneClip, 0.8f);
        }

        public void PlayUIClick()
        {
            if (_sfxSource == null || _uiClickClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
            _sfxSource.PlayOneShot(_uiClickClip, 0.45f);
        }

        public void PlayMonsterTelegraph()
        {
            if (_sfxSource == null || _monsterTelegraphClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_monsterTelegraphClip, 0.72f);
        }

        public void PlayMonsterHit()
        {
            if (_sfxSource == null || _monsterHitClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            _sfxSource.PlayOneShot(_monsterHitClip, 0.75f);
        }

        public void PlayMonsterDefeat()
        {
            if (_sfxSource == null || _monsterDefeatClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_monsterDefeatClip, 0.8f);
        }

        public void PlayPlayerHurt()
        {
            if (_sfxSource == null || _playerHurtClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.94f, 1.04f);
            _sfxSource.PlayOneShot(_playerHurtClip, 0.78f);
        }

        public void PlayCollapseWarning()
        {
            if (_sfxSource == null || _collapseWarningClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_collapseWarningClip, 0.65f);
        }

        public void PlayBuildPlace()
        {
            if (_sfxSource == null || _buildPlaceClip == null) return;
            _sfxSource.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
            _sfxSource.PlayOneShot(_buildPlaceClip, 0.75f);
        }

        public void PlayBuildDemolish()
        {
            if (_sfxSource == null || _buildDemolishClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_buildDemolishClip, 0.68f);
        }

        public void PlayRecallHum()
        {
            if (_sfxSource == null || _recallHumClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_recallHumClip, 0.62f);
        }

        private void GenerateAllClips()
        {
            _pickaxeClip = CreatePickaxeClink();
            _shatterClip = CreateOreShatter();
            _fuseClip = CreateDynamiteFuse();
            _boomClip = CreateDynamiteBoom();
            _scannerClip = CreateScannerPing();
            _conveyorHumClip = CreateConveyorHum();
            _cashChimeClip = CreateCashChime();
            _buzzerClip = CreateBuzzerError();
            _milestoneClip = CreateMilestoneSting();
            _uiClickClip = CreateUIClick();

            _monsterTelegraphClip = CreateMonsterTelegraph();
            _monsterHitClip = CreateMonsterHit();
            _monsterDefeatClip = CreateMonsterDefeat();
            _playerHurtClip = CreatePlayerHurt();
            _collapseWarningClip = CreateCollapseWarning();
            _buildPlaceClip = CreateBuildPlace();
            _buildDemolishClip = CreateBuildDemolish();
            _recallHumClip = CreateRecallHum();

            _bgmSurfaceClip = CreateSurfaceBgm();
            _bgmCavernClip = CreateCavernBgm();
            _bgmAbyssClip = CreateAbyssBgm();
        }

        private static float SoftClip(float x) => x / (1f + Mathf.Abs(x) * 0.45f);

        private static AudioClip BuildClip(string name, float durationSec, Func<int, float, float> sampleFn, float fadeSec = 0.008f)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * durationSec));
            float[] data = new float[count];
            int fadeSamples = Mathf.Min(count / 4, Mathf.RoundToInt(SampleRate * fadeSec));

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float s = SoftClip(sampleFn(i, t));
                if (i < fadeSamples)
                    s *= i / (float)fadeSamples;
                else if (i > count - fadeSamples)
                    s *= (count - i) / (float)fadeSamples;
                data[i] = Mathf.Clamp(s, -0.92f, 0.92f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreatePickaxeClink()
        {
            return BuildClip("SFX_PickaxeClink", 0.11f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 34f);
                float f1 = Mathf.Lerp(780f, 1140f, t / 0.11f);
                float s1 = Mathf.Sin(2f * Mathf.PI * f1 * t);
                float s2 = 0.25f * Mathf.Sin(2f * Mathf.PI * (f1 * 1.5f) * t);
                return (s1 + s2) * env * 0.55f;
            });
        }

        private static AudioClip CreateOreShatter()
        {
            var rng = new System.Random(101);
            float lp = 0f;
            return BuildClip("SFX_OreShatter", 0.24f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 17f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.24f);
                float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(620f, 190f, t / 0.24f) * t);
                return (lp * 0.55f + tone * 0.45f) * env * 0.62f;
            });
        }

        private static AudioClip CreateDynamiteFuse()
        {
            var rng = new System.Random(202);
            float lp = 0f;
            return BuildClip("SFX_DynamiteFuse", 1.2f, (i, t) =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.22f);
                float sputter = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 16f * t);
                return (white - lp) * sputter * 0.32f;
            });
        }

        private static AudioClip CreateDynamiteBoom()
        {
            var rng = new System.Random(303);
            float lp = 0f;
            return BuildClip("SFX_DynamiteBoom", 0.65f, (i, t) =>
            {
                float subEnv = Mathf.Exp(-t * 7f);
                float subFreq = Mathf.Lerp(105f, 34f, Mathf.Clamp01(t / 0.4f));
                float sub = Mathf.Sin(2f * Mathf.PI * subFreq * t) * subEnv;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.07f);
                float rumble = lp * Mathf.Exp(-t * 4.5f) * 1.4f;
                return (sub * 0.68f + rumble * 0.50f);
            });
        }

        private static AudioClip CreateScannerPing()
        {
            return BuildClip("SFX_ScannerPing", 0.55f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 6.8f);
                float s1 = Mathf.Sin(2f * Mathf.PI * 880f * t);
                float s2 = 0.22f * Mathf.Sin(2f * Mathf.PI * 1320f * t);
                return (s1 + s2) * env * 0.45f;
            });
        }

        private static AudioClip CreateConveyorHum()
        {
            var rng = new System.Random(404);
            float lp = 0f;
            return BuildClip("SFX_ConveyorHum", 4.0f, (i, t) =>
            {
                float hum = Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.38f
                          + Mathf.Sin(2f * Mathf.PI * 116f * t) * 0.14f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.025f);
                return (hum + lp * 0.5f) * 0.28f;
            }, 0.03f);
        }

        private static AudioClip CreateCashChime()
        {
            return BuildClip("SFX_CashChime", 0.28f, (i, t) =>
            {
                float freq = t < 0.09f ? 1046.5f : 1318.5f;
                float localT = t < 0.09f ? t : (t - 0.09f);
                float env = Mathf.Exp(-localT * 16f) * Mathf.Clamp01(localT / 0.01f);
                return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.15f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t)) * env * 0.48f;
            });
        }

        private static AudioClip CreateBuzzerError()
        {
            return BuildClip("SFX_BuzzerError", 0.20f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 10f);
                float a = Mathf.Sin(2f * Mathf.PI * 140f * t);
                float b = 0.45f * Mathf.Sin(2f * Mathf.PI * 195f * t);
                return (a + b) * env * 0.38f;
            });
        }

        private static AudioClip CreateMilestoneSting()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f }; // C5 - E5 - G5
            return BuildClip("SFX_MilestoneSting", 0.50f, (i, t) =>
            {
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float start = n * 0.11f;
                    if (t >= start)
                    {
                        float dt = t - start;
                        float env = Mathf.Exp(-dt * 9.5f) * Mathf.Clamp01(dt / 0.012f);
                        sum += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * env * 0.36f;
                    }
                }
                return sum;
            });
        }

        private static AudioClip CreateUIClick()
        {
            var rng = new System.Random(505);
            float lp = 0f;
            return BuildClip("SFX_UIClick", 0.025f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 130f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.35f);
                float snap = Mathf.Sin(2f * Mathf.PI * 1150f * t);
                return (lp * 0.35f + snap * 0.55f) * env * 0.45f;
            });
        }

        private static AudioClip CreateMonsterTelegraph()
        {
            return BuildClip("SFX_MonsterTelegraph", 0.72f, (i, t) =>
            {
                float p = Mathf.Clamp01(t / 0.72f);
                float freq = Mathf.Lerp(190f, 520f, p * p);
                float env = Mathf.Sin(p * Mathf.PI) * 0.55f;
                float pulse = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 12f * t);
                return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t)) * env * pulse;
            });
        }

        private static AudioClip CreateMonsterHit()
        {
            var rng = new System.Random(707);
            float lp = 0f;
            return BuildClip("SFX_MonsterHit", 0.16f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 22f);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(280f, 90f, t / 0.16f) * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.2f);
                return (thud * 0.65f + lp * 0.35f) * env * 0.6f;
            });
        }

        private static AudioClip CreateMonsterDefeat()
        {
            return BuildClip("SFX_MonsterDefeat", 0.38f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 9f);
                float f1 = Mathf.Lerp(480f, 160f, t / 0.38f);
                float chime = Mathf.Sin(2f * Mathf.PI * 987.77f * t) * Mathf.Exp(-t * 14f) * 0.35f;
                return (Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.5f * env) + chime;
            });
        }

        private static AudioClip CreatePlayerHurt()
        {
            return BuildClip("SFX_PlayerHurt", 0.22f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 16f);
                float freq = Mathf.Lerp(175f, 65f, t / 0.22f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.65f;
            });
        }

        private static AudioClip CreateCollapseWarning()
        {
            return BuildClip("SFX_CollapseWarning", 0.70f, (i, t) =>
            {
                float cycle = (t % 0.35f) / 0.35f;
                float env = Mathf.Sin(cycle * Mathf.PI);
                float freq = Mathf.Lerp(420f, 640f, cycle);
                return (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * 0.25f) * env * 0.5f;
            });
        }

        private static AudioClip CreateBuildPlace()
        {
            return BuildClip("SFX_BuildPlace", 0.24f, (i, t) =>
            {
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 95f, Mathf.Clamp01(t / 0.09f)) * t) * Mathf.Exp(-t * 26f);
                float chime = t > 0.04f ? Mathf.Sin(2f * Mathf.PI * 784f * t) * Mathf.Exp(-(t - 0.04f) * 16f) * 0.4f : 0f;
                return (thump * 0.55f + chime);
            });
        }

        private static AudioClip CreateBuildDemolish()
        {
            return BuildClip("SFX_BuildDemolish", 0.22f, (i, t) =>
            {
                float env = Mathf.Exp(-t * 15f);
                float freq = Mathf.Lerp(540f, 220f, t / 0.22f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
            });
        }

        private static AudioClip CreateRecallHum()
        {
            return BuildClip("SFX_RecallHum", 0.45f, (i, t) =>
            {
                float p = t / 0.45f;
                float freq = Mathf.Lerp(330f, 660f, p);
                float env = Mathf.Sin(p * Mathf.PI);
                return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * (freq * 1.5f) * t)) * env * 0.38f;
            });
        }

        private static AudioClip CreateSurfaceBgm()
        {
            var rng = new System.Random(606);
            float brown = 0f;
            float duration = 8.0f;
            return BuildClip("BGM_Surface", duration, (i, t) =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.994f + white * 0.025f, -0.35f, 0.35f);
                float lfo = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (1f / duration) * t);
                float pad = (Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.22f
                           + Mathf.Sin(2f * Mathf.PI * 277.18f * t) * 0.16f
                           + Mathf.Sin(2f * Mathf.PI * 329.63f * t) * 0.14f) * (0.45f + 0.55f * lfo);
                return brown * 0.45f + pad * 0.45f;
            }, 0.06f);
        }

        private static AudioClip CreateCavernBgm()
        {
            var rng = new System.Random(808);
            float brown = 0f;
            float duration = 8.0f;
            return BuildClip("BGM_CrystalCavern", duration, (i, t) =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.995f + white * 0.02f, -0.25f, 0.25f);
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (2f / duration) * t);
                float pad = (Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.24f
                           + Mathf.Sin(2f * Mathf.PI * 220.00f * t) * 0.18f
                           + Mathf.Sin(2f * Mathf.PI * 329.63f * t) * 0.12f * swell);
                return brown * 0.35f + pad * 0.50f;
            }, 0.06f);
        }

        private static AudioClip CreateAbyssBgm()
        {
            var rng = new System.Random(909);
            float brown = 0f;
            float duration = 8.0f;
            return BuildClip("BGM_AbyssalCore", duration, (i, t) =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.996f + white * 0.022f, -0.35f, 0.35f);
                float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (2f / duration) * t);
                float sub = (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.34f
                           + Mathf.Sin(2f * Mathf.PI * 82.41f * t) * 0.20f
                           + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.12f) * pulse;
                return brown * 0.50f + sub * 0.52f;
            }, 0.06f);
        }
    }
}
