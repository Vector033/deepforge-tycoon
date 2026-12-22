using System;
using DeepCore.Audio;
using DeepCore.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// Shared runtime UI builder utilities for Save Slots, Confirmation Modals,
    /// Help & Controls reference, and Accessibility Sliders (zero literal Color constants).
    /// </summary>
    public static class RuntimeUIHelper
    {
        public static GameObject CreateBox(string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = color;
            return go;
        }

        public static TMP_Text CreateText(string name, Transform parent, string text, float size,
            FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button CreateButton(string name, Transform parent, string label, float fontSize,
            Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, Color? border = null)
        {
            var go = CreateBox(name, parent, bgColor, anchorMin, anchorMax, pivot, pos, size);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            var cols = btn.colors;
            cols.normalColor = Palette.PureWhite;
            cols.highlightedColor = Palette.WithAlpha(Palette.PureWhite, 0.9f);
            cols.pressedColor = Palette.WithAlpha(Palette.PureWhite, 0.75f);
            btn.colors = cols;
            if (border.HasValue)
                CornerBracketFrame.Attach(go, border.Value, 8f, 1.5f);

            var txt = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            txt.rectTransform.offsetMin = new Vector2(8f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-8f, -4f);
            return btn;
        }

        public static Slider CreateSliderRow(Transform parent, string label, float yOffset,
            float min, float max, float defaultVal, out TMP_Text valueLabel)
        {
            var row = CreateBox($"Row_{label}", parent, Palette.Clear,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, yOffset), new Vector2(-56f, 52f));
            row.GetComponent<Image>().raycastTarget = false;

            var lbl = CreateText("Label", row.transform, label, 18, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Left);
            lbl.rectTransform.anchorMin = new Vector2(0f, 1f);
            lbl.rectTransform.anchorMax = new Vector2(0.72f, 1f);
            lbl.rectTransform.pivot = new Vector2(0f, 1f);
            lbl.rectTransform.anchoredPosition = Vector2.zero;
            lbl.rectTransform.sizeDelta = new Vector2(0f, 24f);

            valueLabel = CreateText("Value", row.transform, "", 17, FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Right);
            valueLabel.rectTransform.anchorMin = new Vector2(0.72f, 1f);
            valueLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            valueLabel.rectTransform.pivot = new Vector2(1f, 1f);
            valueLabel.rectTransform.anchoredPosition = Vector2.zero;
            valueLabel.rectTransform.sizeDelta = new Vector2(0f, 24f);

            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            var srt = sliderGo.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.anchoredPosition = new Vector2(0f, 4f);
            srt.sizeDelta = new Vector2(0f, 22f);

            CreateBox("Background", sliderGo.transform, Palette.DarkBelt,
                new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var fillArea = new GameObject("FillArea").AddComponent<RectTransform>();
            fillArea.SetParent(sliderGo.transform, false);
            fillArea.anchorMin = new Vector2(0f, 0.25f);
            fillArea.anchorMax = new Vector2(1f, 0.75f);
            fillArea.offsetMin = new Vector2(6f, 0f);
            fillArea.offsetMax = new Vector2(-6f, 0f);

            var fill = CreateBox("Fill", fillArea, Palette.BronzeGold, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var handleArea = new GameObject("HandleSlideArea").AddComponent<RectTransform>();
            handleArea.SetParent(sliderGo.transform, false);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(8f, 0f);
            handleArea.offsetMax = new Vector2(-8f, 0f);

            var handle = CreateBox("Handle", handleArea, Palette.TextPrimary,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 0f));

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = defaultVal;
            return slider;
        }

        public static string FormatPlayTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60:D2}:{s % 60:D2}";
        }

        public static string GetFullGuideRichText()
        {
            string gold = ColorUtility.ToHtmlStringRGB(Palette.BronzeBright);
            string ice = ColorUtility.ToHtmlStringRGB(Palette.GlacialIce);
            string green = ColorUtility.ToHtmlStringRGB(Palette.Affordable);
            return
                $"<color=#{gold}><b>CONTROLS</b></color>\n" +
                "  • <b>WASD / Space / Shift</b> : Move, Jump & Sprint\n" +
                "  • <b>Q</b> : Combat Dash Dodge (0.30s invulnerability frames)\n" +
                "  • <b>LMB / 1–3</b> : 3-Hit Pickaxe Combo / Dynamite Bomb / Ore Scanner\n" +
                "  • <b>E</b> : Interact (Talk to Foreman Moro, Hopper, Shop NPC, Altar, Portal)\n" +
                "  • <b>B / 1–8 / X</b> : Build Mode, Select Machine, or Demolish (100% Refund)\n" +
                "  • <b>Hold H</b> : Emergency Recall back to Surface Refinery Base\n" +
                "  • <b>Tab / Esc / F1</b> : Upgrade Shop / Pause & Manual Save / Help Guide\n\n" +
                $"<color=#{gold}><b>STAGED FORGE ORDER (~4.5x + Masterwork Synergy)</b></color>\n" +
                "  <b>1. Ore Washer [1]</b> (x1.2, prevents -30% Slag)  ->  <b>2. Blast Smelter [2]</b> (x1.35 + 8s Heat)\n" +
                "  <b>3. Forge Press [3]</b> (x1.5 while HOT!)  ->  <b>4. Cryo Infuser [4]</b> (x1.6 + ✦Essence)\n" +
                "  <i>Tip: [7] Early Auto-Miner drills Tin/Copper/Iron on the 2 West Drill Sockets only.</i>\n\n" +
                $"<color=#{ice}><b>PROGRESSION GATES & MONSTER ARMOR</b></color>\n" +
                "  • <b>Blast-Proof Frozen Gate:</b> Requires T3 Cobalt Pickaxe (Power 40; Bombs bounce)\n" +
                "  • <b>Monster Armor:</b> Crawler = T2+ | Magma Golem = T3+ | Ice Golem = T4+ | Queen = T5+\n" +
                $"  • <b>T6 Altar Relic:</b> Defeat Ice Golem + own T5 Pickaxe + $12,000 + 3✦\n" +
                $"<color=#{green}><b>SAFETY NET:</b></color> Emergency Evac or Mine Collapse never loses carried ores — you keep everything in your Backpack!";
        }
    }

    /// <summary>
    /// Reusable centered confirmation modal (Nielsen #5 Error Prevention: Overwrite / Delete / Prestige).
    /// </summary>
    public class ConfirmModalDialog
    {
        public GameObject Root { get; }
        private readonly TMP_Text _titleText;
        private readonly TMP_Text _bodyText;
        private readonly TMP_Text _confirmBtnText;
        private readonly Image _confirmBtnImage;
        private readonly Button _confirmBtn;
        private readonly Button _cancelBtn;
        private Action _onConfirm;

        public bool IsOpen => Root != null && Root.activeSelf;

        public ConfirmModalDialog(Transform parent, string objectName = "ConfirmModalRoot")
        {
            Root = RuntimeUIHelper.CreateBox(objectName, parent, Palette.Scrim,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var panel = RuntimeUIHelper.CreateBox("ConfirmPanel", Root.transform, Palette.ObsidianModal,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(540f, 310f));
            CornerBracketFrame.Attach(panel, Palette.BronzeGold, 14f, 2f);

            _titleText = RuntimeUIHelper.CreateText("Title", panel.transform, "CONFIRM ACTION?", 24,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Center);
            _titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _titleText.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            _titleText.rectTransform.sizeDelta = new Vector2(-40f, 38f);

            _bodyText = RuntimeUIHelper.CreateText("Body", panel.transform, "", 16,
                FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.Center);
            _bodyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _bodyText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _bodyText.rectTransform.offsetMin = new Vector2(28f, 86f);
            _bodyText.rectTransform.offsetMax = new Vector2(-28f, -68f);

            _cancelBtn = RuntimeUIHelper.CreateButton("CancelBtn", panel.transform, "CANCEL", 17,
                Palette.ObsidianCard, Palette.TextPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-115f, 22f), new Vector2(200f, 46f), Palette.BronzeBorder);

            _confirmBtn = RuntimeUIHelper.CreateButton("ConfirmBtn", panel.transform, "CONFIRM", 17,
                Palette.Unaffordable, Palette.TextPrimary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(115f, 22f), new Vector2(200f, 46f), Palette.BracketWhite);
            _confirmBtnImage = _confirmBtn.GetComponent<Image>();
            _confirmBtnText = _confirmBtn.GetComponentInChildren<TMP_Text>();

            _cancelBtn.onClick.AddListener(Hide);
            _confirmBtn.onClick.AddListener(() =>
            {
                ProceduralAudioManager.Instance?.PlayUIClick();
                var cb = _onConfirm;
                Hide();
                cb?.Invoke();
            });

            Root.SetActive(false);
        }

        public void Show(string title, string body, string confirmLabel, Color confirmColor, Action onConfirm)
        {
            _titleText.text = title;
            _bodyText.text = body;
            if (_confirmBtnText != null) _confirmBtnText.text = confirmLabel;
            if (_confirmBtnImage != null) _confirmBtnImage.color = confirmColor;
            _onConfirm = onConfirm;
            Root.transform.SetAsLastSibling();
            Root.SetActive(true);
        }

        public void Hide()
        {
            if (Root != null) Root.SetActive(false);
            _onConfirm = null;
        }
    }
}
