using DeepCore.Audio;
using DeepCore.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// Obsidian+Bronze bottom dialogue box for Foreman Moro NPC interactions.
    /// </summary>
    public class NPCDialogUI : MonoBehaviour
    {
        public static NPCDialogUI Instance { get; private set; }

        [SerializeField] private GameObject dialogRoot;
        [SerializeField] private Transform panelScaleWrapper;
        [SerializeField] private TMP_Text speakerHeaderText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button continueButton;

        public bool IsOpen => dialogRoot != null && dialogRoot.activeSelf;
        public int LastClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            Instance = this;
            if (dialogRoot != null) dialogRoot.SetActive(false);
            if (continueButton != null)
                continueButton.onClick.AddListener(CloseDialog);
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (GameInput.WasInteractPressed() || GameInput.WasPausePressed() || GameInput.WasJumpPressed())
                CloseDialog();
        }

        public void OpenDialog(string header, string body)
        {
            if (dialogRoot == null) return;
            if (speakerHeaderText != null) speakerHeaderText.text = header;
            if (bodyText != null) bodyText.text = body;

            dialogRoot.SetActive(true);
            GameManager.Instance?.SetModalOverlayOpen(true);

            if (panelScaleWrapper != null)
            {
                StartCoroutine(Ease.Tween(0.20f, t =>
                {
                    if (panelScaleWrapper != null)
                        panelScaleWrapper.localScale = Vector3.LerpUnclamped(Vector3.one * 0.92f, Vector3.one, t);
                }, Ease.OutBack, true));
            }
        }

        public void CloseDialog()
        {
            if (dialogRoot == null || !dialogRoot.activeSelf) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            dialogRoot.SetActive(false);
            LastClosedFrame = Time.frameCount;
            GameManager.Instance?.SetModalOverlayOpen(false);
        }
    }
}
