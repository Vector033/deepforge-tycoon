using System.Collections.Generic;
using DeepCore.Core;
using DeepCore.Tycoon;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Pools 6 Prop_FloorChevron meshes gliding along ground height (Y + 0.04m, zero Z-fighting)
    /// between the player and QuestManager.CurrentWaypointTarget in a forward traveling wave (< < <).
    /// </summary>
    public class WayfindingChevronPath : MonoBehaviour
    {
        public static WayfindingChevronPath Instance { get; private set; }

        [SerializeField] private Mesh chevronMesh;
        [SerializeField] private Material chevronMaterial;
        [SerializeField] private int poolSize = 6;
        [SerializeField] private float spacing = 2.2f;

        private Transform[] _chevrons;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private Transform _playerTransform;
        private readonly List<Vector3> _routePoints = new List<Vector3>(10);
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public static WayfindingChevronPath EnsureExists()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<WayfindingChevronPath>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            var go = new GameObject("WayfindingChevronPath");
            return go.AddComponent<WayfindingChevronPath>();
        }

        public void ConfigureAssets(Mesh mesh, Material mat)
        {
            chevronMesh = mesh;
            chevronMaterial = mat;
            RebuildPoolVisuals();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _mpb = new MaterialPropertyBlock();
            EnsurePool();
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance;
            var qm = QuestManager.Instance;
            if (gm == null || qm == null || gm.CurrentState != GameState.Playing || gm.IsModalOverlayOpen || !qm.HasWaypoint)
            {
                SetAllVisible(false);
                return;
            }

            if (_playerTransform == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }
            if (_playerTransform == null)
            {
                SetAllVisible(false);
                return;
            }

            Vector3 start = _playerTransform.position;
            qm.GetWalkableWaypointPath(start, _routePoints);
            if (_routePoints.Count < 2)
            {
                SetAllVisible(false);
                return;
            }

            float totalRouteLen = 0f;
            for (int seg = 0; seg < _routePoints.Count - 1; seg++)
                totalRouteLen += Vector3.Distance(_routePoints[seg], _routePoints[seg + 1]);

            if (totalRouteLen < 3.4f)
            {
                SetAllVisible(false);
                return;
            }

            float waveTime = Time.time * 3.4f;
            int visibleCount = Mathf.Min(poolSize, Mathf.Max(1, Mathf.FloorToInt((totalRouteLen - 2.0f) / spacing)));

            for (int i = 0; i < _chevrons.Length; i++)
            {
                if (i >= visibleCount)
                {
                    if (_chevrons[i].gameObject.activeSelf)
                        _chevrons[i].gameObject.SetActive(false);
                    continue;
                }

                float along = 2.2f + i * spacing;
                if (!SampleAlongRoute(_routePoints, along, out Vector3 samplePos, out Vector3 segDir))
                {
                    if (_chevrons[i].gameObject.activeSelf)
                        _chevrons[i].gameObject.SetActive(false);
                    continue;
                }

                if (!TryFindWalkableFloor(samplePos, out float groundY, out Vector3 normal, out bool blockedByMachine))
                {
                    if (_chevrons[i].gameObject.activeSelf)
                        _chevrons[i].gameObject.SetActive(false);
                    continue;
                }

                if (blockedByMachine)
                {
                    if (_chevrons[i].gameObject.activeSelf)
                        _chevrons[i].gameObject.SetActive(false);
                    continue;
                }

                _chevrons[i].gameObject.SetActive(true);
                _chevrons[i].position = new Vector3(samplePos.x, groundY + 0.065f, samplePos.z);

                Vector3 flatDir = new Vector3(segDir.x, 0f, segDir.z);
                Vector3 dirNorm = flatDir.sqrMagnitude > 0.0001f ? flatDir.normalized : segDir.normalized;
                Vector3 projectedFwd = Vector3.ProjectOnPlane(dirNorm, normal).normalized;
                if (projectedFwd.sqrMagnitude > 0.001f)
                    _chevrons[i].rotation = Quaternion.LookRotation(projectedFwd, normal);

                float wave = 0.5f + 0.5f * Mathf.Sin(waveTime - i * 0.72f);
                float scale = Mathf.Lerp(0.75f, 1.05f, wave);
                _chevrons[i].localScale = new Vector3(scale, 1f, scale);

                if (_renderers[i] != null)
                {
                    _renderers[i].GetPropertyBlock(_mpb);
                    Color col = Palette.WithAlpha(Palette.FloorChevronGlow, Mathf.Lerp(0.35f, 1.0f, wave));
                    _mpb.SetColor(BaseColorId, col);
                    _mpb.SetColor(EmissionColorId, Palette.Hdr(Palette.FloorChevronGlow, Mathf.Lerp(0.8f, 3.0f, wave)));
                    _renderers[i].SetPropertyBlock(_mpb);
                }
            }
        }

        private static bool SampleAlongRoute(List<Vector3> pts, float distance, out Vector3 pos, out Vector3 dir)
        {
            float accum = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                Vector3 delta = b - a;
                float len = delta.magnitude;
                if (len < 0.001f) continue;

                if (accum + len >= distance)
                {
                    float t = Mathf.Clamp01((distance - accum) / len);
                    pos = Vector3.Lerp(a, b, t);
                    dir = delta / len;
                    return true;
                }
                accum += len;
            }
            pos = pts[pts.Count - 1];
            dir = Vector3.forward;
            return false;
        }

        private bool TryFindWalkableFloor(Vector3 samplePos, out float groundY, out Vector3 normal, out bool blockedByMachine)
        {
            groundY = samplePos.y;
            normal = Vector3.up;
            blockedByMachine = false;

            Vector3 rayOrigin = new Vector3(samplePos.x, samplePos.y + 2.4f, samplePos.z);
            int count = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, _hitBuffer, 8.5f, ~0, QueryTriggerInteraction.Ignore);
            if (count <= 0) return true;

            float bestFloorY = float.NegativeInfinity;
            bool foundFloor = false;
            float highestObstacleY = float.NegativeInfinity;

            for (int i = 0; i < count; i++)
            {
                var hit = _hitBuffer[i];
                if (hit.collider == null || hit.collider.CompareTag("Player")) continue;

                Transform t = hit.collider.transform;
                bool isObstacle =
                    t.GetComponentInParent<ConveyorSpine>() != null ||
                    t.GetComponentInParent<RefineryMachine>() != null ||
                    t.GetComponentInParent<OreNode>() != null ||
                    t.GetComponentInParent<CaveMonsterAI>() != null ||
                    t.GetComponentInParent<BreakableRockBlock>() != null ||
                    t.name.Contains("Conveyor") ||
                    t.name.Contains("Cliff") ||
                    t.name.Contains("Wall");

                if (isObstacle)
                {
                    if (hit.point.y > highestObstacleY)
                        highestObstacleY = hit.point.y;
                    continue;
                }

                // Walkable surface (flat floor, bridge, altar steps, or <= 45 deg ramp)
                if (hit.normal.y >= 0.65f && hit.point.y > bestFloorY && hit.point.y <= samplePos.y + 1.8f)
                {
                    bestFloorY = hit.point.y;
                    normal = hit.normal;
                    foundFloor = true;
                }
            }

            if (foundFloor)
            {
                groundY = bestFloorY;
                if (highestObstacleY > bestFloorY + 0.12f)
                    blockedByMachine = true;
                return true;
            }

            return highestObstacleY == float.NegativeInfinity;
        }

        private void EnsurePool()
        {
            if (_chevrons != null && _chevrons.Length == poolSize) return;

            if (chevronMesh == null) chevronMesh = BuildFallbackChevronMesh();
            if (chevronMaterial == null) chevronMaterial = BuildFallbackChevronMaterial();

            _chevrons = new Transform[poolSize];
            _renderers = new Renderer[poolSize];

            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject($"FloorChevron_{i}");
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = chevronMesh;

                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sharedMaterial = chevronMaterial;

                go.SetActive(false);
                _chevrons[i] = go.transform;
                _renderers[i] = mr;
            }
        }

        private void RebuildPoolVisuals()
        {
            if (_chevrons == null) return;
            for (int i = 0; i < _chevrons.Length; i++)
            {
                if (_chevrons[i] == null) continue;
                var mf = _chevrons[i].GetComponent<MeshFilter>();
                if (mf != null && chevronMesh != null) mf.sharedMesh = chevronMesh;
                if (_renderers[i] != null && chevronMaterial != null) _renderers[i].sharedMaterial = chevronMaterial;
            }
        }

        private void SetAllVisible(bool visible)
        {
            if (_chevrons == null) return;
            for (int i = 0; i < _chevrons.Length; i++)
            {
                if (_chevrons[i] != null && _chevrons[i].gameObject.activeSelf != visible)
                    _chevrons[i].gameObject.SetActive(visible);
            }
        }

        private static Material BuildFallbackChevronMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader) { name = "Mat_FloorChevron_Runtime" };
            mat.SetColor(BaseColorId, Palette.FloorChevronGlow);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_EMISSION");
            mat.SetColor(EmissionColorId, Palette.Hdr(Palette.FloorChevronGlow, 2.2f));
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        private static Mesh BuildFallbackChevronMesh()
        {
            var mesh = new Mesh { name = "FallbackFloorChevron" };
            // Sleek flat V-chevron pointing +Z
            Vector3[] verts =
            {
                new Vector3(0f, 0f, 0.42f),      // 0 nose
                new Vector3(0f, 0f, 0.16f),      // 1 inner apex
                new Vector3(-0.48f, 0f, -0.30f), // 2 left outer wing
                new Vector3(-0.30f, 0f, -0.38f), // 3 left inner wing
                new Vector3(0.48f, 0f, -0.30f),  // 4 right outer wing
                new Vector3(0.30f, 0f, -0.38f)   // 5 right inner wing
            };
            int[] tris =
            {
                0, 3, 2,
                0, 1, 3,
                0, 4, 5,
                0, 5, 1
            };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
