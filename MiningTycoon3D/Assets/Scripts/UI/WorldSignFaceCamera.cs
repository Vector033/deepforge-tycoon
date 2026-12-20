using DeepCore.Core;
using TMPro;
using UnityEngine;

namespace DeepCore.UI
{
    /// <summary>
    /// Attaches a dark pill backdrop + crisp outline to a world-space sign TMP_Text
    /// and faces the active camera horizontally each frame.
    /// </summary>
    public class WorldSignFaceCamera : MonoBehaviour
    {
        private Transform _cam;

        private void Awake()
        {
            var tmp = GetComponent<TMP_Text>();
            if (tmp != null)
            {
                OreCatalog.ApplyWorldOutline(tmp, 0.11f);
                WorldPillBackdrop.Attach(tmp, 0.55f, 0.25f, 2.2f);
            }
        }

        private void LateUpdate()
        {
            if (_cam == null && Camera.main != null)
                _cam = Camera.main.transform;
            if (_cam == null) return;

            Vector3 dir = transform.position - _cam.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
