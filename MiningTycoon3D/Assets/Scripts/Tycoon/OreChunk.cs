using DeepCore.Core;
using UnityEngine;

namespace DeepCore.Tycoon
{
    /// <summary>
    /// Visual ore chunk traveling along a deterministic ConveyorSpine.
    /// Swaps mesh & color cleanly from Raw -> Cleaned -> Ingot without physics collisions.
    /// </summary>
    public class OreChunk : MonoBehaviour
    {
        public OreType Type { get; private set; }
        public int BaseValue { get; private set; }
        public float ProcessingMultiplier { get; private set; } = 1f;
        public ChunkStage Stage { get; private set; } = ChunkStage.Raw;
        public int SegmentIndex { get; set; }
        public float SegmentProgress { get; set; }

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _rawMesh;
        private Mesh _cleanedMesh;
        private Mesh _ingotMesh;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public int FinalSellValue
        {
            get
            {
                float prestige = GameManager.Instance != null ? GameManager.Instance.PrestigeMultiplier : 1f;
                float autoSell = GameManager.Instance != null ? GameManager.Instance.AutoSellMultiplier : 1f;
                return Mathf.Max(1, Mathf.RoundToInt(BaseValue * ProcessingMultiplier * prestige * autoSell));
            }
        }

        public void Initialize(
            OreType type,
            int baseValue,
            Mesh rawMesh,
            Mesh cleanedMesh,
            Mesh ingotMesh,
            Material baseMaterial)
        {
            Type = type;
            BaseValue = baseValue;
            ProcessingMultiplier = 1f;
            Stage = ChunkStage.Raw;
            SegmentIndex = 0;
            SegmentProgress = 0f;

            _rawMesh = rawMesh;
            _cleanedMesh = cleanedMesh;
            _ingotMesh = ingotMesh;

            _meshFilter = gameObject.GetComponent<MeshFilter>();
            if (_meshFilter == null) _meshFilter = gameObject.AddComponent<MeshFilter>();

            _meshRenderer = gameObject.GetComponent<MeshRenderer>();
            if (_meshRenderer == null) _meshRenderer = gameObject.AddComponent<MeshRenderer>();

            if (baseMaterial != null)
                _meshRenderer.sharedMaterial = baseMaterial;

            _mpb = new MaterialPropertyBlock();
            ApplyVisualStage();
        }

        public void UpgradeStage(ChunkStage newStage, float multiplierFactor)
        {
            ProcessingMultiplier *= multiplierFactor;
            if ((int)newStage > (int)Stage)
                Stage = newStage;
            ApplyVisualStage();
        }

        public void ApplyMultiplierOnly(float multiplierFactor)
        {
            ProcessingMultiplier *= multiplierFactor;
        }

        private void ApplyVisualStage()
        {
            if (_meshFilter != null)
            {
                Mesh chosen = Stage switch
                {
                    ChunkStage.Cleaned => _cleanedMesh != null ? _cleanedMesh : _rawMesh,
                    ChunkStage.Ingot => _ingotMesh != null ? _ingotMesh : _rawMesh,
                    _ => _rawMesh
                };
                if (chosen != null) _meshFilter.sharedMesh = chosen;
            }

            if (_meshRenderer != null)
            {
                _meshRenderer.GetPropertyBlock(_mpb);
                Color c = OreCatalog.GetColor(Type);
                _mpb.SetColor(BaseColorId, c);
                float emit = Stage == ChunkStage.Ingot ? 1.4f : (Stage == ChunkStage.Cleaned ? 0.6f : 0.15f);
                _mpb.SetColor(EmissionColorId, Palette.Hdr(c, emit));
                _meshRenderer.SetPropertyBlock(_mpb);
            }
        }
    }
}
