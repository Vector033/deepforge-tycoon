using System;
using System.Collections;
using UnityEngine;

namespace DeepCore.Core
{
    /// <summary>
    /// Easing curves and coroutine tween helpers.
    /// Defaults to unscaled time so UI and pause transitions animate smoothly at Time.timeScale = 0.
    /// </summary>
    public static class Ease
    {
        public static float Linear(float t) => Mathf.Clamp01(t);

        public static float InQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }

        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static IEnumerator Tween(
            float duration,
            Action<float> apply,
            Func<float, float> ease = null,
            bool unscaled = true)
        {
            ease ??= OutCubic;
            if (duration <= 0.0001f)
            {
                apply?.Invoke(1f);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                apply?.Invoke(ease(t));
                yield return null;
            }

            apply?.Invoke(1f);
        }

        public static IEnumerator PunchScale(
            Transform target,
            Vector3 baseScale,
            float peakMultiplier = 1.2f,
            float duration = 0.16f,
            bool unscaled = false)
        {
            if (target == null) yield break;
            float half = duration * 0.4f;
            yield return Tween(half, v =>
            {
                if (target != null)
                    target.localScale = Vector3.LerpUnclamped(baseScale, baseScale * peakMultiplier, v);
            }, OutCubic, unscaled);

            yield return Tween(duration - half, v =>
            {
                if (target != null)
                    target.localScale = Vector3.LerpUnclamped(baseScale * peakMultiplier, baseScale, v);
            }, OutBack, unscaled);

            if (target != null)
                target.localScale = baseScale;
        }

        public static IEnumerator FadeCanvasGroup(
            CanvasGroup group,
            float fromAlpha,
            float toAlpha,
            float duration = 0.3f,
            bool unscaled = true)
        {
            if (group == null) yield break;
            group.alpha = fromAlpha;
            yield return Tween(duration, v =>
            {
                if (group != null)
                    group.alpha = Mathf.Lerp(fromAlpha, toAlpha, v);
            }, OutCubic, unscaled);
        }
    }
}
