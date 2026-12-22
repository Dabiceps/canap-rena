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
        }

        /// <summary>Hit: <paramref name="damage"/> dealt by <paramref name="attacker"/> to <paramref name="target"/> (either may be null).</summary>
        public void OnHit(float damage, PlayerAgent attacker, PlayerAgent target)
        {
            // The freeze itself is in the simulation now (PlayerTuning.hitStop*): both players really wait, the visual follows.
            _shaker.Add(damage);
        }
    }
}
