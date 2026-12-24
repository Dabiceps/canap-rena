using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>What a passive leaves on a body, and the element held by a weapon. Kept low and thin: the player, their colour and their ring stay readable.</summary>
    public sealed partial class MagicView
    {
        readonly bool[] _locked = new bool[8];
        readonly float[] _lockAge = new float[8];
        readonly Vector3[] _bodies = new Vector3[8];

        /// <summary>A family has just been laid on someone: a small sign at the chest.</summary>
        void Laid(in GameplayEvent e, AugTag family)
        {
            var feet = Feet(e.OtherId, e.Position); var p = Up(feet, 0.8f);
            if ((family & AugTag.FIRE) != 0) for (int i = 0; i < 5; i++) _motes.Emit(Mote.FireDrop, p + _motes.Around(0.4f) * 0.3f, Vector3.up * _motes.Rand(1f, 2.2f) + _motes.Around(0.2f), 0.13f, 0.32f, Ember, 1.8f);
            if ((family & AugTag.FROST) != 0) Chips(p, Vector3.zero, 6, 0.12f);
            if ((family & AugTag.SHOCK) != 0) Add(Fx.Spark, p, Vector3.zero, 0.18f, 0.7f);
            if ((family & AugTag.WATER) != 0) Drops(p, Vector3.zero, 8, 2f, feet.y);
            if ((family & AugTag.STONE) != 0) { Puffs(Up(feet, 0.15f), Vector3.zero, 4, 0.6f, 0.5f); Grit(Up(feet, 0.3f), Vector3.zero, 6, 2f, feet.y); }
            if ((family & AugTag.WIND) != 0) { Add(Fx.Gust, feet, Planar(e.Direction), 0.32f, 0.7f); Leaves(p, Planar(e.Direction) * 2f, 3); }
            if ((family & AugTag.SHADOW) != 0) InkBurst(p, Vector3.zero, 6, feet.y);
        }

        void Frozen(Vector3 position)
        {
            Chips(Up(position, 0.5f), Vector3.zero, 6, 0.12f);
        }

        /// <summary>In a block of ice: Glaçon, or frozen by someone.</summary>
        bool Iced(PlayerSimulation p, out float left)
        {
            for (int i = 0; i < _world.IceBlocks.Count; i++) if (_world.IceBlocks[i].OwnerId == p.Id) { left = _world.IceBlocks[i].Duration - _world.IceBlocks[i].Elapsed; return true; }
            left = p.Statuses.LockRemaining;
            return p.Statuses.IsLocked;
        }

        void DrawBodies()
        {
            var players = _world.Players; float between = Time.fixedDeltaTime > 0f ? _ahead / Time.fixedDeltaTime : 1f;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i]; int slot = p.Id & 7; bool alive = p.State == PlayerLifeState.Alive;
                var feet = Vector3.Lerp(p.PreviousPosition, p.Position, between);
                bool locked = Iced(p, out float iceLeft) && alive;
                if (_locked[slot] && !locked) { var at = alive ? feet : _bodies[slot]; ref var broken = ref Add(Fx.ShellBreak, at, Planar(_cam.transform.forward), 0.95f); broken.Subject = p.Id; broken.Extra = Bursting(at) ? 2.1f : 0f; Play(ref broken); /* at once: no image without ice */ Chips(Up(at, 0.9f), Vector3.zero, 7, 0.11f); }
                _lockAge[slot] = locked && _locked[slot] ? _lockAge[slot] + _dt : 0f;
                _locked[slot] = locked; _bodies[slot] = feet;
                if (!alive) { Edge(p, AugTag.None); continue; }
                if (locked) DrawShell(p, feet, iceLeft);
                var all = p.Statuses.All;
                for (int n = 0; n < all.Count; n++)
                {
                    var s = all[n];
                    if (s.IsLock) continue;
                    float seen = Mathf.Clamp01(s.Remaining * 4f);
                    if ((s.Tags & AugTag.FIRE) != 0) Burns(p, feet, seen);
                    else if ((s.Tags & AugTag.FROST) != 0) { if (!locked) Chilled(p, feet, seen, Mathf.Clamp(s.Stacks, 1, 3)); }
                    else if ((s.Tags & AugTag.SHOCK) != 0) Tingles(p, feet);
                    else if ((s.Tags & AugTag.WATER) != 0) Soaked(p, feet, seen);
                    else if ((s.Tags & AugTag.STONE) != 0) Weighted(p, feet, seen);
                    else if ((s.Tags & AugTag.WIND) != 0) Drifts(p, feet, seen);
                    else if ((s.Tags & AugTag.SHADOW) != 0) Haunted(p, feet, seen);
                }
                Edge(p, WeaponFamily(p));
            }
        }

        // The caster of the block opens it: its pieces go with the blast.
        bool Bursting(Vector3 at)
        {
            for (int i = 0; i < MaxFx; i++) if (_fx[i].On && _fx[i].Kind == Fx.IceBreak && _fx[i].T < 0.12f && _fx[i].Size > 1.4f && _fx[i].D == Vector3.zero && Planar2(_fx[i].P - at).sqrMagnitude < 0.3f) return true;
            return false;
        }

        void Burns(PlayerSimulation p, Vector3 feet, float seen)
        {
            var foot = Up(feet, Floor); float seed = p.Id * 13f, blink = 0.9f + 0.1f * Mathf.Sin(_time * 31f + seed);
            FireGlow(feet, 1.3f, 0.6f * seen * blink);
            var turn = Quaternion.Euler(0f, _time * 40f + seed * 9f, 0f); var s = new Vector3(0.70f, 0.70f, 0.70f);
            _pool.Draw(Look.FireWall, foot, turn, s, 4, new Vector4(2f, _time, 0.13f, seen), new Vector4(0.62f, 0.16f, 1.05f * seen, 7f), new Vector4(seed + Mathf.Floor(_time * 12f) * 0.21f, 1f, 0f));
            _pool.Draw(Look.FireWall, foot, turn, s, 7, new Vector4(2f, _time, 0.15f, seen), new Vector4(0.64f, 0.10f, 0.62f * seen, 9f), new Vector4(seed + 20f + Mathf.Floor(_time * 12f) * 0.21f, -1f, 0.55f));
            if (_motes.Rand() < _dt * 14f) _motes.Emit(Mote.FireDrop, Up(feet, _motes.Rand(0.3f, 1.3f)) + _motes.Around(0f) * 0.32f, Vector3.up * _motes.Rand(0.9f, 1.9f), 0.12f, 0.38f, Ember, 1.8f);
        }

        // One group of points for each mark: the count is read on the body.
        void Chilled(PlayerSimulation p, Vector3 feet, float seen, int marks)
        {
            _pool.Draw(Look.Ground, Up(feet, Floor), Quaternion.identity, Flat(1.3f), 1, new Vector4(0f, _time, 0.6f + 0.2f * marks, 0.7f * seen), new Vector4(0.55f, 0f, p.Id * 7f, 0f));
            Vector3 right = Planar(_cam.transform.right), front = -Planar(_cam.transform.forward); // as seen on screen: one on each side, one low in front
            for (int i = 0; i < marks; i++)
            {
                var foot = i == 0 ? Up(feet, 1.02f) + right * 0.22f : i == 1 ? Up(feet, 1.02f) - right * 0.22f : Up(feet, 0.42f) + front * 0.20f; var out_ = i == 0 ? right : i == 1 ? -right : front;
                Point(foot, foot + (out_ * 0.75f + Vector3.up * 0.62f) * 0.46f * seen, 0.22f, i, 0.95f, 0.2f, 5);
                Point(foot + front * 0.10f, foot + front * 0.16f + (out_ * 0.8f + Vector3.up * 0.4f) * 0.34f * seen, 0.18f, i + 1, 0.95f, 0.1f, 5);
            }
            if (_motes.Rand() < _dt * 5f) _motes.Emit(Mote.Dust, Up(feet, 1f) + _motes.Around(0.4f) * 0.3f, Vector3.down * 0.5f, 0.4f, 0.7f, Mist, 0f, 0f, 0f, -1000f, 1.4f);
        }

        // Turned the same way for the eye whoever is inside, but for a few degrees: its narrow face and its slanted top are drawn for this view.
        Quaternion BlockTurn(int id, Vector3 away) => Along(away) * Quaternion.Euler(0f, (id * 37 % 23) - 11f, 0f);

        /// <summary>A block of clear ice: it stands up at once, does not move, and shows its cracks just before it breaks.</summary>
        void DrawShell(PlayerSimulation p, Vector3 feet, float left)
        {
            float crack = 1f - Smooth(0.02f, 0.34f, left), age = _lockAge[p.Id & 7], rise = Smooth(-0.03f, 0.09f, age), settle = 1f + 0.07f * Mathf.Sin(Mathf.Clamp01((age - 0.05f) / 0.12f) * Mathf.PI);
            var turn = BlockTurn(p.Id, Planar(_cam.transform.forward)); var scale = new Vector3(0.86f + 0.14f * rise, rise * settle, 0.86f + 0.14f * rise);
            _pool.Draw(Look.Shade, Up(feet, Floor), turn, Flat(1.75f), 0, new Vector4(0.50f, 0.68f, 0.82f, 0.75f * rise), new Vector4(0f, 0f, 0f, 0.45f));
            _pool.Draw(Look.Block, Up(feet, 0.02f), turn, scale, 5, new Vector4(1f, crack, 0.35f * (1f - Smooth(0.04f, 0.16f, age)), 0f));
            for (int i = 0; i < 5; i++)
            {   // small crystals at its foot, on the side of the eye
                float a = -78f + 37f * i + 9f * Mathf.Sin(i * 2.7f + p.Id), pop = Smooth(0.03f + 0.012f * i, 0.11f + 0.012f * i, age), s = (0.30f + 0.16f * Mathf.Abs(Mathf.Sin(i * 1.9f + p.Id))) * pop;
                var d = turn * Quaternion.Euler(0f, 180f + a, 0f) * Vector3.forward; var foot = Up(feet, -0.03f) + d * 0.64f;
                Point(foot, foot + (Vector3.up + d * 0.55f) * s, 0.15f + 0.10f * s, i, 0.90f, 0.30f, 6);
            }
        }

        void Tingles(PlayerSimulation p, Vector3 feet)
        {
            float beat = Beat(16f);
            for (int i = 0; i < 2; i++)
            {
                float a = beat * 1.7f + i * 2.8f + p.Id, b = a + 1.3f, y = 0.35f + 0.55f * i + 0.25f * Mathf.Sin(a * 3f);
                Bolt(Up(feet, y) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.42f, Up(feet, y + 0.45f) + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 0.42f, 0.04f, 0.12f, beat + i * 9f, 0.95f, 7, 0.2f, 0f, 0.18f);
            }
            _pool.Draw(Look.Light, Up(feet, Floor), Quaternion.identity, Flat(2.2f), 0, ShockLight * 0.25f, new Vector4(1.1f, 0f));
        }

        void Soaked(PlayerSimulation p, Vector3 feet, float seen)
        {
            var at = Up(feet, Floor + 0.002f);
            _pool.Draw(Look.Shade, at, Quaternion.identity, Flat(1.25f), 0, new Vector4(WetShade.x, WetShade.y, WetShade.z, 0.75f * seen), new Vector4(3f, 1f, p.Id * 5f, 0.4f));
            _pool.Draw(Look.Ground, at, Quaternion.identity, Flat(1.3f), 1, new Vector4(2f, _time, 1f, 0.75f * seen), new Vector4(0.6f, 0f, p.Id * 5f, 0.25f));
            if (_motes.Rand() < _dt * 18f) _motes.Emit(Mote.WaterDrop, Up(feet, _motes.Rand(0.5f, 1.4f)) + Planar2(_motes.Around(0f)) * 0.32f, Vector3.down * 0.4f, 0.12f, 0.6f, new Color(0.28f, 0.68f, 0.60f, 0.95f), 1.8f, 7f, 0f, feet.y);
        }

        void Weighted(PlayerSimulation p, Vector3 feet, float seen)
        {
            for (int i = 0; i < 6; i++) { float a = i * 1.047f + p.Id; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); float s = 0.24f + 0.07f * Mathf.Sin(i * 2.2f); Block(Up(feet, -0.03f) + d * 0.36f, Quaternion.Euler(12f * Mathf.Sin(i), a * -57f + 20f, 10f), Vector3.one * s, i + p.Id * 6, 1f - seen); }
            _pool.Draw(Look.Shade, Up(feet, Floor), Quaternion.identity, Flat(1.5f), 0, new Vector4(0.36f, 0.32f, 0.40f, 0.8f * seen), new Vector4(2f, 0.9f, p.Id * 9f, 0.3f));
        }

        void Drifts(PlayerSimulation p, Vector3 feet, float seen)
        {
            _pool.Draw(Look.Wind, feet, Quaternion.identity, Vector3.one, 6, new Vector4(_time * 0.8f + p.Id, 0.48f, 0.95f, 0.85f * seen), new Vector4(0.50f, 0.075f), _dust);
            if (_motes.Rand() < _dt * 6f) Leaves(Up(feet, 0.3f), Vector3.up, 1);
        }

        void Haunted(PlayerSimulation p, Vector3 feet, float seen)
        {
            _pool.Draw(Look.Ground, Up(feet, Floor), Quaternion.identity, Flat(1.45f), 1, new Vector4(4f, _time, 1f, 0.85f * seen), new Vector4(0.50f, 0f, p.Id * 5f));
            if (_motes.Rand() < _dt * 12f) _motes.Emit(Mote.InkDrop, Up(feet, 0.1f) + Planar2(_motes.Around(0f)) * 0.4f, Vector3.up * _motes.Rand(0.8f, 1.7f), 0.13f, 0.5f, new Color(0.11f, 0.065f, 0.25f, 0.9f), 2f);
        }

        // ---- the edge of the weapon ----

        sealed class Blade { public HeroWeapon Weapon; public string Model; public Renderer Skin; public Material Edge; public AugTag Lit; public Bounds Box; public Transform T; }
        readonly Blade[] _blades = new Blade[4];
        float _nextBlades;

        static AugTag WeaponFamily(PlayerSimulation p)
        {
            var f = CardFamily(p.Kit != null ? p.Kit.Loadout(Carrier.Strike) : null);
            return f != AugTag.None ? f : CardFamily(p.Loadout);
        }

        static AugTag CardFamily(AugmentationLoadout loadout)
        {
            if (loadout == null) return AugTag.None;
            var all = loadout.Instances;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var d = all[i].Definition;
                if (d == null) continue;
                if (d.passive != AugTag.None) return d.passive;
                if (d.id == "AUG_ELEM_FIRE") return AugTag.FIRE;
                if (d.id == "AUG_ELEM_SHOCK") return AugTag.SHOCK;
            }
            return AugTag.None;
        }

        // The material of the edges is shared by the pieces of one player's weapon: its colour is the element, white again without one.
        void Edge(PlayerSimulation p, AugTag family)
        {
            if (p.Id < 0 || p.Id >= _blades.Length) return;
            var b = _blades[p.Id] ?? (_blades[p.Id] = new Blade());
            if (family == AugTag.None && b.Lit == AugTag.None) return;
            if (b.Weapon == null)
            {
                b.Lit = AugTag.None; b.Model = null;
                if (Time.time < _nextBlades) return;
                _nextBlades = Time.time + 0.5f;
                foreach (var w in Object.FindObjectsByType<HeroWeapon>(FindObjectsSortMode.None)) { var a = w.GetComponentInParent<PlayerAgent>(); if (a != null && a.Simulation != null && a.Simulation.Id == p.Id) b.Weapon = w; }
                if (b.Weapon == null) return;
            }
            if (b.Model != b.Weapon.Model)
            {
                if (b.Edge != null) b.Edge.SetColor("_BaseColor", Color.white);
                b.Model = b.Weapon.Model; b.Skin = null; b.Edge = null; b.Lit = AugTag.None;
                foreach (var r in b.Weapon.GetComponentsInChildren<MeshRenderer>())
                    foreach (var m in r.sharedMaterials) if (b.Edge == null && m != null && m.name.Contains("_Tranchant")) { b.Edge = m; b.Skin = r; b.T = r.transform; b.Box = r.localBounds; }
            }
            if (b.Edge == null) return;
            if (b.Lit != family)
            {
                b.Lit = family;
                b.Edge.SetColor("_BaseColor", family == AugTag.FIRE ? new Color(2.4f, 0.80f, 0.16f) : family == AugTag.FROST ? new Color(0.36f, 1.25f, 1.9f) : family == AugTag.SHOCK ? new Color(1.4f, 0.65f, 2.9f) : family == AugTag.WATER ? new Color(0.14f, 1.15f, 0.95f)
                    : family == AugTag.STONE ? new Color(0.62f, 0.55f, 0.50f) : family == AugTag.WIND ? new Color(1.0f, 1.25f, 1.15f) : family == AugTag.SHADOW ? new Color(0.30f, 0.20f, 0.55f) : Color.white);
            }
            if (family == AugTag.None || b.Skin == null || !b.Skin.enabled || !b.Skin.gameObject.activeInHierarchy) return;
            float rate = family == AugTag.FIRE ? 26f : family == AugTag.SHOCK ? 7f : family == AugTag.WATER ? 9f : 8f;
            if (_motes.Rand() >= _dt * rate) return;
            Vector3 e = b.Box.extents, l = b.Box.center; // a place on the far part of its longest side
            int axis = e.y >= e.x && e.y >= e.z ? 1 : e.x >= e.z ? 0 : 2; float far = Mathf.Abs(l[axis] + e[axis]) >= Mathf.Abs(l[axis] - e[axis]) ? 1f : -1f;
            l[axis] += e[axis] * far * _motes.Rand(-0.35f, 0.98f); var at = b.T.TransformPoint(l); float floor = p.Position.y;
            if (family == AugTag.FIRE) _motes.Emit(Mote.FireDrop, at, Vector3.up * _motes.Rand(0.8f, 1.7f) + _motes.Around(0.1f) * 0.3f, _motes.Rand(0.10f, 0.16f), 0.28f, Ember, 1.9f);
            else if (family == AugTag.FROST) { if (_motes.Rand() < 0.5f) _motes.Emit(Mote.IceChip, at, _motes.Around(0.4f) * 0.4f, 0.10f, 0.45f, ChipColor, 0f, 5f, 0f, floor); else _motes.Emit(Mote.Dust, at, Vector3.down * 0.5f, 0.30f, 0.55f, Mist, 0f, 0f, 0f, -1000f, 1.5f); }
            else if (family == AugTag.SHOCK) { var other = b.Box.center; other[axis] += e[axis] * far * _motes.Rand(-0.3f, 0.98f); ref var a = ref Add(Fx.Spark, at, Vector3.forward, 0.10f, 0.30f); a.Seed += (int)(other.y * 10f); }
            else if (family == AugTag.WATER) _motes.Emit(Mote.WaterDrop, at, Vector3.down * 0.3f, 0.11f, 0.7f, new Color(0.24f, 0.62f, 0.54f, 0.95f), 1.7f, 8f, 0f, floor);
            else if (family == AugTag.STONE) Grit(at, Vector3.zero, 1, 0.6f, floor);
            else if (family == AugTag.WIND) _motes.Emit(Mote.Leaf, at, _motes.Around(0.6f), 0.14f, 0.5f, LeafColor(_serial), 0f, 1f, 1f);
            else _motes.Emit(Mote.InkDrop, at, Vector3.down * 0.4f, 0.12f, 0.5f, InkColor, 1.9f, 4f, 0f, floor);
        }

        /// <summary>The materials of the weapons outlive this view: gives them back their steel.</summary>
        void CleanBlades()
        {
            for (int i = 0; i < _blades.Length; i++) if (_blades[i] != null) { if (_blades[i].Edge != null) _blades[i].Edge.SetColor("_BaseColor", Color.white); _blades[i] = null; }
        }
    }
}
