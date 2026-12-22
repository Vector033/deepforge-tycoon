using System.Collections;
using System.Collections.Generic;
using DeepCore.Core;
using TMPro;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Pooled world-space TMP floating damage popup (-18 white / -42 CRIT! bold gold 1.35x punch).
    /// </summary>
    public class FloatingDamagePopup : MonoBehaviour
    {
        private static readonly Queue<FloatingDamagePopup> Pool = new Queue<FloatingDamagePopup>();
        private static Transform _poolRoot;

        private TMP_Text _tmp;
        private Transform _camTransform;
        private Coroutine _animRoutine;

        public static void Spawn(Vector3 worldPos, int damage, bool isCrit)
        {
            string label = isCrit ? $"-{damage} CRIT!" : $"-{damage}";
            Color col = isCrit ? Palette.CritGold : Palette.PureWhite;
            SpawnCustom(worldPos, label, col, isCrit ? 1.35f : 1.0f, isCrit ? 3.5f : 2.8f);
        }

        public static void SpawnCustom(Vector3 worldPos, string text, Color color, float scalePunch = 1.0f, float fontSize = 2.9f)
        {
            var popup = Acquire();
            popup.Play(worldPos, text, color, scalePunch, fontSize);
        }

        private static FloatingDamagePopup Acquire()
        {
            while (Pool.Count > 0)
            {
                var p = Pool.Dequeue();
                if (p != null)
                {
                    p.gameObject.SetActive(true);
                    return p;
                }
            }

            if (_poolRoot == null)
            {
                var rootGo = new GameObject("DamagePopupPool");
                DontDestroyOnLoad(rootGo);
                _poolRoot = rootGo.transform;
            }

            var go = new GameObject("DamagePopup");
            go.transform.SetParent(_poolRoot, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            var rt = go.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(5f, 1.5f);
            OreCatalog.ApplyWorldOutline(tmp, 0.14f);

            var comp = go.AddComponent<FloatingDamagePopup>();
            comp._tmp = tmp;
            return comp;
        }

        private void Play(Vector3 worldPos, string text, Color color, float scalePunch, float fontSize)
        {
            if (_animRoutine != null) StopCoroutine(_animRoutine);

            Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.05f, 0.20f), Random.Range(-0.22f, 0.22f));
            transform.position = worldPos + jitter;
            transform.localScale = Vector3.one * scalePunch;

            if (_tmp != null)
            {
                _tmp.text = text;
                _tmp.fontSize = fontSize;
                _tmp.color = color;
                _tmp.ForceMeshUpdate();
            }

            _animRoutine = StartCoroutine(AnimateRoutine(transform.position, color, scalePunch));
        }

        private IEnumerator AnimateRoutine(Vector3 startPos, Color baseColor, float targetPunch)
        {
            Vector3 drift = new Vector3(Random.Range(-0.25f, 0.25f), 0.95f, Random.Range(-0.25f, 0.25f));
            const float duration = 0.65f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = Ease.OutCubic(t);

                // Upward arc
                float arc = Mathf.Sin(t * Mathf.PI) * 0.28f;
                transform.position = Vector3.Lerp(startPos, startPos + drift, eased) + Vector3.up * arc;

                float pop = t < 0.22f
                    ? Mathf.LerpUnclamped(0.55f, targetPunch, Ease.OutBack(t / 0.22f))
                    : Mathf.Lerp(targetPunch, 0.85f, (t - 0.22f) / 0.78f);
                transform.localScale = Vector3.one * pop;

                if (_camTransform == null && Camera.main != null) _camTransform = Camera.main.transform;
                if (_camTransform != null)
                {
                    Vector3 lookDir = transform.position - _camTransform.position;
                    lookDir.y = 0f;
                    if (lookDir.sqrMagnitude > 0.001f)
                        transform.rotation = Quaternion.LookRotation(lookDir);
                }

                if (_tmp != null)
                {
                    float alpha = t < 0.55f ? 1f : 1f - Mathf.InverseLerp(0.55f, 1f, t);
                    _tmp.color = Palette.WithAlpha(baseColor, alpha);
                }

                yield return null;
            }

            gameObject.SetActive(false);
            Pool.Enqueue(this);
        }
    }
}
