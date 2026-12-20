using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Scene 3 Cracked Crystal Wall breachable with Dynamite [2] (guarding bonus Crystal cluster).
    /// </summary>
    public class CrackedWall : MonoBehaviour
    {
        [SerializeField] private string wallId = "S3_CrackedWall";
        [SerializeField] private Transform visualWrapper;
        [SerializeField] private Collider wallCollider;
        [SerializeField] private Material particleChipsMaterial;

        private bool _breached;
        private Vector3 _baseScale = Vector3.one;

        public bool IsBreached => _breached;

        private void Start()
        {
            if (visualWrapper == null && transform.childCount > 0)
                visualWrapper = transform.GetChild(0);
            if (visualWrapper != null)
                _baseScale = visualWrapper.localScale;
            if (wallCollider == null)
                wallCollider = GetComponent<Collider>();

            foreach (var tmp in GetComponentsInChildren<TMP_Text>(true))
            {
                OreCatalog.ApplyWorldOutline(tmp, 0.11f);
                WorldPillBackdrop.Attach(tmp, 0.45f, 0.22f, 1.8f);
            }

            if (GameManager.Instance != null && GameManager.Instance.IsUnlocked(wallId))
            {
                _breached = true;
                gameObject.SetActive(false);
            }
        }

        public void Breach()
        {
            if (_breached) return;
            _breached = true;

            GameManager.Instance?.MarkUnlocked(wallId);
            GameManager.Instance?.TriggerMilestoneBanner("Secret Crystal Chamber Breached!");
            ProceduralAudioManager.Instance?.PlayOreShatter();
            StartCoroutine(CollapseRoutine());
        }

        private IEnumerator CollapseRoutine()
        {
            if (wallCollider != null) wallCollider.enabled = false;
            SpawnDebrisBurst();

            if (visualWrapper != null)
            {
                Vector3 startScale = visualWrapper.localScale;
                yield return Ease.Tween(0.25f, t =>
                {
                    if (visualWrapper != null)
                        visualWrapper.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                }, Ease.OutCubic, false);
            }

            gameObject.SetActive(false);
        }

        private void SpawnDebrisBurst()
        {
            var go = new GameObject("WallBreachParticles");
            go.transform.position = transform.position + Vector3.up * 1.2f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.6f;
            main.startLifetime = 0.7f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.gravityModifier = 1.6f;
            main.startColor = Palette.Crystal;
            main.loop = false;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (particleChipsMaterial != null)
                pr.sharedMaterial = particleChipsMaterial;
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader != null)
                    pr.sharedMaterial = new Material(shader) { color = Palette.PureWhite };
            }

            ps.Emit(24);
            Destroy(go, 2f);
        }
    }
}
