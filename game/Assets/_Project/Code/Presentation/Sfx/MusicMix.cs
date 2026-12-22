using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Volumes of the two themes, without any AudioSource: a crossfade between the menu and the fight, a softer fight theme on the
    /// choice screens, in the countdown and in pause, and a short dip under a big blow. Pure, so it is tested without sound.
    /// </summary>
    public sealed class MusicMix
    {
        public const float FadeTime = 1.5f, Quiet = 0.6f, Dip = 0.6f, DipHold = 0.15f, DipBack = 0.6f;
        const float DipIn = 0.03f;

        float _fight, _level = 1f, _dip = 1f, _hold;
        bool _started;

        public float Menu { get; private set; }
        public float Fight { get; private set; }

        public void Blow() => _hold = DipHold;

        public void Step(float dt, bool fight, bool quiet)
        {
            float side = fight ? 1f : 0f;
            _fight = _started ? Mathf.MoveTowards(_fight, side, dt / FadeTime) : side; // the first theme does not fade from the other one
            _started = true;
            _level = Mathf.MoveTowards(_level, quiet ? Quiet : 1f, dt / FadeTime);
            _dip = _hold > 0f ? Mathf.MoveTowards(_dip, Dip, dt * (1f - Dip) / DipIn) : Mathf.MoveTowards(_dip, 1f, dt * (1f - Dip) / DipBack);
            _hold -= dt;
            // equal power: no hole in the middle of the fade
            Menu = Mathf.Cos(_fight * Mathf.PI * 0.5f) * _level * _dip;
            Fight = Mathf.Sin(_fight * Mathf.PI * 0.5f) * _level * _dip;
            if (Menu < 0.001f) Menu = 0f;
        }
    }
}
