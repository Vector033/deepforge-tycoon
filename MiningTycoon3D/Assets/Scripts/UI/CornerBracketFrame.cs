using DeepCore.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// Procedurally draws crisp 4-corner L-ticks (┏ ┓ ┗ ┛) in Palette.BronzeGold / BracketWhite
    /// on any RectTransform panel or card for 'The Forge' signature frame look.
    /// </summary>
    public class CornerBracketFrame : MonoBehaviour
    {
        [SerializeField] private Color bracketColor;
        [SerializeField] private float armLength = 12f;
        [SerializeField] private float thickness = 2f;

        public static CornerBracketFrame Attach(GameObject target, Color? color = null, float armLength = 12f, float thickness = 2f)
        {
            if (target == null) return null;
            var frame = target.GetComponent<CornerBracketFrame>();
            if (frame == null) frame = target.AddComponent<CornerBracketFrame>();
            frame.bracketColor = color ?? Palette.BronzeGold;
            frame.armLength = armLength;
            frame.thickness = thickness;
            frame.RebuildBrackets();
            return frame;
        }

        private void Awake()
        {
            if (bracketColor.a <= 0.01f)
                bracketColor = Palette.BronzeGold;
            if (transform.Find("CornerBrackets") == null)
                RebuildBrackets();
        }

        public void SetColor(Color color)
        {
            bracketColor = color;
            var root = transform.Find("CornerBrackets");
            if (root == null)
            {
                RebuildBrackets();
                return;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                var img = root.GetChild(i).GetComponent<Image>();
                if (img != null) img.color = color;
            }
        }

        public void RebuildBrackets()
        {
            var existing = transform.Find("CornerBrackets");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            var root = new GameObject("CornerBrackets", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var rrt = root.GetComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;

            Color c = bracketColor.a <= 0.01f ? Palette.BronzeGold : bracketColor;

            // Top-Left ┏
            AddTick(root.transform, "TL_H", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(armLength, thickness), c);
            AddTick(root.transform, "TL_V", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, armLength), c);

            // Top-Right ┓
            AddTick(root.transform, "TR_H", new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(armLength, thickness), c);
            AddTick(root.transform, "TR_V", new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(thickness, armLength), c);

            // Bottom-Left ┗
            AddTick(root.transform, "BL_H", new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(armLength, thickness), c);
            AddTick(root.transform, "BL_V", new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(thickness, armLength), c);

            // Bottom-Right ┛
            AddTick(root.transform, "BR_H", new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(armLength, thickness), c);
            AddTick(root.transform, "BR_V", new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(thickness, armLength), c);
        }

        private static void AddTick(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }
    }
}
