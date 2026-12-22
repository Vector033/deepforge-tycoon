using System.Collections.Generic;
using DeepCore.Core;
using UnityEngine;

namespace DeepCore.Tycoon
{
    /// <summary>
    /// Deterministic waypoint-based conveyor spline. Guarantees 0% jams and smooth 60+ FPS travel.
    /// </summary>
    public class ConveyorSpine : MonoBehaviour
    {
        [Header("Spline & Speed")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float baseSpeed = 2.4f;
        [SerializeField] private float localSpeedMultiplier = 1f;

        [Header("Chunk Visuals (5 Staged Forms)")]
        [SerializeField] private Mesh rawChunkMesh;
        [SerializeField] private Mesh cleanedChunkMesh;
        [SerializeField] private Mesh ingotChunkMesh;
        [SerializeField] private Mesh forgedBlankChunkMesh;
        [SerializeField] private Mesh runeInfusedChunkMesh;
        [SerializeField] private Material chunkBaseMaterial;

        [Header("Processing Stations")]
        [SerializeField] private List<RefineryMachine> stations = new List<RefineryMachine>();
        [SerializeField] private List<Renderer> beltScrollRenderers = new List<Renderer>();

        private readonly List<OreChunk> _activeChunks = new List<OreChunk>();
        private readonly HashSet<(OreChunk, RefineryMachine)> _processedPairs = new HashSet<(OreChunk, RefineryMachine)>();
        private readonly Dictionary<RefineryMachine, float> _speedBoosts = new Dictionary<RefineryMachine, float>();
        private Mesh _fallbackMesh;

        private static Material _sharedScrollBeltMaterial;
        private static Texture2D _sharedChevronTexture;
        private float _scrollOffset;
        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        public float EffectiveSpeed
        {
            get
            {
                float globalMult = GameManager.Instance != null ? GameManager.Instance.ConveyorSpeedMultiplier : 1f;
                float boostMult = 1f;
                foreach (var kv in _speedBoosts)
                {
                    if (kv.Key != null && kv.Key.isActiveAndEnabled)
                        boostMult *= Mathf.Max(1f, kv.Value);
                }
                return baseSpeed * localSpeedMultiplier * boostMult * globalMult;
            }
        }

        private void Awake()
        {
            if (rawChunkMesh == null)
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _fallbackMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }
            SetupScrollingBelts();
        }

        public void SetLocalSpeedBoost(float multiplier)
        {
            localSpeedMultiplier = Mathf.Max(1f, multiplier);
        }

        public void RegisterSpeedBoost(RefineryMachine source, float multiplier)
        {
            if (source == null) return;
            _speedBoosts[source] = Mathf.Max(1f, multiplier);
        }

        public void UnregisterSpeedBoost(RefineryMachine source)
        {
            if (source != null)
                _speedBoosts.Remove(source);
        }

        public void RegisterStation(RefineryMachine machine)
        {
            if (machine != null && !stations.Contains(machine))
                stations.Add(machine);
        }

        public void UnregisterStation(RefineryMachine machine)
        {
            if (machine == null) return;
            stations.Remove(machine);
            _speedBoosts.Remove(machine);
            _processedPairs.RemoveWhere(p => p.Item2 == machine);
        }

        public void SetWaypoints(Transform[] newWaypoints)
        {
            waypoints = newWaypoints;
        }

        private void SetupScrollingBelts()
        {
            var mat = GetSharedScrollBeltMaterial();
            if (mat == null) return;

            if (beltScrollRenderers.Count == 0)
            {
                var childRenderers = GetComponentsInChildren<Renderer>(true);
                foreach (var r in childRenderers)
                {
                    if (r == null) continue;
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && mats[i].name.Contains("DarkBelt"))
                        {
                            mats[i] = mat;
                            changed = true;
                        }
                    }
                    if (changed)
                    {
                        r.sharedMaterials = mats;
                        beltScrollRenderers.Add(r);
                    }
                }
            }
            else
            {
                foreach (var r in beltScrollRenderers)
                {
                    if (r == null) continue;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && mats[i].name.Contains("DarkBelt"))
                            mats[i] = mat;
                    }
                    r.sharedMaterials = mats;
                }
            }
        }

        private static Material GetSharedScrollBeltMaterial()
        {
            if (_sharedScrollBeltMaterial != null) return _sharedScrollBeltMaterial;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;

            var tex = GetSharedChevronTexture();
            _sharedScrollBeltMaterial = new Material(shader) { name = "Mat_DarkBelt_Scroll" };
            _sharedScrollBeltMaterial.SetTexture("_BaseMap", tex);
            _sharedScrollBeltMaterial.mainTexture = tex;
            _sharedScrollBeltMaterial.SetColor("_BaseColor", Palette.PureWhite);
            _sharedScrollBeltMaterial.SetFloat("_Smoothness", 0.35f);
            _sharedScrollBeltMaterial.SetFloat("_Metallic", 0.15f);
            _sharedScrollBeltMaterial.EnableKeyword("_EMISSION");
            _sharedScrollBeltMaterial.SetTexture("_EmissionMap", tex);
            _sharedScrollBeltMaterial.SetColor("_EmissionColor", Palette.Hdr(Palette.Amber, 0.38f));
            return _sharedScrollBeltMaterial;
        }

        private static Texture2D GetSharedChevronTexture()
        {
            if (_sharedChevronTexture != null) return _sharedChevronTexture;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color32 bg = Palette.DarkBelt;
            Color32 chev = Palette.Amber;
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)size) - 0.5f;
                    // Tip points toward -v (Unity +Z forward on box-UV belt); wings trail toward +v (-Z)
                    int band = (y - Mathf.RoundToInt(Mathf.Abs(u) * 34f) + 64) % 32;
                    bool isChevron = Mathf.Abs(u) < 0.34f && band >= 10 && band <= 15;
                    pixels[y * size + x] = isChevron ? chev : bg;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            _sharedChevronTexture = tex;
            return _sharedChevronTexture;
        }

        public void SpawnChunk(OreType type, int baseValue, int startWaypointIndex = 0)
        {
            if (waypoints == null || waypoints.Length < 2) return;
            int idx = Mathf.Clamp(startWaypointIndex, 0, waypoints.Length - 2);

            var chunkGo = new GameObject($"OreChunk_{type}");
            chunkGo.transform.SetParent(transform);
            chunkGo.transform.position = waypoints[idx].position;
            chunkGo.transform.localScale = Vector3.one * 0.9f;

            var chunk = chunkGo.AddComponent<OreChunk>();
            chunk.Initialize(
                type,
                baseValue,
                rawChunkMesh != null ? rawChunkMesh : _fallbackMesh,
                cleanedChunkMesh != null ? cleanedChunkMesh : _fallbackMesh,
                ingotChunkMesh != null ? ingotChunkMesh : _fallbackMesh,
                forgedBlankChunkMesh != null ? forgedBlankChunkMesh : (ingotChunkMesh != null ? ingotChunkMesh : _fallbackMesh),
                runeInfusedChunkMesh != null ? runeInfusedChunkMesh : (forgedBlankChunkMesh != null ? forgedBlankChunkMesh : _fallbackMesh),
                chunkBaseMaterial);
            chunk.SegmentIndex = idx;
            chunk.SegmentProgress = 0f;

            _activeChunks.Add(chunk);
        }

        public OreChunk SpawnDuplicateOnSpine(OreChunk source, float lateralOffset = 0.28f)
        {
            if (source == null || waypoints == null || waypoints.Length < 2) return null;

            source.SetFlag(OreProcessFlags.Duplicated);
            source.LateralOffset = -Mathf.Abs(lateralOffset);

            var cloneGo = new GameObject($"OreChunk_{source.Type}_Clone");
            cloneGo.transform.SetParent(transform);
            cloneGo.transform.position = source.transform.position;
            cloneGo.transform.rotation = source.transform.rotation;
            cloneGo.transform.localScale = source.transform.localScale;

            var clone = cloneGo.AddComponent<OreChunk>();
            clone.Initialize(
                source.Type,
                source.BaseValue,
                rawChunkMesh != null ? rawChunkMesh : _fallbackMesh,
                cleanedChunkMesh != null ? cleanedChunkMesh : _fallbackMesh,
                ingotChunkMesh != null ? ingotChunkMesh : _fallbackMesh,
                forgedBlankChunkMesh != null ? forgedBlankChunkMesh : (ingotChunkMesh != null ? ingotChunkMesh : _fallbackMesh),
                runeInfusedChunkMesh != null ? runeInfusedChunkMesh : (forgedBlankChunkMesh != null ? forgedBlankChunkMesh : _fallbackMesh),
                chunkBaseMaterial,
                source.Flags | OreProcessFlags.Duplicated,
                source.ProcessingMultiplier,
                source.Stage,
                source.HeatTimer,
                Mathf.Abs(lateralOffset));

            clone.SegmentIndex = source.SegmentIndex;
            clone.SegmentProgress = source.SegmentProgress;

            // Mark all duplicators & previously visited stations as processed so clone cannot re-trigger duplicator loops
            for (int s = 0; s < stations.Count; s++)
            {
                var st = stations[s];
                if (st == null) continue;
                if (st.Role == MachineRole.QuantumDuplicator || _processedPairs.Contains((source, st)))
                    _processedPairs.Add((clone, st));
            }

            _activeChunks.Add(clone);
            return clone;
        }

        private void Update()
        {
            float speed = EffectiveSpeed;

            if (_sharedScrollBeltMaterial != null)
            {
                // Positive offset.y scrolls pattern toward decreasing v = Unity +Z (forward with ore chunks!)
                _scrollOffset = (_scrollOffset + speed * 0.45f * Time.deltaTime) % 1f;
                Vector2 offset = new Vector2(0f, _scrollOffset);
                _sharedScrollBeltMaterial.SetTextureOffset("_BaseMap", offset);
                _sharedScrollBeltMaterial.SetTextureOffset("_EmissionMap", offset);
                _sharedScrollBeltMaterial.SetVector(BaseMapStId, new Vector4(1f, 2f, 0f, _scrollOffset));
            }

            if (waypoints == null || waypoints.Length < 2) return;
            for (int i = _activeChunks.Count - 1; i >= 0; i--)
            {
                var chunk = _activeChunks[i];
                if (chunk == null)
                {
                    _activeChunks.RemoveAt(i);
                    continue;
                }

                chunk.TickHeat(Time.deltaTime);

                Transform a = waypoints[chunk.SegmentIndex];
                Transform b = waypoints[chunk.SegmentIndex + 1];
                float segLen = Mathf.Max(0.1f, Vector3.Distance(a.position, b.position));
                chunk.SegmentProgress += (speed / segLen) * Time.deltaTime;

                while (chunk.SegmentProgress >= 1f && chunk.SegmentIndex < waypoints.Length - 2)
                {
                    chunk.SegmentProgress -= 1f;
                    chunk.SegmentIndex++;
                    a = waypoints[chunk.SegmentIndex];
                    b = waypoints[chunk.SegmentIndex + 1];
                }

                Vector3 dir = (b.position - a.position);
                Vector3 right = dir.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, dir.normalized).normalized : Vector3.right;
                chunk.transform.position = Vector3.Lerp(a.position, b.position, Mathf.Clamp01(chunk.SegmentProgress)) + right * chunk.LateralOffset;
                if (dir.sqrMagnitude > 0.001f)
                    chunk.transform.rotation = Quaternion.LookRotation(dir);

                if (CheckStations(chunk))
                {
                    RemoveChunkAt(i);
                    continue;
                }

                if (chunk.SegmentIndex >= waypoints.Length - 2 && chunk.SegmentProgress >= 1f)
                {
                    // Fallback auto-sell at spine end if Seller station is slightly offset
                    var seller = FindSeller();
                    if (seller != null)
                        seller.ProcessChunk(chunk);
                    RemoveChunkAt(i);
                }
            }
        }

        private bool CheckStations(OreChunk chunk)
        {
            for (int s = 0; s < stations.Count; s++)
            {
                var station = stations[s];
                if (station == null || !station.isActiveAndEnabled) continue;
                if (station.Role == MachineRole.Hopper || station.Role == MachineRole.BiomeAutoMiner ||
                    station.Role == MachineRole.CoreExtractor) continue;

                float dist = Vector3.Distance(chunk.transform.position, station.ProcessPoint);
                if (dist <= station.TriggerRadius && !_processedPairs.Contains((chunk, station)))
                {
                    _processedPairs.Add((chunk, station));
                    bool consumed = station.ProcessChunk(chunk);
                    if (consumed) return true;
                }
            }
            return false;
        }

        private RefineryMachine FindSeller()
        {
            foreach (var s in stations)
            {
                if (s != null && s.isActiveAndEnabled && s.Role == MachineRole.Seller)
                    return s;
            }
            return null;
        }

        private void RemoveChunkAt(int index)
        {
            var chunk = _activeChunks[index];
            _activeChunks.RemoveAt(index);
            if (chunk != null)
            {
                _processedPairs.RemoveWhere(p => p.Item1 == chunk);
                Destroy(chunk.gameObject);
            }
        }
    }
}
