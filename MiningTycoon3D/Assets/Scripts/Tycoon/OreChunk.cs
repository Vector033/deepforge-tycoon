using DeepCore.Core;
using UnityEngine;

namespace DeepCore.Tycoon
{
    /// <summary>
    /// Visual ore chunk traveling along a deterministic ConveyorSpine.
    /// Tracks OreProcessFlags + HeatTimer (cooling molten glow) and swaps meshes across all 5 forms:
    /// Raw -> Cleaned -> MoltenIngot -> ForgedBlank -> RuneInfused.
    /// </summary>
    public class OreChunk : MonoBehaviour
    {
        public OreType Type { get; private set; }
        public int BaseValue { get; private set; }
        public float ProcessingMultiplier { get; private set; } = 1f;
        public OreProcessFlags Flags { get; private set; } = OreProcessFlags.None;
        public float HeatTimer { get; private set; }
        public ChunkStage Stage { get; private set; } = ChunkStage.Raw;
        public int SegmentIndex { get; set; }
        public float SegmentProgress { get; set; }
        public float LateralOffset { get; set; }

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _rawMesh;
        private Mesh _cleanedMesh;
        private Mesh _moltenIngotMesh;
        private Mesh _forgedBlankMesh;
        private Mesh _runeInfusedMesh;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public bool HasMasterworkSynergy =>
            HasFlag(OreProcessFlags.Washed) &&
            HasFlag(OreProcessFlags.Smelted) &&
            HasFlag(OreProcessFlags.Forged) &&
            HasFlag(OreProcessFlags.RuneInfused);

        public int FinalSellValue
        {
            get
            {
                float prestige = GameManager.Instance != null ? GameManager.Instance.PrestigeMultiplier : 1f;
                float autoSell = GameManager.Instance != null ? GameManager.Instance.AutoSellMultiplier : 1f;
                float synergy = HasMasterworkSynergy ? 1.15f : 1f;
                return Mathf.Max(1, Mathf.RoundToInt(BaseValue * ProcessingMultiplier * synergy * prestige * autoSell));
            }
        }

        public bool HasFlag(OreProcessFlags flag) => (Flags & flag) == flag;
        public void SetFlag(OreProcessFlags flag) => Flags |= flag;

        public void Initialize(
            OreType type,
            int baseValue,
            Mesh rawMesh,
            Mesh cleanedMesh,
            Mesh moltenIngotMesh,
            Mesh forgedBlankMesh,
            Mesh runeInfusedMesh,
            Material baseMaterial,
            OreProcessFlags initialFlags = OreProcessFlags.None,
            float initialMultiplier = 1f,
            ChunkStage initialStage = ChunkStage.Raw,
            float initialHeat = 0f,
            float lateralOffset = 0f)
        {
            Type = type;
            BaseValue = baseValue;
            ProcessingMultiplier = Mathf.Max(0.1f, initialMultiplier);
            Flags = initialFlags;
            Stage = initialStage;
            HeatTimer = Mathf.Max(0f, initialHeat);
            LateralOffset = lateralOffset;
            SegmentIndex = 0;
            SegmentProgress = 0f;

            _rawMesh = rawMesh;
            _cleanedMesh = cleanedMesh;
            _moltenIngotMesh = moltenIngotMesh;
            _forgedBlankMesh = forgedBlankMesh;
            _runeInfusedMesh = runeInfusedMesh;

            _meshFilter = gameObject.GetComponent<MeshFilter>();
            if (_meshFilter == null) _meshFilter = gameObject.AddComponent<MeshFilter>();

            _meshRenderer = gameObject.GetComponent<MeshRenderer>();
            if (_meshRenderer == null) _meshRenderer = gameObject.AddComponent<MeshRenderer>();

            if (baseMaterial != null)
                _meshRenderer.sharedMaterial = baseMaterial;

            _mpb = new MaterialPropertyBlock();
            ApplyVisualStage();
        }

        public void SetHeat(float seconds)
        {
            HeatTimer = Mathf.Clamp(seconds, 0f, 16f);
            ApplyVisualHeat();
        }

        public void AddHeat(float extraSeconds)
        {
            if (!HasFlag(OreProcessFlags.Smelted) && HeatTimer <= 0f) return;
            HeatTimer = Mathf.Clamp(HeatTimer + extraSeconds, 0f, 16f);
            ApplyVisualHeat();
        }

        public void TickHeat(float dt)
        {
            if (HeatTimer <= 0f) return;
            HeatTimer = Mathf.Max(0f, HeatTimer - dt);
            ApplyVisualHeat();
        }

        public void UpgradeProcess(OreProcessFlags flag, ChunkStage newStage, float multiplierFactor)
        {
            Flags |= flag;
            ProcessingMultiplier *= multiplierFactor;
            if ((int)newStage > (int)Stage)
                Stage = newStage;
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
                    ChunkStage.MoltenIngot => _moltenIngotMesh != null ? _moltenIngotMesh : (_cleanedMesh != null ? _cleanedMesh : _rawMesh),
                    ChunkStage.ForgedBlank => _forgedBlankMesh != null ? _forgedBlankMesh : (_moltenIngotMesh != null ? _moltenIngotMesh : _rawMesh),
                    ChunkStage.RuneInfused => _runeInfusedMesh != null ? _runeInfusedMesh : (_forgedBlankMesh != null ? _forgedBlankMesh : _rawMesh),
                    _ => _rawMesh
                };
                if (chosen != null) _meshFilter.sharedMesh = chosen;
            }

            ApplyVisualHeat();
        }

        private void ApplyVisualHeat()
        {
            if (_meshRenderer == null || _mpb == null) return;
            _meshRenderer.GetPropertyBlock(_mpb);
            Color baseCol = OreCatalog.GetColor(Type);
            float heatNorm = Mathf.Clamp01(HeatTimer / 8.0f);

            Color visualBase = heatNorm > 0.01f
                ? Color.Lerp(baseCol, Palette.HeatMolten, heatNorm * 0.65f)
                : baseCol;
            _mpb.SetColor(BaseColorId, visualBase);

            float stageEmit = Stage switch
            {
                ChunkStage.Cleaned => 0.45f,
                ChunkStage.MoltenIngot => 0.85f,
                ChunkStage.ForgedBlank => 0.95f,
                ChunkStage.RuneInfused => 1.85f,
                _ => 0.15f
            };

            Color emitCol = heatNorm > 0.01f
                ? Color.Lerp(baseCol, Palette.HeatMolten, heatNorm)
                : (Stage == ChunkStage.RuneInfused ? Color.Lerp(baseCol, Palette.EssenceViolet, 0.45f) : baseCol);

            float finalEmit = Mathf.Max(stageEmit, heatNorm * 2.4f);
            _mpb.SetColor(EmissionColorId, Palette.Hdr(emitCol, finalEmit));
            _meshRenderer.SetPropertyBlock(_mpb);
        }
    }
}
