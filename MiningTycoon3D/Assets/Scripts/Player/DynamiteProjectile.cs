using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.World;
using UnityEngine;

namespace DeepCore.Player
{
    /// <summary>
    /// Arc-thrown AoE Dynamite with glowing fuse ring, 2s/1.2s fuse timer,
    /// explosion VFX, AoE ore mining, and Scene 3 CrackedWall breach.
    /// </summary>
    public class DynamiteProjectile : MonoBehaviour
    {
        private Vector3 _velocity;
        private float _fuseRemaining;
        private float _blastRadius;
        private int _effectivePower;
        private bool _landed;
        private bool _detonated;
        private Transform _visualWrapper;
        private GameObject _fuseRing;
        private Material _particleMat;
        private PlayerFPSController _playerCam;

        public void Launch(
            Vector3 initialVelocity,
            float fuseSeconds,
            float blastRadius,
            int effectivePower,
            Material particleMaterial,
            Material fuseRingMaterial,
            PlayerFPSController playerController)
        {
            _velocity = initialVelocity;
            _fuseRemaining = fuseSeconds;
            _blastRadius = blastRadius;
            _effectivePower = effectivePower;
            _particleMat = particleMaterial;
            _playerCam = playerController;

            if (transform.childCount > 0)
                _visualWrapper = transform.GetChild(0);

            CreateFuseRing(fuseRingMaterial);
            ProceduralAudioManager.Instance?.PlayDynamiteFuse(transform.position);
            StartCoroutine(FuseRoutine());
        }

        private void Update()
        {
            if (_detonated || _landed) return;

            float dt = Time.deltaTime;
            _velocity += Vector3.up * (-18f * dt);
            Vector3 step = _velocity * dt;

            if (Physics.SphereCast(transform.position, 0.16f, step.normalized, out RaycastHit hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                transform.position = hit.point + hit.normal * 0.16f;
                _landed = true;
                if (_fuseRing != null)
                {
                    _fuseRing.SetActive(true);
                    _fuseRing.transform.position = hit.point + Vector3.up * 0.05f;
                }
            }
            else
            {
                transform.position += step;
                if (_visualWrapper != null)
                    _visualWrapper.Rotate(Vector3.right, 360f * dt, Space.Self);
            }
        }

        private IEnumerator FuseRoutine()
        {
            float total = Mathf.Max(0.2f, _fuseRemaining);
            while (_fuseRemaining > 0f)
            {
                _fuseRemaining -= Time.deltaTime;
                float ratio = 1f - Mathf.Clamp01(_fuseRemaining / total);
                if (_fuseRing != null)
                {
                    float pulse = 1f + Mathf.Sin(ratio * Mathf.PI * 10f) * 0.08f;
                    _fuseRing.transform.localScale = new Vector3(_blastRadius * 2f * pulse, 0.04f, _blastRadius * 2f * pulse);
                }
                yield return null;
            }
            Detonate();
        }

        private void Detonate()
        {
            if (_detonated) return;
            _detonated = true;

            ProceduralAudioManager.Instance?.PlayDynamiteBoom(transform.position);
            _playerCam?.TriggerCameraShake(0.22f, 0.25f);
            SpawnExplosionVfx();

            Collider[] hits = Physics.OverlapSphere(transform.position, _blastRadius);
            foreach (var col in hits)
            {
                if (col == null) continue;

                var wall = col.GetComponentInParent<CrackedWall>();
                if (wall != null)
                {
                    wall.Breach();
                    continue;
                }

                var rock = col.GetComponentInParent<BreakableRockBlock>();
                if (rock != null && !rock.IsBroken)
                {
                    rock.ApplyDamage(_effectivePower, rock.transform.position, fromExplosion: true);
                    continue;
                }

                var monster = col.GetComponentInParent<CaveMonsterAI>();
                if (monster != null && !monster.IsDefeated)
                {
                    Vector3 dir = monster.transform.position - transform.position;
                    monster.TakeDamage(_effectivePower * 2.2f, dir, 6.5f, fromExplosion: true);
                    continue;
                }

                var node = col.GetComponentInParent<OreNode>();
                if (node != null && !node.IsDepleted)
                {
                    if (_effectivePower >= node.RequiredPower)
                        node.ApplyDamage(node.MaxHP + 10f, node.transform.position, fromExplosion: true);
                    else
                        GameManager.Instance?.RaiseStatusAlert($"Explosion too weak for {node.Type} ({node.GetLockReason()})");
                }
            }

            Destroy(gameObject);
        }

        private void CreateFuseRing(Material fuseMat)
        {
            _fuseRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _fuseRing.name = "FuseWarningRing";
            Destroy(_fuseRing.GetComponent<Collider>());
            _fuseRing.transform.SetParent(transform);
            _fuseRing.transform.localPosition = Vector3.zero;
            _fuseRing.transform.localScale = new Vector3(_blastRadius * 2f, 0.03f, _blastRadius * 2f);

            var r = _fuseRing.GetComponent<Renderer>();
            if (fuseMat != null)
                r.sharedMaterial = fuseMat;
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null)
                    r.sharedMaterial = new Material(shader) { color = Palette.WithAlpha(Palette.Magma, 0.45f) };
            }
            _fuseRing.SetActive(false);
        }

        private void SpawnExplosionVfx()
        {
            var go = new GameObject("DynamiteBlastVFX");
            go.transform.position = transform.position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.5f;
            main.startLifetime = 0.55f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startColor = Palette.Magma;
            main.loop = false;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (_particleMat != null)
                pr.sharedMaterial = _particleMat;
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader != null)
                    pr.sharedMaterial = new Material(shader) { color = Palette.PureWhite };
            }

            ps.Emit(30);
            Destroy(go, 1.5f);
        }
    }
}
