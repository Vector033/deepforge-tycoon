using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Gently sways the Lantern_Lamp child pivot of Env_LanternPost.fbx.
    /// </summary>
    public class LanternSway : MonoBehaviour
    {
        [SerializeField] private Transform lampPivot;
        [SerializeField] private float swayAmplitudeDeg = 4.5f;
        [SerializeField] private float swaySpeed = 1.6f;

        private Quaternion _baseLocalRot = Quaternion.identity;
        private float _phaseOffset;

        private void Awake()
        {
            if (lampPivot == null)
                lampPivot = transform.Find("Lantern_Lamp");
            if (lampPivot != null)
                _baseLocalRot = lampPivot.localRotation;

            Vector3 p = transform.position;
            _phaseOffset = (p.x * 0.7f + p.z * 0.5f) % 6.28318f;
        }

        private void Update()
        {
            if (lampPivot == null) return;
            float t = Time.time * swaySpeed + _phaseOffset;
            float roll = Mathf.Sin(t) * swayAmplitudeDeg;
            float pitch = Mathf.Cos(t * 0.73f) * (swayAmplitudeDeg * 0.5f);
            lampPivot.localRotation = _baseLocalRot * Quaternion.Euler(pitch, 0f, roll);
        }
    }
}
