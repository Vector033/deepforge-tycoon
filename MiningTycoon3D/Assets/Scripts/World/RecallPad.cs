using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Safe Recall Waypoint Pad placed in Layer 2B (Frostspire Shrine) and Layer 3 (Caldera Ring).
    /// Pressing [E] teleports the player directly back to Surface Base with 0 ore loss.
    /// </summary>
    public class RecallPad : MonoBehaviour
    {
        [SerializeField] private string padName = "Recall Waypoint Pad";
        [SerializeField] private TMP_Text labelText;

        private Transform _playerCam;

        private void Awake()
        {
            if (labelText == null)
            {
                var go = new GameObject("RecallPadLabel");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 1.95f, 0f);
                labelText = go.AddComponent<TextMeshPro>();
                labelText.fontSize = 1.45f;
                labelText.alignment = TextAlignmentOptions.Center;
                labelText.fontStyle = FontStyles.Bold;
                labelText.color = Palette.Cobalt;
                labelText.text = $"[E] {padName}\nINSTANT BASE RECALL";
                labelText.textWrappingMode = TextWrappingModes.NoWrap;
                go.GetComponent<RectTransform>().sizeDelta = new Vector2(5.2f, 1.2f);
            }
            OreCatalog.ApplyWorldOutline(labelText, 0.11f);
            WorldPillBackdrop.Attach(labelText, 0.44f, 0.20f, 1.8f);
        }

        private void LateUpdate()
        {
            if (_playerCam == null && Camera.main != null) _playerCam = Camera.main.transform;
            if (_playerCam != null && labelText != null)
            {
                Vector3 dir = labelText.transform.position - _playerCam.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    labelText.transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        public void Configure(string title)
        {
            padName = title;
            if (labelText != null)
                labelText.text = $"[E] {padName}\nINSTANT BASE RECALL";
        }

        public string GetPromptText() => $"[E] {padName} (Safe Return to Base)";

        public void Interact()
        {
            var mgr = MineCollapseManager.Instance != null
                ? MineCollapseManager.Instance
                : FindAnyObjectByType<MineCollapseManager>();
            if (mgr != null)
                mgr.TriggerInstantSafeRecall(padName);
            else
                GameManager.Instance?.RaiseStatusAlert("Recalled to Surface Base!");
        }
    }
}
