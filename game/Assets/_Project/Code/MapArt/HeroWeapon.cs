using System.Collections.Generic;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The weapon in the hand of a hero: always the one of the simulation (Kit.Weapon), also after a card changes it. Looks only.
    /// The weapon follows the fist, as in its clips; the bow and the crossbow turn a little in it to shoot exactly where the player aims. The disc leaves
    /// the hand while it is out, the bow shows its arrow and its string while it is drawn, the crossbow shows the bolts that are left.
    /// </summary>
    [DefaultExecutionOrder(50)] // after HeroMotion: the arm is in its final pose
    public sealed class HeroWeapon : MonoBehaviour
    {
        // Tilt in the hand when the weapon follows the fist, measured on the hero by docs/art/armes/blender/controle_armes.py
        // (degrees around X then Y there; X then Z here). The blades have theirs in the model.
        static readonly Quaternion BowTilt = Tilt(-30f, 30f), DiscTilt = Tilt(10f, -30f);
        const float AimTime = 0.05f, AimMost = 30f, Pull = 0.43f, Nocked = 0.02f; // Pull: as in the clip of the bow (distance_clips.py)
        /// <summary>Where a closed left hand holds something, in the frame of its bone.</summary>
        public static readonly Vector3 LeftGrip = new Vector3(0.028f, 0.0935f, -0.0226f);
        static readonly Vector3 StringHold = new Vector3(0.225f, -0.02f, 0f); // the string at rest, in the frame of the bow
        static readonly HeroWeapon[] Worn = new HeroWeapon[4];

        readonly Dictionary<string, GameObject> _models = new Dictionary<string, GameObject>();
        PlayerAgent _agent;
        HeroMotion _motion;
        Transform _hand, _arrow, _arrowLine, _armL, _foreL, _handL;
        GameObject _shown;
        readonly Transform[] _bolts = new Transform[3], _boltLines = new Transform[3]; // with their outlines
        Mesh _string;
        Vector3[] _rest, _drawn;
        int _id;
        float _aim, _pull;

        /// <summary>The name of the model shown (see WeaponModels), null before the first frame.</summary>
        public string Model { get; private set; }
        /// <summary>False while the disc is out of the hand.</summary>
        public bool InHand => _shown != null && _shown.activeSelf;

        /// <summary>Does this player carry a modelled weapon? If not, the placeholder view draws a simple shape.</summary>
        public static bool Carries(int id) => id >= 0 && id < Worn.Length && Worn[id] != null;

        /// <summary>The turn of a weapon in the fist when it does not aim (read by ProjectSetupHero to know where the left hand holds it).</summary>
        public static Quaternion HeldTurn(string model) => model == WeaponModels.Bow ? BowTilt : model == WeaponModels.Disc ? DiscTilt : Quaternion.identity;

        /// <summary>Where the model sits in the frame of the fist, in metres: the hand holds the spear behind its middle (melee-temps.md).</summary>
        public static Vector3 HeldAt(string model) => model == WeaponModels.Spear ? Tilt(-30f, 10f) * Vector3.up * 0.72f : Vector3.zero;

        static Quaternion Tilt(float x, float y) => Quaternion.AngleAxis(y, Vector3.forward) * Quaternion.AngleAxis(x, Vector3.right);

        internal void Init(PlayerAgent agent, int id, Transform hand)
        {
            _agent = agent;
            _id = id;
            _hand = hand;
            _motion = GetComponent<HeroMotion>();
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (t.name == "UpperArm.L") _armL = t;
                else if (t.name == "LowerArm.L") _foreL = t;
                else if (t.name == "Hand.L") _handL = t;
            }
            Worn[id] = this;
            Refresh();
        }

        void OnDestroy()
        {
            if (_id < Worn.Length && Worn[_id] == this) Worn[_id] = null;
            if (_string != null) Destroy(_string);
        }

        void LateUpdate() => Refresh();

        void Refresh()
        {
            var sim = _agent != null ? _agent.Simulation : null;
            var weapon = sim != null && sim.Kit != null ? sim.Kit.Weapon : null;
            string model = WeaponModels.NameOf(weapon);
            if (model != Model) Take(model);
            if (_shown == null || sim == null) return;

            bool alive = sim.State == PlayerLifeState.Alive;
            if (Model == WeaponModels.Disc)
            {
                var host = GameplayWorldHost.Instance;
                bool here = host == null || host.World == null || host.World.DiscOf(sim.Id) == null;
                if (_shown.activeSelf != here) _shown.SetActive(here);
            }

            bool aims = Model == WeaponModels.Bow || Model == WeaponModels.Crossbow;
            bool aimed = aims && alive && sim.Action != PlayerAction.Dash && !_motion.Reloading && !_motion.Busy && sim.IsStriking;
            _aim = Mathf.MoveTowards(_aim, aimed ? 1f : 0f, Time.deltaTime / AimTime);
            var held = _hand.rotation * HeldTurn(Model);
            if (Model == WeaponModels.Light) held *= Quaternion.AngleAxis(_motion.BladeRoll, Vector3.up); // the blade of the model points up
            if (_aim > 0f)
            {
                // sideways only: the clip lifts and lowers the nose
                float off = Vector3.SignedAngle(Flat(held * WeaponModels.Front), _agent.transform.forward, Vector3.up);
                held = Quaternion.AngleAxis(Mathf.Clamp(off, -AimMost, AimMost) * Mathf.SmoothStep(0f, 1f, _aim), Vector3.up) * held;
            }
            _shown.transform.rotation = held;

            if (Model == WeaponModels.Bow) Draw(sim, weapon);
            if (Model == WeaponModels.Crossbow)
                for (int i = 0; i < _bolts.Length; i++)
                    if (_bolts[i] != null) Show(_bolts[i], _boltLines[i], sim.Ammo < 0 || i < sim.Ammo || _motion.BoltsIn);
            // both hands on the weapon: the left one goes where the clip holds it, whatever the back and the arms have done since
            float cord = Model == WeaponModels.Bow ? _motion.FreeHandOnString : 0f, held2 = HeroStance.BothHands(Model) && alive ? _motion.LeftHand(out _at, out _turn) * (1f - cord) : 0f;
            Held = Mathf.Max(held2, cord);
            if (held2 > 0f) Reach(_shown.transform.TransformPoint(_at), _shown.transform.rotation * _turn, held2);
            if (cord > 0f) Reach(_shown.transform.TransformPoint(StringHold - WeaponModels.Front * (Mathf.Max(0f, _pull) * Pull)) - _handL.rotation * LeftGrip, _handL.rotation, cord);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        Vector3 _at;
        Quaternion _turn;
        /// <summary>How much the left hand belongs on the weapon now (0-1).</summary>
        public float Held { get; private set; }

        /// <summary>Brings the left hand to a place, elbow on the side where the animation has it.</summary>
        void Reach(Vector3 point, Quaternion turn, float weight)
        {
            if (_armL == null || _foreL == null || _handL == null) return;
            turn = Quaternion.Slerp(_handL.rotation, turn, weight);
            HeroPose.Bend(_armL, _foreL, _handL, Vector3.Lerp(_handL.position, point, weight));
            _handL.rotation = turn;
        }

        void Take(string model)
        {
            Model = model;
            if (_shown != null) _shown.SetActive(false);
            if (!_models.TryGetValue(model, out _shown) || _shown == null)
            {
                _shown = _models[model] = WeaponModels.Create(model, _id, _hand);
                if (_shown == null) return;
                _shown.transform.position = _hand.position + _hand.rotation * HeldAt(model);
                if (model == WeaponModels.Bow) TakeBow();
                if (model == WeaponModels.Crossbow) for (int i = 0; i < _bolts.Length; i++) { _bolts[i] = Part(WeaponModels.Bolt + i); _boltLines[i] = LineOf(_bolts[i]); }
            }
            _shown.SetActive(true);
        }

        Transform Part(string part)
        {
            foreach (var t in _shown.GetComponentsInChildren<Transform>(true)) if (t.name == part) return t;
            return null;
        }

        static Transform LineOf(Transform part) => part != null && part.parent != null ? part.parent.Find(part.name + WeaponModels.OutlineSuffix) : null;

        static void Show(Transform part, Transform line, bool on)
        {
            if (part.gameObject.activeSelf != on) part.gameObject.SetActive(on);
            if (line != null && line.gameObject.activeSelf != on) line.gameObject.SetActive(on);
        }

        void TakeBow()
        {
            _arrow = Part(WeaponModels.Arrow);
            _arrowLine = LineOf(_arrow);
            var cord = Part(WeaponModels.BowString);
            if (cord == null) return;
            _string = cord.GetComponent<MeshFilter>().mesh; // its own copy: it bends
            _string.MarkDynamic();
            _rest = _string.vertices;
            _drawn = new Vector3[_rest.Length];
            _pull = -1f;
        }

        // The middle of the string and the arrow come back together; the shot lets both go.
        void Draw(PlayerSimulation sim, WeaponDefinition weapon)
        {
            bool nocked = sim.Action == PlayerAction.StrikeStartup;
            float pull = nocked && weapon != null ? Mathf.Lerp(Nocked, 1f, sim.BowCharge / Mathf.Max(0.01f, weapon.chargeSeconds)) : 0f;
            if (_arrow != null)
            {
                Show(_arrow, _arrowLine, nocked);
                _arrow.localPosition = -WeaponModels.Front * (pull * Pull);
                if (_arrowLine != null) _arrowLine.localPosition = _arrow.localPosition;
            }
            if (_string == null || Mathf.Approximately(pull, _pull)) return;
            _pull = pull;
            for (int i = 0; i < _rest.Length; i++)
                _drawn[i] = Mathf.Abs(_rest[i].y) < 0.1f ? _rest[i] - WeaponModels.Front * (pull * Pull) : _rest[i];
            _string.vertices = _drawn;
            _string.RecalculateBounds();
        }
    }
}
