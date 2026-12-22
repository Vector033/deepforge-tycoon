using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.Player;
using DeepCore.UI;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Mini faceted glowing ore chunk dropped on Rock shatter or Monster death.
    /// Arcs outward (0.35s) then magnetically accelerates into the player (0.30s),
    /// triggering pickup SFX, backpack deposit, and Rarity Loot Toast.
    /// </summary>
    public class OreMagnetChunk : MonoBehaviour
    {
        private static Mesh _sharedCrystalMesh;
        private static Material _sharedChunkMaterial;

        private OreType _oreType;
        private bool _grantOre;
        private Vector3 _velocity;
        private Transform _playerTransform;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public static void SpawnBurst(Vector3 origin, OreType oreType, int visualCount = 3, int grantCount = 1)
        {
            int count = Mathf.Clamp(visualCount, 1, 5);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"OreMagnetChunk_{oreType}_{i}");
                go.transform.position = origin + Vector3.up * 0.45f;
                go.transform.localScale = Vector3.one * Random.Range(0.22f, 0.30f);

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetSharedCrystalMesh();

                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.sharedMaterial = GetSharedMaterial();

                var chunk = go.AddComponent<OreMagnetChunk>();
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(2.2f, 4.0f);
                Vector3 arcVel = new Vector3(ring.x, Random.Range(3.8f, 5.6f), ring.y);
                chunk.Launch(oreType, i < grantCount, arcVel);
            }
        }

        private void Launch(OreType oreType, bool grantOre, Vector3 initialVelocity)
        {
            _oreType = oreType;
            _grantOre = grantOre;
            _velocity = initialVelocity;
            _mpb = new MaterialPropertyBlock();

            var mr = GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Color c = OreCatalog.GetColor(oreType);
                mr.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, c);
                _mpb.SetColor(EmissionColorId, Palette.Hdr(c, 2.0f));
                mr.SetPropertyBlock(_mpb);
            }

            StartCoroutine(MagnetRoutine());
        }

        private IEnumerator MagnetRoutine()
        {
            // Phase 1: Outward arc (0.35s)
            const float arcDur = 0.35f;
            float elapsed = 0f;
            while (elapsed < arcDur)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                _velocity += Vector3.up * (-15f * dt);
                transform.position += _velocity * dt;
                transform.Rotate(Vector3.up * 320f * dt + Vector3.right * 180f * dt, Space.Self);
                yield return null;
            }

            // Phase 2: Magnetic acceleration into player (0.30s)
            Vector3 pullStart = transform.position;
            const float pullDur = 0.30f;
            elapsed = 0f;
            while (elapsed < pullDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / pullDur);
                float ease = t * t * t; // accelerating pull

                if (_playerTransform == null)
                {
                    if (PlayerFPSController.Instance != null)
                        _playerTransform = PlayerFPSController.Instance.transform;
                    else
                    {
                        var p = GameObject.FindGameObjectWithTag("Player");
                        if (p != null) _playerTransform = p.transform;
                    }
                }

                Vector3 target = _playerTransform != null
                    ? _playerTransform.position + Vector3.up * 0.95f
                    : pullStart;

                transform.position = Vector3.Lerp(pullStart, target, ease);
                transform.localScale = Vector3.one * Mathf.Lerp(0.26f, 0.08f, ease);
                transform.Rotate(Vector3.up * 540f * Time.deltaTime, Space.Self);
                yield return null;
            }

            Collect();
            Destroy(gameObject);
        }

        private void Collect()
        {
            if (!_grantOre) return;

            var gm = GameManager.Instance;
            if (gm != null && gm.TryAddOre(_oreType))
            {
                OreRarity rarity = OreCatalog.GetRarity(_oreType);
                ProceduralAudioManager.Instance?.PlayOrePickup((int)rarity, transform.position);
                HUDController.Instance?.ShowLootToast(_oreType, 1);
            }
        }

        private static Material GetSharedMaterial()
        {
            if (_sharedChunkMaterial != null) return _sharedChunkMaterial;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _sharedChunkMaterial = new Material(shader) { name = "Mat_OreMagnetChunk_Runtime" };
            _sharedChunkMaterial.SetColor(BaseColorId, Palette.PureWhite);
            _sharedChunkMaterial.SetFloat("_Smoothness", 0.72f);
            _sharedChunkMaterial.SetFloat("_Metallic", 0.35f);
            _sharedChunkMaterial.EnableKeyword("_EMISSION");
            _sharedChunkMaterial.SetColor(EmissionColorId, Palette.Clear);
            return _sharedChunkMaterial;
        }

        private static Mesh GetSharedCrystalMesh()
        {
            if (_sharedCrystalMesh != null) return _sharedCrystalMesh;
            var mesh = new Mesh { name = "FacetedOreChunk" };
            Vector3 top = new Vector3(0f, 0.75f, 0f);
            Vector3 bot = new Vector3(0f, -0.75f, 0f);
            Vector3 n = new Vector3(0f, 0.05f, 0.55f);
            Vector3 e = new Vector3(0.55f, -0.05f, 0f);
            Vector3 s = new Vector3(0f, 0.05f, -0.55f);
            Vector3 w = new Vector3(-0.55f, -0.05f, 0f);

            mesh.vertices = new[]
            {
                top, n, e, top, e, s, top, s, w, top, w, n,
                bot, e, n, bot, s, e, bot, w, s, bot, n, w
            };
            int[] tris = new int[24];
            for (int i = 0; i < 24; i++) tris[i] = i;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _sharedCrystalMesh = mesh;
            return _sharedCrystalMesh;
        }
    }
}
