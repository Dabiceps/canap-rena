using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Owns the game feel pieces (shake, see-through blocks) and turns a Hit into a local hit-stop of the two players
    /// involved. Created by the <see cref="PresentationDirector"/>. Presentation only: no timeScale, no simulation access.
    /// </summary>
    public sealed class FeelController : MonoBehaviour
    {
        FeelTuning _tuning;
        CameraShaker _shaker;
        CameraOrbit _orbit;
        OcclusionFader _fader;

        public OcclusionFader Fader => _fader;

        void Awake()
        {
            _tuning = FeelTuning.Load();
            _orbit = gameObject.AddComponent<CameraOrbit>(); // before the shaker (order 0 vs 10000); fed by RoundEventBus
            _shaker = gameObject.AddComponent<CameraShaker>();
            _fader = gameObject.AddComponent<OcclusionFader>();
            gameObject.AddComponent<RoundEndSlowMo>();
        }

        /// <summary>An elimination: the strongest shake there is (0.12 m), once.</summary>
        public void OnElimination() => _shaker.Add(_tuning.shakeCapDamage);

        /// <summary>Hit: <paramref name="damage"/> dealt by <paramref name="attacker"/> to <paramref name="target"/> (either may be null).</summary>
        public void OnHit(float damage, PlayerAgent attacker, PlayerAgent target)
        {
            // The target really waits in the simulation (PlayerTuning.hitStop*); the attacker only freezes on screen.
            float d = HitStopMath.Duration(damage, _tuning);
            if (d > 0f && attacker != null && attacker != target) attacker.FreezeVisual(d, _tuning.hitStopMax, _tuning.hitStopCatchUp);
            _shaker.Add(damage);
            if (attacker != null && target != null && attacker != target) _shaker.Push(target.transform.position - attacker.transform.position, 0.10f);
        }

        /// <summary>The strong moment of a spell (wall landing, ice bursting...): a short shove along <paramref name="way"/>, 0.06 m at most, and a light shake. <paramref name="force"/> 0-1.</summary>
        public void OnSpell(Vector3 way, float force)
        {
            force = Mathf.Clamp01(force);
            _shaker.Push(way, 0.06f * force);
            _shaker.Add(Mathf.Lerp(_tuning.shakeMinDamage, _tuning.shakeCapDamage * 0.5f, force));
        }

        /// <summary>A parry: the camera leans 0.04 m toward the attacker.</summary>
        public void OnParry(PlayerAgent parrier, PlayerAgent attacker)
        {
            if (parrier != null && attacker != null) _shaker.Push(attacker.transform.position - parrier.transform.position, 0.04f);
        }
    }
}
