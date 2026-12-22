using System.Collections.Generic;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The weapon in the hand of a hero: always the one of the simulation (Kit.Weapon), also after a card changes it. Looks only.
    /// The bow and the crossbow point where the player aims, standing or shooting; the other weapons follow the fist. The disc leaves
    /// the hand while it is out, the bow shows its arrow and its string while it is drawn, the crossbow shows the bolts that are left.
    /// </summary>
    [DefaultExecutionOrder(50)] // after HeroMotion: the arm is in its final pose
    public sealed class HeroWeapon : MonoBehaviour
    {
        // Tilt in the hand when the weapon follows the fist, measured on the hero by docs/art/armes/blender/controle_armes.py
        // (degrees around X then Y there; X then Z here). The blades have theirs in the model.
        static readonly Quaternion BowTilt = Tilt(-30f, 30f), DiscTilt = Tilt(10f, -30f);
        const float AimTime = 0.08f, Pull = 0.35f, Nocked = 0.02f; // Pull: as in the clip of the bow (gestes.py)
        // Where a closed left hand holds something (its own frame), and what it holds: the string, the stock of the crossbow (frame of the weapon)
        static readonly Vector3 LeftGrip = new Vector3(0.028f, 0.0935f, -0.0226f), StringHold = new Vector3(0.225f, -0.02f, 0f), StockHold = new Vector3(-0.17f, 0.09f, 0f);
        static readonly HeroWeapon[] Worn = new HeroWeapon[4];

        readonly Dictionary<string, GameObject> _models = new Dictionary<string, GameObject>();
        PlayerAgent _agent;
        HeroMotion _motion;
        Transform _hand, _arrow, _armL, _foreL, _handL;
        GameObject _shown;
        readonly Transform[] _bolts = new Transform[3];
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
            bool aimed = aims && alive && sim.Action != PlayerAction.Dash && !_motion.Reloading && (sim.IsStriking || _motion.RunWeight < 0.5f);
            _aim = Mathf.MoveTowards(_aim, aimed ? 1f : 0f, Time.deltaTime / AimTime);
            var held = _hand.rotation * (Model == WeaponModels.Bow ? BowTilt : Model == WeaponModels.Disc ? DiscTilt : Quaternion.identity);
            // Front (-X) to the aim, the grip upright
            var level = _aim > 0f ? Quaternion.LookRotation(Vector3.Cross(-_agent.transform.forward, Vector3.up), Vector3.up) : held;
            if (Model == WeaponModels.Crossbow && _motion.Recoil > 0f) level = Quaternion.AngleAxis(-_motion.Recoil, _agent.transform.right) * level;
            _shown.transform.rotation = Quaternion.Slerp(held, level, Mathf.SmoothStep(0f, 1f, _aim));

            if (Model == WeaponModels.Bow) Draw(sim, weapon);
            if (Model == WeaponModels.Crossbow)
                for (int i = 0; i < _bolts.Length; i++)
                    if (_bolts[i] != null) Show(_bolts[i], sim.Ammo < 0 || i < sim.Ammo);
            if (aims && _motion.FreeHandOnWeapon > 0f)
                Reach(_shown.transform.TransformPoint(Model == WeaponModels.Bow ? StringHold - WeaponModels.Front * (Mathf.Max(0f, _pull) * Pull) : StockHold), _motion.FreeHandOnWeapon);
        }

        /// <summary>Brings the closed left hand to a point, elbow on the side where the animation has it. The hand keeps its direction.</summary>
        void Reach(Vector3 point, float weight)
        {
            if (_armL == null || _foreL == null || _handL == null) return;
            var turn = _handL.rotation;
            Vector3 a = _armL.position, b = _foreL.position, c = _handL.position, to = Vector3.Lerp(c, point - turn * LeftGrip, weight) - a;
            float up = (b - a).magnitude, fore = (c - b).magnitude, d = Mathf.Clamp(to.magnitude, Mathf.Abs(up - fore) + 0.01f, up + fore - 0.002f);
            if (to.sqrMagnitude < 1e-6f) return;
            to.Normalize();
            var side = Vector3.ProjectOnPlane(b - a, to);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.ProjectOnPlane(Vector3.down, to).normalized;
            float x = (up * up - fore * fore + d * d) / (2f * d);
            var elbow = a + to * x + side * Mathf.Sqrt(Mathf.Max(0f, up * up - x * x));
            _armL.rotation = Quaternion.FromToRotation(b - a, elbow - a) * _armL.rotation;
            _foreL.rotation = Quaternion.FromToRotation(_handL.position - _foreL.position, a + to * d - _foreL.position) * _foreL.rotation;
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
                if (model == WeaponModels.Bow) TakeBow();
                if (model == WeaponModels.Crossbow) for (int i = 0; i < _bolts.Length; i++) _bolts[i] = Part(WeaponModels.Bolt + i);
            }
            _shown.SetActive(true);
        }

        Transform Part(string part)
        {
            foreach (var t in _shown.GetComponentsInChildren<Transform>(true)) if (t.name == part) return t;
            return null;
        }

        static void Show(Transform part, bool on)
        {
            if (part.gameObject.activeSelf != on) part.gameObject.SetActive(on);
            var line = part.parent != null ? part.parent.Find(part.name + WeaponModels.OutlineSuffix) : null;
            if (line != null && line.gameObject.activeSelf != on) line.gameObject.SetActive(on);
        }

        void TakeBow()
        {
            _arrow = Part(WeaponModels.Arrow);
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
                Show(_arrow, nocked);
                _arrow.localPosition = -WeaponModels.Front * (pull * Pull);
                var line = _arrow.parent.Find(_arrow.name + WeaponModels.OutlineSuffix);
                if (line != null) line.localPosition = _arrow.localPosition;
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
