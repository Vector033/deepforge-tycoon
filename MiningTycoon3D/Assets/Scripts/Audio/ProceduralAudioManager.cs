using System;
using System.Collections.Generic;
using DeepCore.Core;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace DeepCore.Audio
{
    /// <summary>
    /// Real-foley SoundFX & Biome Ambience Manager (Sasquatch B Studios architecture):
    /// loads mastered CC0 + curated foley AudioClip[] banks from Resources/Audio/{SFX,BGM},
    /// plays non-repeating random clip variations with subtle pitch/volume jitter,
    /// routes world-space cues through a 12-voice 3D spatial AudioSource pool,
    /// and crossfades 3 real Biome Ambience beds cleanly by scene & mining depth.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        private const int SpatialPoolSize = 12;

        [SerializeField] private AudioMixer optionalMixer;

        private AudioSource _uiSource;
        private AudioSource[] _spatialPool;
        private int _spatialCursor;
        private AudioSource _loopHumSource;
        private AudioSource _bgmSurfaceSource;
        private AudioSource _bgmCavernSource;
        private AudioSource _bgmAbyssSource;

        private readonly Dictionary<string, int> _lastIndex = new Dictionary<string, int>(32);

        private AudioClip[] _pickaxeClips;
        private AudioClip[] _critImpactClips;
        private AudioClip[] _swingWhooshClips;
        private AudioClip[] _dashWhooshClips;
        private AudioClip[] _shatterClips;
        private AudioClip[] _orePickupClips;
        private AudioClip[] _cashChimeClips;
        private AudioClip[] _fuseClips;
        private AudioClip[] _boomClips;
        private AudioClip[] _golemShockwaveClips;
        private AudioClip[] _monsterTelegraphClips;
        private AudioClip[] _monsterHitClips;
        private AudioClip[] _monsterDefeatClips;
        private AudioClip[] _crawlerTelegraphClips;
        private AudioClip[] _crawlerHitClips;
        private AudioClip[] _crawlerDefeatClips;
        private AudioClip[] _playerHurtClips;
        private AudioClip[] _foremanTalkClips;
        private AudioClip[] _footstepClips;
        private AudioClip[] _buildPlaceClips;
        private AudioClip[] _buildDemolishClips;
        private AudioClip[] _splashClips;
        private AudioClip[] _scannerClips;
        private AudioClip[] _milestoneClips;
        private AudioClip[] _uiClickClips;
        private AudioClip[] _buzzerClips;
        private AudioClip[] _collapseWarningClips;
        private AudioClip[] _recallHumClips;

        private AudioClip _conveyorHumClip;
        private AudioClip _bgmSurfaceClip;
        private AudioClip _bgmCavernClip;
        private AudioClip _bgmAbyssClip;

        private int _totalSfxClipCount;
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

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;

            BuildSpatialPool();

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

            LoadAudioBanks();

            if (_conveyorHumClip != null)
                _loopHumSource.clip = _conveyorHumClip;
            if (_bgmSurfaceClip != null)
            {
                _bgmSurfaceSource.clip = _bgmSurfaceClip;
                _bgmSurfaceSource.Play();
            }
            if (_bgmCavernClip != null)
            {
                _bgmCavernSource.clip = _bgmCavernClip;
                _bgmCavernSource.Play();
            }
            if (_bgmAbyssClip != null)
            {
                _bgmAbyssSource.clip = _bgmAbyssClip;
                _bgmAbyssSource.Play();
            }

            if (GameManager.Instance != null)
                ApplyVolumes(GameManager.Instance.MusicVolume, GameManager.Instance.SFXVolume);
            else
                ApplyVolumes(_musicVol, _sfxVol);
        }

        private void BuildSpatialPool()
        {
            _spatialPool = new AudioSource[SpatialPoolSize];
            for (int i = 0; i < SpatialPoolSize; i++)
            {
                var voiceGo = new GameObject($"SpatialVoice_{i:00}");
                voiceGo.transform.SetParent(transform, false);
                var src = voiceGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0.88f;
                src.minDistance = 3.5f;
                src.maxDistance = 42f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                _spatialPool[i] = src;
            }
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
            if (GameManager.Instance != null && _loopHumSource != null && _loopHumSource.clip != null)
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
                Vector3 pos = _depthTracker.position;
                if (pos.y >= -5f)
                {
                    targetSurface = 1f;
                }
                else if (pos.y >= -44f)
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
            float masterMusic = _hasMixerMusicParam ? 0.34f : _musicVol * 0.34f;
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
                _loopHumSource.volume = _hasMixerSfxParam ? 0.09f : _sfxVol * 0.09f;
            if (_uiSource != null)
                _uiSource.volume = _hasMixerSfxParam ? 1f : _sfxVol;
        }

        public void PlayPickaxeClink(int comboIndex, bool isCrit = false, Vector3? worldPos = null)
        {
            float basePitch = 0.94f + Mathf.Clamp(comboIndex, 0, 8) * 0.06f;
            PlayFromBank(_pickaxeClips, "pickaxe", 0.72f, basePitch, 0.05f, worldPos);
            if (isCrit)
                PlayFromBank(_critImpactClips, "crit", 0.86f, 1.0f, 0.04f, worldPos);
        }

        public void PlayPickaxeWhoosh(int comboIndex, bool isCrit = false)
        {
            float basePitch = isCrit ? 0.86f : 1.0f + Mathf.Clamp(comboIndex, 0, 4) * 0.08f;
            PlayFromBank(_swingWhooshClips, "swing", isCrit ? 0.62f : 0.44f, basePitch, 0.05f, null);
        }

        public void PlayDashWhoosh() => PlayFromBank(_dashWhooshClips, "dash", 0.68f, 1.0f, 0.06f, null);

        public void PlayGolemShockwave(Vector3? worldPos = null) => PlayFromBank(_golemShockwaveClips, "shockwave", 0.92f, 0.96f, 0.05f, worldPos);

        public void PlayOrePickup(int rarityTier = 0, Vector3? worldPos = null)
        {
            float basePitch = 0.92f + Mathf.Clamp(rarityTier, 0, 5) * 0.07f;
            PlayFromBank(_orePickupClips, "pickup", 0.66f, basePitch, 0.03f, worldPos);
        }

        public void PlayOreShatter(Vector3? worldPos = null) => PlayFromBank(_shatterClips, "shatter", 0.84f, 1.0f, 0.06f, worldPos);

        public void PlayDynamiteFuse(Vector3? worldPos = null) => PlayFromBank(_fuseClips, "fuse", 0.52f, 1.0f, 0.04f, worldPos);

        public void PlayDynamiteBoom(Vector3? worldPos = null) => PlayFromBank(_boomClips, "boom", 0.95f, 0.98f, 0.06f, worldPos);

        public void PlayScannerPing() => PlayFromBank(_scannerClips, "scanner", 0.70f, 1.0f, 0.02f, null);

        public void PlayCashChime(Vector3? worldPos = null) => PlayFromBank(_cashChimeClips, "cash", 0.76f, 1.0f, 0.05f, worldPos);

        public void PlayBuzzerError() => PlayFromBank(_buzzerClips, "buzzer", 0.64f, 1.0f, 0.03f, null);

        public void PlayMilestoneSting() => PlayFromBank(_milestoneClips, "milestone", 0.78f, 1.0f, 0.02f, null);

        public void PlayUIClick() => PlayFromBank(_uiClickClips, "click", 0.45f, 1.0f, 0.04f, null);

        public void PlayMonsterTelegraph(Vector3? worldPos = null, bool isCrawler = false) =>
            PlayFromBank(isCrawler ? _crawlerTelegraphClips : _monsterTelegraphClips, isCrawler ? "ctelegraph" : "telegraph", isCrawler ? 0.68f : 0.78f, isCrawler ? 1.08f : 1.0f, 0.06f, worldPos);

        public void PlayMonsterHit(Vector3? worldPos = null, bool isCrawler = false) =>
            PlayFromBank(isCrawler ? _crawlerHitClips : _monsterHitClips, isCrawler ? "chit" : "mhit", isCrawler ? 0.72f : 0.76f, isCrawler ? 1.05f : 1.0f, 0.08f, worldPos);

        public void PlayMonsterDefeat(Vector3? worldPos = null, bool isCrawler = false) =>
            PlayFromBank(isCrawler ? _crawlerDefeatClips : _monsterDefeatClips, isCrawler ? "cdefeat" : "mdefeat", isCrawler ? 0.80f : 0.84f, 1.0f, 0.05f, worldPos);

        public void PlayPlayerHurt() => PlayFromBank(_playerHurtClips, "phurt", 0.78f, 1.0f, 0.05f, null);

        public void PlayCollapseWarning() => PlayFromBank(_collapseWarningClips, "collapse", 0.68f, 1.0f, 0.02f, null);

        public void PlayBuildPlace(Vector3? worldPos = null) => PlayFromBank(_buildPlaceClips, "bplace", 0.74f, 1.0f, 0.05f, worldPos);

        public void PlayBuildDemolish(Vector3? worldPos = null) => PlayFromBank(_buildDemolishClips, "bdemolish", 0.68f, 1.0f, 0.05f, worldPos);

        public void PlayRecallHum() => PlayFromBank(_recallHumClips, "recall", 0.62f, 1.0f, 0.03f, null);

        public void PlayFootstep(bool sprinting) =>
            PlayFromBank(_footstepClips, "footstep", sprinting ? 0.34f : 0.24f, sprinting ? 1.08f : 0.96f, 0.08f, null);

        public void PlayForemanTalk(Vector3? worldPos = null) =>
            PlayFromBank(_foremanTalkClips, "foreman", 0.82f, 1.0f, 0.04f, worldPos);

        public void PlaySplash(Vector3? worldPos = null) =>
            PlayFromBank(_splashClips, "splash", 0.76f, 1.0f, 0.06f, worldPos);

        private void PlayFromBank(AudioClip[] clips, string bankKey, float volume, float basePitch, float pitchJitter, Vector3? worldPos)
        {
            if (clips == null || clips.Length == 0) return;

            int idx = PickClipIndex(clips, bankKey);
            AudioClip clip = clips[idx];
            if (clip == null) return;

            float pitch = basePitch + (pitchJitter > 0f ? UnityEngine.Random.Range(-pitchJitter, pitchJitter) : 0f);
            float jitteredVol = volume * UnityEngine.Random.Range(0.94f, 1.04f);

            if (worldPos.HasValue && _spatialPool != null && _spatialPool.Length > 0)
            {
                AudioSource voice = _spatialPool[_spatialCursor];
                _spatialCursor = (_spatialCursor + 1) % _spatialPool.Length;
                voice.transform.position = worldPos.Value;
                voice.pitch = pitch;
                float sfxScale = _hasMixerSfxParam ? 1f : _sfxVol;
                voice.PlayOneShot(clip, jitteredVol * sfxScale);
                return;
            }

            if (_uiSource == null) return;
            _uiSource.pitch = pitch;
            _uiSource.PlayOneShot(clip, jitteredVol);
        }

        private int PickClipIndex(AudioClip[] clips, string bankKey)
        {
            if (clips.Length == 1) return 0;
            _lastIndex.TryGetValue(bankKey, out int last);
            int pick = UnityEngine.Random.Range(0, clips.Length);
            if (pick == last)
                pick = (pick + UnityEngine.Random.Range(1, clips.Length)) % clips.Length;
            _lastIndex[bankKey] = pick;
            return pick;
        }

        private void LoadAudioBanks()
        {
            AudioClip[] allSfx = Resources.LoadAll<AudioClip>("Audio/SFX");
            Array.Sort(allSfx, (a, b) => string.CompareOrdinal(a.name, b.name));
            _totalSfxClipCount = allSfx.Length;

            _pickaxeClips = FilterByPrefix(allSfx, "pickaxe_clink_");
            _critImpactClips = FilterByPrefix(allSfx, "crit_impact_");
            _swingWhooshClips = FilterByPrefix(allSfx, "swing_whoosh_");
            _dashWhooshClips = FilterByPrefix(allSfx, "dash_whoosh_");
            _shatterClips = FilterByPrefix(allSfx, "ore_shatter_");
            _orePickupClips = FilterByPrefix(allSfx, "ore_pickup_");
            _cashChimeClips = FilterByPrefix(allSfx, "cash_chime_");
            _fuseClips = FilterByPrefix(allSfx, "dynamite_fuse_");
            _boomClips = FilterByPrefix(allSfx, "dynamite_boom_");
            _golemShockwaveClips = FilterByPrefix(allSfx, "golem_shockwave_");
            _monsterTelegraphClips = FilterByPrefix(allSfx, "monster_telegraph_");
            _monsterHitClips = FilterByPrefix(allSfx, "monster_hit_");
            _monsterDefeatClips = FilterByPrefix(allSfx, "monster_defeat_");
            _crawlerTelegraphClips = FilterByPrefix(allSfx, "crawler_telegraph_");
            _crawlerHitClips = FilterByPrefix(allSfx, "crawler_hit_");
            _crawlerDefeatClips = FilterByPrefix(allSfx, "crawler_defeat_");
            _playerHurtClips = FilterByPrefix(allSfx, "player_hurt_");
            _foremanTalkClips = FilterByPrefix(allSfx, "foreman_talk_");
            _footstepClips = FilterByPrefix(allSfx, "footstep_");
            _buildPlaceClips = FilterByPrefix(allSfx, "build_place_");
            _buildDemolishClips = FilterByPrefix(allSfx, "build_demolish_");
            _splashClips = FilterByPrefix(allSfx, "splash_");
            _scannerClips = FilterByPrefix(allSfx, "scanner_ping_");
            _milestoneClips = FilterByPrefix(allSfx, "milestone_");
            _uiClickClips = FilterByPrefix(allSfx, "ui_click_");
            _buzzerClips = FilterByPrefix(allSfx, "buzzer_error_");
            _collapseWarningClips = FilterByPrefix(allSfx, "collapse_warn_");
            _recallHumClips = FilterByPrefix(allSfx, "recall_hum_");

            _conveyorHumClip = Resources.Load<AudioClip>("Audio/BGM/conveyor_hum");
            _bgmSurfaceClip = Resources.Load<AudioClip>("Audio/BGM/bgm_surface");
            _bgmCavernClip = Resources.Load<AudioClip>("Audio/BGM/bgm_cavern");
            _bgmAbyssClip = Resources.Load<AudioClip>("Audio/BGM/bgm_abyss");
        }

        private static AudioClip[] FilterByPrefix(AudioClip[] pool, string prefix)
        {
            var matches = new List<AudioClip>(6);
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] != null && pool[i].name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    matches.Add(pool[i]);
            }
            return matches.ToArray();
        }

        public string GetLoadedAudioSummary()
        {
            AudioClip[][] banks =
            {
                _pickaxeClips, _critImpactClips, _swingWhooshClips, _dashWhooshClips,
                _shatterClips, _orePickupClips, _cashChimeClips, _fuseClips,
                _boomClips, _golemShockwaveClips, _monsterTelegraphClips, _monsterHitClips,
                _monsterDefeatClips, _crawlerTelegraphClips, _crawlerHitClips, _crawlerDefeatClips,
                _playerHurtClips, _foremanTalkClips, _footstepClips,
                _buildPlaceClips, _buildDemolishClips, _splashClips, _scannerClips,
                _milestoneClips, _uiClickClips, _buzzerClips, _collapseWarningClips, _recallHumClips
            };
            int loadedBanks = 0;
            for (int i = 0; i < banks.Length; i++)
                if (banks[i] != null && banks[i].Length > 0) loadedBanks++;

            int loadedLoops = 0;
            if (_conveyorHumClip != null) loadedLoops++;
            if (_bgmSurfaceClip != null) loadedLoops++;
            if (_bgmCavernClip != null) loadedLoops++;
            if (_bgmAbyssClip != null) loadedLoops++;

            return $"LoadedBanks={loadedBanks}/{banks.Length}, TotalSfxClips={_totalSfxClipCount}, LoadedLoops={loadedLoops}/4, SpatialPool={SpatialPoolSize}";
        }
    }
}
