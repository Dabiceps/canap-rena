using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// What a weapon leaves in the air: the edge of a sword or the point of a spear while the blow deals damage (never from the press), and
    /// the wake of an arrow, a bolt or a disc. The blade is read on the model in the hand, after the animation. Fixed buffers.
    /// </summary>
    public sealed class WeaponTrails
    {
        const int Players = 4, Samples = 32, Shots = 24, ShotSamples = 24, Smooth = 4;
        /// <summary>The gesture goes on a little after the damage: the trail follows it that long (s).</summary>
        public const float Follow = 0.05f;

        struct Sample { public Vector3 Tip, Base; public float Time; }

        sealed class Blade
        {
            public PlayerAgent Agent;
            public HeroWeapon Weapon;
            public Transform Model;
            public string Name;
            public Vector3 Tip, Base;
            public bool Thrust, Usable;
            public readonly Sample[] Ring = new Sample[Samples];
            public int Count, Strike = -1;
            public float ActiveUntil = -1f, Life, Width, Alpha, Seed;
            public Vector3 Previous, Velocity;
            public bool HasPrevious;
            public Vector3 Color, Hot;
        }

        sealed class Shot
        {
            public int Id = -1;
            public bool Disc, Seen, Used;
            public readonly Sample[] Ring = new Sample[ShotSamples];
            public int Count;
            public float Seed, Width, Life;
        }

        static readonly Vector3 Steel = FxPool.Linear(new Color32(0xAF, 0xBE, 0xE6, 0xFF), 0.95f), SteelHot = FxPool.Linear(new Color32(0xF6, 0xF1, 0xE4, 0xFF), 1.25f);
        static readonly Vector3 Feather = FxPool.Linear(new Color32(0xC9, 0xD2, 0xEE, 0xFF), 0.9f), Gold = FxPool.Linear(new Color32(0xE8, 0xC8, 0x8A, 0xFF), 1f);

        readonly Blade[] _blades = new Blade[Players];
        readonly Shot[] _shots = new Shot[Shots];
        float _time;

        public WeaponTrails()
        {
            for (int i = 0; i < Players; i++) _blades[i] = new Blade();
            for (int i = 0; i < Shots; i++) _shots[i] = new Shot();
        }

        /// <summary>Samples now drawn for this player (0 = no trail). For the tests.</summary>
        public int Length(int player) => player >= 0 && player < Players ? _blades[player].Count : 0;
        public int ShotsFollowed { get { int n = 0; foreach (var s in _shots) if (s.Used) n++; return n; } }

        /// <summary>The point of the weapon in the hand and its speed. False = nothing in the hand.</summary>
        public bool TryPoint(int player, out Vector3 tip, out Vector3 middle, out Vector3 velocity)
        {
            tip = middle = velocity = default;
            if (player < 0 || player >= Players) return false;
            var b = _blades[player];
            if (b.Model == null || !b.HasPrevious) return false;
            tip = b.Previous;
            middle = b.Model.TransformPoint(Vector3.Lerp(b.Base, b.Tip, 0.45f));
            velocity = b.Velocity;
            return true;
        }

        /// <summary>Was this projectile an arrow or a bolt?</summary>
        public bool IsShot(int id)
        {
            for (int i = 0; i < Shots; i++) if (_shots[i].Used && !_shots[i].Disc && _shots[i].Id == id) return true;
            return false;
        }

        public void Clear()
        {
            foreach (var b in _blades) { b.Count = 0; b.ActiveUntil = -1f; b.HasPrevious = false; }
            foreach (var s in _shots) { s.Used = false; s.Id = -1; s.Count = 0; }
        }

        public void Tick(Dictionary<int, PlayerAgent> agents, GameplayWorld world, float dt, float seed)
        {
            _time += dt;
            for (int i = 0; i < Players; i++)
            {
                agents.TryGetValue(i, out var agent);
                FollowBlade(_blades[i], agent, dt, seed + i * 0.21f);
            }
            for (int i = 0; i < Shots; i++) _shots[i].Seen = false;
            if (world != null)
            {
                var list = world.Projectiles;
                for (int i = 0; i < list.Count; i++)
                {
                    var p = list[i];
                    if (!p.Alive || p.Carrier != Carrier.Strike) continue; // the spells have their own effects
                    var owner = world.GetPlayer(p.OwnerId);
                    var weapon = owner != null && owner.Kit != null ? owner.Kit.Weapon : null;
                    if (weapon == null || weapon.kind != WeaponKind.Bow && weapon.kind != WeaponKind.Crossbow) continue;
                    bool bow = weapon.kind == WeaponKind.Bow;
                    FollowShot(p.Id, false, p.Position + Vector3.up * 0.8f, bow ? 0.095f : 0.12f, bow ? 0.14f : 0.11f);
                }
                var discs = world.Discs;
                for (int i = 0; i < discs.Count; i++)
                    if (discs[i].Phase != DiscPhase.Planted) FollowShot(discs[i].Id, true, discs[i].Position + Vector3.up * 0.8f, 0.28f, 0.26f);
            }
            for (int i = 0; i < Shots; i++)
            {
                var s = _shots[i];
                if (!s.Used) continue;
                Forget(s.Ring, ref s.Count, _time - s.Life);
                if (!s.Seen && s.Count == 0) { s.Used = false; s.Id = -1; }
            }
        }

        void FollowBlade(Blade b, PlayerAgent agent, float dt, float seed)
        {
            if (b.Agent != agent) { b.Agent = agent; b.Weapon = null; b.Model = null; b.Name = null; b.Count = 0; b.HasPrevious = false; }
            var sim = agent != null ? agent.Simulation : null;
            if (sim == null) { b.Count = 0; return; }
            if (b.Weapon == null) b.Weapon = agent.GetComponentInChildren<HeroWeapon>();
            if (b.Weapon != null && (b.Name != b.Weapon.Model || b.Model == null)) Measure(b);
            Forget(b.Ring, ref b.Count, _time - Mathf.Max(b.Life, 0.01f));
            if (b.Model == null || !b.Model.gameObject.activeInHierarchy) { b.HasPrevious = false; return; }

            Vector3 tip = b.Model.TransformPoint(b.Tip), low = b.Model.TransformPoint(b.Base);
            if (b.HasPrevious && dt > 0f) b.Velocity = Vector3.Lerp(b.Velocity, (tip - b.Previous) / dt, 0.6f);
            bool wasThere = b.HasPrevious;
            b.Previous = tip;
            b.HasPrevious = true;
            if (!b.Usable || sim.State != PlayerLifeState.Alive) return;

            if (sim.Action == PlayerAction.StrikeActive)
            {
                if (b.Strike != sim.CurrentStrikeId) { b.Strike = sim.CurrentStrikeId; b.Count = 0; b.Seed = seed; Tint(b, sim); }
                b.ActiveUntil = _time + Follow;
            }
            else if (sim.Action != PlayerAction.StrikeRecovery) b.ActiveUntil = -1f; // a dash or a parry cuts it
            if (_time > b.ActiveUntil || !wasThere) return;
            Push(b.Ring, ref b.Count, new Sample { Tip = tip, Base = low, Time = _time });
        }

        /// <summary>Steel by default; the element of the strike when it has one.</summary>
        static void Tint(Blade b, PlayerSimulation sim)
        {
            b.Color = Steel; b.Hot = SteelHot;
            var cards = sim.Kit != null ? sim.Kit.Loadout(Carrier.Strike) : null;
            if (cards == null) return;
            const AugTag elements = AugTag.FIRE | AugTag.FROST | AugTag.SHOCK | AugTag.WATER | AugTag.STONE | AugTag.WIND | AugTag.SHADOW;
            var list = cards.Instances;
            for (int i = 0; i < list.Count; i++)
            {
                var card = list[i].Definition;
                if (card == null || (card.tags & elements) == 0) continue;
                var c = FxPool.Linear(PlaceholderView.Element(card.tags), 1.1f);
                b.Color = Vector3.Lerp(c, Steel, 0.2f);
                b.Hot = Vector3.Lerp(c * 1.3f, SteelHot, 0.45f);
                return;
            }
        }

        /// <summary>Where the edge starts and ends on this model: the grip is the origin, the blade goes up (+Y), the edge is on the front.</summary>
        static void Measure(Blade b)
        {
            b.Name = b.Weapon.Model;
            b.Model = null; b.Usable = false; b.Count = 0; b.HasPrevious = false;
            foreach (var t in b.Weapon.GetComponentsInChildren<Transform>(true)) if (t.name == b.Name) { b.Model = t; break; }
            if (b.Model == null) return;
            float top = float.MinValue;
            Vector3 tip = Vector3.up;
            foreach (var f in b.Model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || !f.sharedMesh.isReadable || f.name.EndsWith(WeaponModels.OutlineSuffix)) continue;
                var to = b.Model.worldToLocalMatrix * f.transform.localToWorldMatrix;
                foreach (var v in f.sharedMesh.vertices) // once per weapon taken in hand
                {
                    var p = to.MultiplyPoint3x4(v);
                    if (p.y > top) { top = p.y; tip = p; }
                }
            }
            if (top <= 0f) return;
            b.Tip = tip;
            b.Usable = true;
            switch (b.Name)
            {
                case WeaponModels.Light: b.Base = tip * 0.38f; b.Thrust = false; b.Life = 0.13f; b.Alpha = 0.85f; break;
                case WeaponModels.Heavy: b.Base = tip * 0.40f; b.Thrust = false; b.Life = 0.17f; b.Alpha = 0.95f; break;
                case WeaponModels.Dagger: b.Base = tip * 0.4f; b.Thrust = true; b.Life = 0.08f; b.Width = 0.085f; b.Alpha = 0.9f; break;
                case WeaponModels.Spear: b.Base = tip * 0.8f; b.Thrust = true; b.Life = 0.12f; b.Width = 0.12f; b.Alpha = 0.95f; break;
                default: b.Usable = false; break; // bow, crossbow, disc: the shot has the trail
            }
        }

        void FollowShot(int id, bool disc, Vector3 at, float width, float life)
        {
            Shot free = null, mine = null;
            for (int i = 0; i < Shots; i++)
            {
                var s = _shots[i];
                if (s.Used && s.Id == id && s.Disc == disc) { mine = s; break; }
                if (!s.Used && free == null) free = s;
            }
            if (mine == null)
            {
                if (free == null) return;
                mine = free;
                mine.Used = true; mine.Id = id; mine.Disc = disc; mine.Count = 0; mine.Seed = id * 0.37f % 1f;
            }
            mine.Seen = true; mine.Width = width; mine.Life = life;
            if (mine.Count > 0 && (mine.Ring[mine.Count - 1].Tip - at).sqrMagnitude > 9f) mine.Count = 0; // it was sent elsewhere
            Push(mine.Ring, ref mine.Count, new Sample { Tip = at, Base = at, Time = _time });
        }

        static void Push(Sample[] ring, ref int count, Sample s)
        {
            if (count > 0 && (ring[count - 1].Tip - s.Tip).sqrMagnitude < 1e-6f) { ring[count - 1].Time = s.Time; return; } // frozen or still
            if (count == ring.Length) { System.Array.Copy(ring, 1, ring, 0, count - 1); count--; }
            ring[count++] = s;
        }

        static void Forget(Sample[] ring, ref int count, float before)
        {
            int gone = 0;
            while (gone < count && ring[gone].Time < before) gone++;
            if (gone == 0) return;
            System.Array.Copy(ring, gone, ring, 0, count - gone);
            count -= gone;
        }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
            => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        public void Draw(FxBatch batch, Camera cam)
        {
            Vector3 eye = cam.transform.position, back = -cam.transform.forward;
            bool flat = cam.orthographic;
            for (int i = 0; i < Players; i++)
            {
                var b = _blades[i];
                if (b.Count < 2) continue;
                batch.Style(b.Thrust ? FxShape.Wake : FxShape.Blade, b.Seed, 0f, b.Alpha, 0.55f, 1f, b.Color, 0f, b.Hot, 0f);
                Ribbon(batch, b.Ring, b.Count, b.Life, b.Thrust ? b.Width : 0f, eye, back, flat, false);
            }
            for (int i = 0; i < Shots; i++)
            {
                var s = _shots[i];
                if (!s.Used || s.Count < 2) continue;
                batch.Style(FxShape.Wake, s.Seed, 0f, s.Disc ? 0.8f : 0.95f, 0.5f, 1f, Feather, 0f, s.Disc ? Gold : SteelHot, 0f);
                Ribbon(batch, s.Ring, s.Count, s.Life, s.Width, eye, back, flat, s.Disc);
            }
        }

        /// <summary>width 0 = between the base and the tip of the blade; else a band around the path, facing the camera (or lying flat).</summary>
        void Ribbon(FxBatch batch, Sample[] ring, int count, float life, float width, Vector3 eye, Vector3 back, bool ortho, bool flat)
        {
            Vector3 lastLow = default, lastTip = default;
            float lastU = 0f;
            for (int i = 0; i < count - 1; i++)
            {
                ref var a = ref ring[Mathf.Max(i - 1, 0)];
                ref var b = ref ring[i];
                ref var c = ref ring[i + 1];
                ref var d = ref ring[Mathf.Min(i + 2, count - 1)];
                for (int n = i == 0 ? 0 : 1; n <= Smooth; n++)
                {
                    float t = (float)n / Smooth;
                    var tip = Curve(a.Tip, b.Tip, c.Tip, d.Tip, t);
                    var low = Curve(a.Base, b.Base, c.Base, d.Base, t);
                    if (width > 0f)
                    {
                        var view = flat ? Vector3.up : ortho ? back : (eye - tip).normalized;
                        var side = Vector3.Cross(view, c.Tip - b.Tip).normalized * width;
                        low = tip - side; tip += side;
                    }
                    float u = Mathf.Clamp01(1f - (_time - Mathf.Lerp(b.Time, c.Time, t)) / life);
                    if (i > 0 || n > 0) batch.Quad(lastLow, low, tip, lastTip, lastU, u, width > 0f ? -1f : 0f, 1f);
                    lastLow = low; lastTip = tip; lastU = u;
                }
            }
        }
    }
}
