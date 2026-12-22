using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.Player;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Layer 3 Caldera Lava Moat safe bounce-back trigger.
    /// Deals minor heat damage (if not dashing/invulnerable) and teleports/bounces
    /// the player cleanly back onto safe basalt footing with 0 ore loss.
    /// </summary>
    public class LavaMoatTrigger : MonoBehaviour
    {
        [SerializeField] private Vector3 safeReturnPosition = new Vector3(68f, -55.8f, -23f);
        [SerializeField] private float heatDamage = 15f;

        private float _cooldown;

        public void Configure(Vector3 returnPos, float damage = 15f)
        {
            safeReturnPosition = returnPos;
            heatDamage = damage;
        }

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_cooldown > 0f || other == null || !other.CompareTag("Player")) return;

            var fps = other.GetComponentInParent<PlayerFPSController>() ?? PlayerFPSController.Instance;
            if (fps == null) return;

            _cooldown = 0.75f;
            ProceduralAudioManager.Instance?.PlaySplash(transform.position);
            if (!fps.IsInvulnerable && heatDamage > 0f)
                GameManager.Instance?.DamagePlayer(heatDamage, "Caldera Lava Moat");

            fps.TeleportTo(safeReturnPosition);
            fps.TriggerCameraShake(0.14f, 0.20f);
            GameManager.Instance?.RaiseStatusAlert("Scorched by Lava Moat! Bounced safely to Caldera Ring (0 Ores Lost).");
        }
    }
}
