using DeepCore.Core;
using TMPro;
using UnityEngine;

namespace DeepCore.UI
{
    /// <summary>
    /// Attaches a crisp #0F172A (82% alpha) URP-safe rounded pill quad behind any world-space TMP_Text
    /// so text remains 100% legible over both bright sand and dark basalt.
    /// </summary>
    public class WorldPillBackdrop : MonoBehaviour
    {
        private static Material _sharedPillMaterial;
        private static Texture2D _sharedPillTexture;
        private static Mesh _sharedQuadMesh;

        private TMP_Text _tmp;
        private Transform _pillTransform;
        private MeshRenderer _pillRenderer;
        private float _padX = 0.45f;
        private float _padY = 0.22f;
        private float _minWidth = 1.4f;
        private string _lastText;
        private float _lastFontSize;

        public static WorldPillBackdrop Attach(TMP_Text target, float padX = 0.45f, float padY = 0.22f, float minWidth = 1.4f)
        {
            if (target == null) return null;
            var existing = target.GetComponent<WorldPillBackdrop>();
            if (existing != null)
            {
                existing._padX = padX;
                existing._padY = padY;
                existing._minWidth = minWidth;
                existing.RefreshSize(force: true);
                return existing;
            }

            var comp = target.gameObject.AddComponent<WorldPillBackdrop>();
            comp._padX = padX;
            comp._padY = padY;
            comp._minWidth = minWidth;
            comp.Initialize(target);
            return comp;
        }

        private void Awake()
        {
            if (_tmp == null)
            {
                var t = GetComponent<TMP_Text>();
                if (t != null) Initialize(t);
            }
        }

        private void Initialize(TMP_Text target)
        {
            _tmp = target;
            if (_tmp == null) return;

            var existingChild = transform.Find("WorldPillBackdropQuad");
            if (existingChild != null)
            {
                _pillTransform = existingChild;
                _pillRenderer = existingChild.GetComponent<MeshRenderer>();
            }
            else
            {
                var quad = new GameObject("WorldPillBackdropQuad");
                quad.transform.SetParent(transform, false);
                quad.transform.localPosition = new Vector3(0f, 0f, 0.03f);
                quad.transform.localRotation = Quaternion.identity;

                var mf = quad.AddComponent<MeshFilter>();
                mf.sharedMesh = GetSharedQuadMesh();
                _pillRenderer = quad.AddComponent<MeshRenderer>();
                _pillRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _pillRenderer.receiveShadows = false;
                _pillRenderer.sharedMaterial = GetSharedPillMaterial();
                _pillTransform = quad.transform;
            }

            RefreshSize(force: true);
        }

        private void LateUpdate()
        {
            if (_tmp == null || _pillTransform == null) return;
            if (_tmp.text != _lastText || !Mathf.Approximately(_tmp.fontSize, _lastFontSize))
                RefreshSize(force: false);
        }

        public void SetVisible(bool visible)
        {
            if (_pillTransform != null)
                _pillTransform.gameObject.SetActive(visible);
        }

        public void RefreshSize(bool force)
        {
            if (_tmp == null || _pillTransform == null) return;
            if (!force && _tmp.text == _lastText && Mathf.Approximately(_tmp.fontSize, _lastFontSize))
                return;

            _lastText = _tmp.text;
            _lastFontSize = _tmp.fontSize;

            if (string.IsNullOrEmpty(_lastText))
            {
                _pillTransform.gameObject.SetActive(false);
                return;
            }

            _pillTransform.gameObject.SetActive(true);
            Vector2 pref = _tmp.GetPreferredValues(_lastText);
            float w = Mathf.Max(_minWidth, Mathf.Min(pref.x + _padX * 0.7f, 4.8f));
            float h = Mathf.Clamp(pref.y + _padY * 0.65f, 0.38f, 1.15f);
            _pillTransform.localScale = new Vector3(w, h, 1f);
        }

        private static Mesh GetSharedQuadMesh()
        {
            if (_sharedQuadMesh != null) return _sharedQuadMesh;
            var temp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _sharedQuadMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(temp);
            return _sharedQuadMesh;
        }

        private static Material GetSharedPillMaterial()
        {
            if (_sharedPillMaterial != null) return _sharedPillMaterial;

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            _sharedPillMaterial = new Material(shader) { name = "Mat_WorldPillBackdrop_Runtime" };
            _sharedPillMaterial.mainTexture = GetSharedPillTexture();
            _sharedPillMaterial.SetTexture("_BaseMap", _sharedPillTexture);
            _sharedPillMaterial.SetColor("_BaseColor", Palette.PillBackdrop);
            _sharedPillMaterial.color = Palette.PillBackdrop;

            // Configure URP Transparent surface so 82% alpha and rounded corners blend cleanly
            _sharedPillMaterial.SetFloat("_Surface", 1f);
            _sharedPillMaterial.SetFloat("_Blend", 0f);
            _sharedPillMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedPillMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _sharedPillMaterial.SetFloat("_ZWrite", 0f);
            _sharedPillMaterial.SetOverrideTag("RenderType", "Transparent");
            _sharedPillMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _sharedPillMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 1;
            return _sharedPillMaterial;
        }

        private static Texture2D GetSharedPillTexture()
        {
            if (_sharedPillTexture != null) return _sharedPillTexture;

            const int w = 128;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float radius = h * 0.24f;
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;
            float innerW = halfW - radius;
            float innerH = halfH - radius;

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - halfW) - innerW, 0f);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - halfH) - innerH, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    float alpha = Mathf.Clamp01(0.5f - dist * 0.8f);

                    byte aByte = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * w + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _sharedPillTexture = tex;
            return _sharedPillTexture;
        }
    }
}
