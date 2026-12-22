using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Placeholder visuals (client decision: final VFX come at the polish stage). Simple shapes read straight from the
    /// simulation every frame: projectiles, zones, orbs, mines, decoys, shields, pillars, statuses, malus signs, and a
    /// few short marks from events (strike sector, explosion, lightning path, blink, reaction, arena events).
    /// The colour follows the element, never the player. Rings and sectors are drawn at the real damage size.
    /// </summary>
    public sealed class PlaceholderView
    {
        const float BodyHeight = 0.8f;
        const float HeadHeight = 1.9f;
        const float GroundOffset = 0.05f;

        // Element palette (coordination/sessions/da-magie.md, v2).
        public static readonly Color Fire = new Color32(0xFF, 0x6A, 0x14, 0xFF);
        public static readonly Color Frost = new Color32(0x78, 0xD2, 0xF4, 0xFF);
        public static readonly Color Shock = new Color32(0xA0, 0x50, 0xFF, 0xFF);
        public static readonly Color Magic = new Color32(0x5F, 0xE0, 0xAE, 0xFF);
        public static readonly Color Vampire = new Color32(0xE0, 0x31, 0x5A, 0xFF);
        public static readonly Color Terrain = new Color32(0xB9, 0x8A, 0x4E, 0xFF);
        public static readonly Color Defense = new Color32(0x93, 0xA5, 0xC0, 0xFF);
        static readonly Color Dark = new Color32(0x1B, 0x15, 0x28, 0xFF);
        static readonly Color White = new Color32(0xF4, 0xF4, 0xF4, 0xFF);
        static readonly Color Gold = new Color32(0xFF, 0xC8, 0x2E, 0xFF);

        public static Color Element(AugTag tags)
        {
            if ((tags & AugTag.FIRE) != 0) return Fire;
            if ((tags & AugTag.FROST) != 0) return Frost;
            if ((tags & AugTag.SHOCK) != 0) return Shock;
            return Magic;
        }

        enum Shape { Sphere, Cube, Cylinder, Disc, Ring, Sector }

        sealed class Item
        {
            public Transform T;
            public Renderer R;
            public MeshFilter Filter;
        }

        struct Mark
        {
            public Shape Shape;
            public Vector3 Position, Scale;
            public Quaternion Rotation;
            public Color Color;
            public float Age, Life, Angle;
            public bool Grow;
        }

        readonly Transform _root;
        readonly List<Item>[] _pools;
        readonly int[] _used;
        readonly List<Mark> _marks = new List<Mark>(32);
        readonly Dictionary<int, Mesh> _sectors = new Dictionary<int, Mesh>();
        readonly Dictionary<int, float> _telegraph = new Dictionary<int, float>();
        Mesh _disc, _ring;
        bool _blackout;
        float _ambient;
        Color _ambientColor;
        (Light light, float intensity)[] _lights;
        float _time;

        public PlaceholderView(Transform parent)
        {
            _root = new GameObject("Placeholders").transform;
            _root.SetParent(parent, false);
            int shapes = System.Enum.GetValues(typeof(Shape)).Length;
            _pools = new List<Item>[shapes];
            _used = new int[shapes];
            for (int i = 0; i < shapes; i++) _pools[i] = new List<Item>();
        }

        /// <summary>Redraws everything for this frame. A null world hides it all.</summary>
        public void Tick(GameplayWorld world, float dt)
        {
            _time += dt;
            for (int i = 0; i < _used.Length; i++) _used[i] = 0;
            if (world != null)
            {
                DrawProjectiles(world);
                DrawDiscs(world);
                DrawZones(world);
                DrawDeployed(world);
                DrawPlayers(world, dt);
                DrawPillars(world);
                DrawArena(world);
                DrawMarks(dt);
            }
            else _marks.Clear();
            SetBlackout(world != null && world.Arena != null && world.Arena.Running && world.Arena.Kind == ArenaEventKind.Blackout);
            for (int s = 0; s < _pools.Length; s++)
                for (int i = _used[s]; i < _pools[s].Count; i++)
                    if (_pools[s][i].T.gameObject.activeSelf) _pools[s][i].T.gameObject.SetActive(false);
        }

        // ---- continuous state ----

        void DrawProjectiles(GameplayWorld world)
        {
            var list = world.Projectiles;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                if (!p.Alive) continue;
                var pos = p.Position + Vector3.up * BodyHeight;
                var color = Element(p.Tags);
                float d = p.Radius * 2f;
                var shooter = p.Carrier == Carrier.Strike ? world.GetPlayer(p.OwnerId) : null;
                var shooterWeapon = shooter != null && shooter.Kit != null ? shooter.Kit.Weapon : null;
                if (shooterWeapon != null && (shooterWeapon.kind == WeaponKind.Bow || shooterWeapon.kind == WeaponKind.Crossbow))
                {
                    // arrow: long and thin; bolt: short and thick; both point along their flight
                    bool bow = shooterWeapon.kind == WeaponKind.Bow;
                    var look = Quaternion.LookRotation(Planar(p.Direction), Vector3.up);
                    Draw(Shape.Cube, pos, look, bow ? new Vector3(0.08f, 0.08f, 1.1f) : new Vector3(0.14f, 0.14f, 0.55f), bow ? White : Gold);
                    Draw(Shape.Cube, pos + Planar(p.Direction) * (bow ? 0.55f : 0.3f), look, new Vector3(0.2f, 0.2f, 0.18f), Dark);
                    continue;
                }
                Draw(Shape.Sphere, pos, Quaternion.identity, Vector3.one * d, color);
                Draw(Shape.Sphere, pos - p.Direction * d * 0.8f, Quaternion.identity, Vector3.one * (d * 0.55f), color);
                Draw(Shape.Ring, Ground(p.Position), Quaternion.identity, Flat(p.Radius), color);
            }
        }

        // The disc of a disc wielder: flat, thrown out, planted in the ground (with a ring), or coming back.
        void DrawDiscs(GameplayWorld world)
        {
            var discs = world.Discs;
            for (int i = 0; i < discs.Count; i++)
            {
                var d = discs[i];
                bool planted = d.Phase == DiscPhase.Planted;
                var pos = d.Position + Vector3.up * (planted ? 0.12f : BodyHeight);
                var tilt = planted ? Quaternion.Euler(0f, 0f, 0f) : Quaternion.Euler(0f, _time * 720f, 0f);
                Draw(Shape.Cylinder, pos, tilt, new Vector3(0.7f, 0.04f, 0.7f), planted ? Gold : White);
                if (planted) Draw(Shape.Ring, Ground(d.Position), Quaternion.identity, Flat(0.65f + 0.08f * Mathf.Sin(_time * 6f)), Gold);
            }
        }

        // The weapon in hand: a simple shape per kind, in front of the body, along the look direction.
        void DrawHeldWeapon(GameplayWorld world, PlayerSimulation p)
        {
            var weapon = p.Kit != null ? p.Kit.Weapon : null;
            var dir = Planar(p.LookDirection);
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();
            var look = Quaternion.LookRotation(dir, Vector3.up);
            var hand = p.Position + Vector3.up * 0.85f;
            if (weapon == null)
            {
                Draw(Shape.Cube, hand + dir * 0.55f, look, new Vector3(0.08f, 0.08f, 0.9f), White);
                return;
            }
            switch (weapon.kind)
            {
                case WeaponKind.Melee:
                {
                    float length = weapon.lineWidth > 0f ? weapon.range * 0.9f : weapon.autoRepeat ? 0.45f : weapon.uninterruptible ? 1.25f : 0.95f;
                    float thick = weapon.lineWidth > 0f ? 0.06f : weapon.autoRepeat ? 0.07f : weapon.uninterruptible ? 0.2f : 0.09f;
                    Draw(Shape.Cube, hand + dir * (0.3f + length * 0.5f), look, new Vector3(thick, thick, length), White);
                    Draw(Shape.Cube, hand + dir * 0.3f, look, new Vector3(0.3f, 0.08f, 0.08f), Gold); // guard
                    break;
                }
                case WeaponKind.Crossbow:
                    Draw(Shape.Cube, hand + dir * 0.5f, look, new Vector3(0.1f, 0.1f, 0.6f), Terrain);
                    Draw(Shape.Cube, hand + dir * 0.75f, look, new Vector3(0.7f, 0.06f, 0.08f), Gold);
                    if (p.Ammo != 0) Draw(Shape.Cube, hand + dir * 0.7f + Vector3.up * 0.08f, look, new Vector3(0.07f, 0.07f, 0.45f), White);
                    break;
                case WeaponKind.Bow:
                {
                    float pull = Mathf.Clamp01(p.BowCharge / Mathf.Max(0.01f, weapon.chargeSeconds));
                    Draw(Shape.Cube, hand + dir * 0.6f, look, new Vector3(0.9f, 0.07f, 0.07f), Terrain);
                    Draw(Shape.Cube, hand + dir * (0.6f - pull * 0.35f), look, new Vector3(0.9f, 0.02f, 0.02f), White);
                    if (pull > 0f) Draw(Shape.Cube, hand + dir * (0.6f - pull * 0.1f), look, new Vector3(0.06f, 0.06f, 0.8f), pull >= 1f ? Gold : White);
                    break;
                }
                case WeaponKind.Disc:
                    if (world.DiscOf(p.Id) == null) Draw(Shape.Cylinder, hand + dir * 0.55f, Quaternion.identity, new Vector3(0.6f, 0.04f, 0.6f), White);
                    break;
            }
        }

        void DrawZones(GameplayWorld world)
        {
            var zones = world.Zones;
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                if (z == null || !z.Active) continue;
                // Shrinks visually only in height order: the radius is the damage radius until the end.
                Draw(Shape.Disc, Ground(z.Position), Quaternion.identity, Flat(z.Radius), Element(z.Tags));
            }
        }

        void DrawDeployed(GameplayWorld world)
        {
            var mines = world.Mines;
            for (int i = 0; i < mines.Count; i++)
            {
                var m = mines[i];
                bool lit = m.Armed && Mathf.Repeat(_time, 0.6f) < 0.3f;
                Draw(Shape.Cylinder, m.Position + Vector3.up * 0.1f, Quaternion.identity, new Vector3(0.45f, 0.1f, 0.45f), Dark);
                Draw(Shape.Sphere, m.Position + Vector3.up * 0.25f, Quaternion.identity, Vector3.one * 0.18f, lit ? Fire : White);
                Draw(Shape.Ring, Ground(m.Position), Quaternion.identity, Flat(m.BlastRadius), m.Armed ? Fire : Defense);
            }
            var decoys = world.Decoys;
            for (int i = 0; i < decoys.Count; i++)
            {
                var d = decoys[i];
                // A clone is a body: it wears its owner's colour, pale.
                var color = Color.Lerp(PlayerPalette.Get(d.OwnerId), White, 0.45f);
                Draw(Shape.Cylinder, d.Position + Vector3.up * 0.6f, Quaternion.identity, new Vector3(0.55f, 0.6f, 0.55f), color);
                Draw(Shape.Sphere, d.Position + Vector3.up * 1.45f, Quaternion.identity, Vector3.one * 0.55f, color);
            }
        }

        void DrawPillars(GameplayWorld world)
        {
            for (int i = 0; i < world.TemporarySlotCount; i++)
            {
                if (!world.TryGetPillar(i, out int cx, out int cz, out int ownerId)) continue;
                var owner = world.GetPlayer(ownerId);
                if (owner == null || owner.Stats.Get(StatIds.PillarFreeze, AugTag.TERRAIN) <= 0f) continue;
                var center = new Vector3(cx + 0.5f, owner.Position.y, cz + 0.5f);
                Draw(Shape.Ring, Ground(center), Quaternion.identity, Flat(0.85f), Frost);
                Draw(Shape.Sphere, center + Vector3.up * 2.2f, Quaternion.identity, Vector3.one * 0.3f, Frost);
            }
        }

        void DrawPlayers(GameplayWorld world, float dt)
        {
            var players = world.Players;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p.State != PlayerLifeState.Alive) { _telegraph.Remove(p.Id); continue; }
                var feet = p.Position;
                var head = feet + Vector3.up * HeadHeight;

                int orbs = world.OrbCount(p);
                for (int n = 0; n < orbs; n++)
                    Draw(Shape.Sphere, world.OrbPosition(p, n) + Vector3.up * BodyHeight, Quaternion.identity,
                        Vector3.one * (world.OrbRadius(p) * 2f), Magic);

                if (p.Shield > 0f)
                {
                    Draw(Shape.Ring, feet + Vector3.up * BodyHeight, Quaternion.identity, Flat(0.85f), Defense);
                    Orbit(Shape.Cube, feet + Vector3.up * BodyHeight, 0.85f, 6, 200f, Vector3.one * 0.14f, Defense);
                }

                if (p.Statuses.IsLocked)
                    Draw(Shape.Cube, feet + Vector3.up * 0.9f, Quaternion.Euler(0f, 30f, 0f), new Vector3(0.95f, 1.8f, 0.3f), Frost);
                var statuses = p.Statuses.All;
                for (int n = 0; n < statuses.Count; n++)
                {
                    var tags = statuses[n].Tags;
                    Orbit(Shape.Sphere, feet + Vector3.up * (0.35f + 0.25f * n), 0.5f, Mathf.Clamp(statuses[n].Stacks, 1, 5),
                        120f + 40f * n, Vector3.one * 0.14f, Element(tags));
                }

                if (_telegraph.TryGetValue(p.Id, out float left))
                {
                    left -= dt;
                    if (left <= 0f) _telegraph.Remove(p.Id);
                    else
                    {
                        _telegraph[p.Id] = left;
                        Draw(Shape.Cube, head + Vector3.up * 0.75f, Quaternion.identity, new Vector3(0.14f, 0.4f, 0.14f), Gold);
                        Draw(Shape.Sphere, head + Vector3.up * 0.4f, Quaternion.identity, Vector3.one * 0.16f, Gold);
                    }
                }

                DrawHeldWeapon(world, p);
                DrawSigns(p, feet, head);
            }
        }

        // One sign per malus or invisible augmentation the player carries.
        void DrawSigns(PlayerSimulation p, Vector3 feet, Vector3 head)
        {
            var instances = p.Loadout.Instances;
            for (int n = 0; n < instances.Count; n++)
            {
                var definition = instances[n].Definition;
                if (definition == null) continue;
                switch (definition.id)
                {
                    case "MAL_HOTPOTATO":
                        var bomb = head + Vector3.up * 0.35f;
                        Draw(Shape.Sphere, bomb, Quaternion.identity, Vector3.one * (0.32f + 0.05f * Mathf.Sin(_time * 6f)), Dark);
                        Draw(Shape.Sphere, bomb + Vector3.up * 0.22f, Quaternion.identity, Vector3.one * 0.1f, Fire);
                        break;
                    case "MAL_SOAP":
                        Orbit(Shape.Sphere, feet + Vector3.up * 0.15f, 0.6f, 4, 90f, Vector3.one * 0.2f, White);
                        break;
                    case "MAL_BIGHEAD":
                        Draw(Shape.Sphere, head, Quaternion.identity, Vector3.one * 0.95f, new Color32(0xF2, 0xC9, 0xA5, 0xFF));
                        Draw(Shape.Ring, Ground(feet), Quaternion.identity, Flat(p.HitRadius), White);
                        break;
                    case "MAL_BALLOON":
                        var balloon = head + new Vector3(Mathf.Sin(_time * 2f) * 0.15f, 0.9f, 0f);
                        Draw(Shape.Sphere, balloon, Quaternion.identity, new Vector3(0.55f, 0.65f, 0.55f), Vampire);
                        Draw(Shape.Cube, (balloon + head) * 0.5f, Quaternion.identity, new Vector3(0.03f, 0.55f, 0.03f), White);
                        break;
                    case "MAL_GLASS":
                        Orbit(Shape.Cube, feet + Vector3.up * BodyHeight, 0.65f, 3, -110f, new Vector3(0.05f, 0.45f, 0.25f), White);
                        break;
                    case "MAL_HICCUP":
                        Draw(Shape.Sphere, head + new Vector3(0.45f, Mathf.Repeat(_time, 1f) * 0.4f, 0f), Quaternion.identity,
                            Vector3.one * 0.12f, White);
                        break;
                    case "MAL_MAGNET":
                        Draw(Shape.Cube, head + new Vector3(-0.15f, 0.3f, 0f), Quaternion.identity, new Vector3(0.14f, 0.35f, 0.14f), Vampire);
                        Draw(Shape.Cube, head + new Vector3(0.15f, 0.3f, 0f), Quaternion.identity, new Vector3(0.14f, 0.35f, 0.14f), Defense);
                        Draw(Shape.Cube, head + new Vector3(0f, 0.5f, 0f), Quaternion.identity, new Vector3(0.44f, 0.14f, 0.14f), Vampire);
                        Draw(Shape.Ring, Ground(feet), Quaternion.identity, Flat(p.Stats.Get(StatIds.MagnetRadius)), Defense);
                        break;
                    case "MAL_FOAM":
                        Draw(Shape.Cube, head + Vector3.up * 0.35f, Quaternion.Euler(0f, _time * 60f, 0f), new Vector3(0.45f, 0.22f, 0.45f), White);
                        break;
                    case "MAL_WOBBLY":
                        for (int k = 0; k < 4; k++)
                            Draw(Shape.Cube, head + new Vector3(-0.3f + 0.2f * k, 0.35f + (k % 2 == 0 ? 0.08f : -0.08f), 0f),
                                Quaternion.Euler(0f, 0f, k % 2 == 0 ? -40f : 40f), new Vector3(0.25f, 0.06f, 0.06f), Magic);
                        break;
                    case "MAL_TIN_CANS":
                        for (int k = 1; k <= 3; k++)
                            Draw(Shape.Cylinder, feet - p.Facing * (0.35f * k + 0.2f) + Vector3.up * 0.1f,
                                Quaternion.Euler(90f, 40f * k, 0f), new Vector3(0.18f, 0.12f, 0.18f), Defense);
                        break;
                    case "AUG_DEF_THORNS":
                        Orbit(Shape.Cube, feet + Vector3.up * 0.55f, 0.55f, 8, 30f, Vector3.one * 0.1f, Defense);
                        break;
                    case "AUG_DEF_VAMP":
                        Draw(Shape.Sphere, head + Vector3.up * 0.15f, Quaternion.identity, Vector3.one * 0.14f, Vampire);
                        break;
                    case "AUG_STAT_TURBO":
                        if (p.MoveVelocity.sqrMagnitude > 1f)
                            for (int k = 1; k <= 3; k++)
                                Draw(Shape.Sphere, feet - p.MoveVelocity.normalized * (0.3f * k) + Vector3.up * 0.2f, Quaternion.identity,
                                    Vector3.one * (0.18f - 0.035f * k), White);
                        break;
                }
            }
        }

        // ---- arena events (GDD 6.3) ----

        void DrawArena(GameplayWorld world)
        {
            var arena = world.Arena;
            if (arena == null || arena.Kind == ArenaEventKind.None || !arena.Announced || arena.Finished) return;
            var terrain = world.Terrain;
            var centre = terrain != null ? new Vector3(terrain.Width * 0.5f, 0f, terrain.Depth * 0.5f) : Vector3.zero;
            switch (arena.Kind)
            {
                case ArenaEventKind.Meteors:
                    if (!arena.Running) break;
                    for (int i = 0; i < arena.Meteors.Count; i++)
                    {
                        var m = arena.Meteors[i];
                        if (m.Landed || m.Delay > 0f) continue;
                        float k = 1f - m.Remaining / ArenaEventDirector.MeteorWarning;
                        Draw(Shape.Ring, Ground(m.Position), Quaternion.identity, Flat(ArenaEventDirector.MeteorRadius), Fire);
                        Draw(Shape.Disc, Ground(m.Position), Quaternion.identity, Flat(ArenaEventDirector.MeteorRadius * k * 0.85f), Dark);
                        Draw(Shape.Sphere, m.Position + Vector3.up * (10f * (1f - k) + 0.3f), Quaternion.identity, Vector3.one * 0.8f, Fire);
                    }
                    break;
                case ArenaEventKind.GoldenChicken:
                    if (!arena.Running) break;
                    var c = arena.ChickenPosition + Vector3.up * (0.45f + Mathf.Abs(Mathf.Sin(_time * 9f)) * 0.2f);
                    Draw(Shape.Sphere, c, Quaternion.identity, new Vector3(0.6f, 0.55f, 0.75f), Gold);
                    Draw(Shape.Sphere, c + new Vector3(0f, 0.4f, 0.28f), Quaternion.identity, Vector3.one * 0.32f, Gold);
                    Draw(Shape.Cube, c + new Vector3(0f, 0.38f, 0.5f), Quaternion.identity, new Vector3(0.1f, 0.08f, 0.18f), Fire);
                    Draw(Shape.Ring, Ground(arena.ChickenPosition), Quaternion.identity, Flat(ArenaEventDirector.ChickenRadius), Gold);
                    break;
                case ArenaEventKind.Wind:
                    // Streaks flying in the direction of the push, shown from the announcement.
                    var direction = arena.WindDirection;
                    var side = new Vector3(-direction.z, 0f, direction.x);
                    for (int i = 0; i < 15; i++)
                    {
                        float along = Mathf.Repeat(_time * (arena.Running ? 9f : 3f) + i * 3.7f, 16f) - 8f;
                        var p = centre + direction * along + side * ((i % 5 - 2) * 2.6f) + Vector3.up * (2.2f + i % 3 * 0.4f);
                        Draw(Shape.Cube, p, Quaternion.LookRotation(direction, Vector3.up), new Vector3(0.06f, 0.06f, 1.2f), White);
                    }
                    break;
                case ArenaEventKind.RisingBlocks:
                    if (arena.Running || terrain == null) break; // the blocks themselves are drawn once up
                    for (int i = 0; i < arena.RisingCells.Count; i++)
                    {
                        int x = arena.RisingCells[i] % terrain.Width, z = arena.RisingCells[i] / terrain.Width;
                        if (!terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f, out float y)) continue;
                        Draw(Shape.Ring, new Vector3(x + 0.5f, y + GroundOffset, z + 0.5f), Quaternion.identity, Flat(0.5f),
                            Mathf.Repeat(_time, 0.4f) < 0.2f ? Gold : Terrain);
                    }
                    break;
                case ArenaEventKind.Surge:
                    for (int i = 0; i < world.Players.Count; i++)
                    {
                        var p = world.Players[i];
                        if (p.State == PlayerLifeState.Alive)
                            Orbit(Shape.Sphere, p.Position + Vector3.up * 1.1f, 0.55f, 3, 360f, Vector3.one * 0.14f, Gold);
                    }
                    break;
            }
        }

        // Lights out: everything dims, players and spells (the runtime materials) glow.
        void SetBlackout(bool on)
        {
            if (on == _blackout) return;
            _blackout = on;
            if (on)
            {
                _ambient = RenderSettings.ambientIntensity;
                _ambientColor = RenderSettings.ambientLight;
                RenderSettings.ambientIntensity = _ambient * 0.1f;
                RenderSettings.ambientLight = _ambientColor * 0.1f;
                var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                _lights = new (Light, float)[lights.Length];
                for (int i = 0; i < lights.Length; i++)
                {
                    _lights[i] = (lights[i], lights[i].intensity);
                    lights[i].intensity *= 0.08f;
                }
            }
            else
            {
                RenderSettings.ambientIntensity = _ambient;
                RenderSettings.ambientLight = _ambientColor;
                for (int i = 0; i < _lights.Length; i++)
                    if (_lights[i].light != null) _lights[i].light.intensity = _lights[i].intensity;
            }
            FxMaterials.SetGlow(on);
        }

        // ---- short marks from events ----

        public void OnEvent(GameplayEvent e, GameplayWorld world)
        {
            switch (e.Kind)
            {
                case GameplayEventKind.Strike:
                {
                    var p = world?.GetPlayer(e.PlayerId);
                    if (p == null) return;
                    var held = p.Kit != null ? p.Kit.Weapon : null;
                    if (held != null && held.kind != WeaponKind.Melee) return; // the shot has its own shape
                    if (held != null && held.lineWidth > 0f)
                    {
                        // spear: a straight line of the real length and width
                        float length = p.Stats.Get(StatIds.StrikeRange, AugTag.MELEE);
                        Add(Shape.Cube, Ground(e.Position + Planar(e.Direction) * (length * 0.5f)), Quaternion.LookRotation(Planar(e.Direction), Vector3.up),
                            new Vector3(held.lineWidth, 0.03f, length), Dim(Magic), 0.18f);
                        return;
                    }
                    // The real sector: range from the body, half angle of the strike arc.
                    float range = p.Stats.Get(StatIds.StrikeRange, AugTag.MELEE);
                    float arc = p.Stats.Get(StatIds.StrikeArc, AugTag.MELEE);
                    Add(Shape.Sector, Ground(e.Position), Quaternion.LookRotation(Planar(e.Direction), Vector3.up), Flat(range), Dim(Magic), 0.18f, arc);
                    break;
                }
                case GameplayEventKind.Explosion:
                {
                    var color = Element(e.Tags);
                    Add(Shape.Ring, Ground(e.Position), Quaternion.identity, Flat(e.Amount), color, 0.45f);
                    Add(Shape.Sphere, e.Position + Vector3.up * 0.3f, Quaternion.identity, Vector3.one * (e.Amount * 1.2f), color, 0.12f, grow: true);
                    break;
                }
                case GameplayEventKind.LineStrike:
                {
                    var mid = e.Position + e.Direction * (e.Amount * 0.5f);
                    float width = Mathf.Max(0.05f, e.SubjectId * 0.02f);
                    Add(Shape.Cube, Ground(mid), Quaternion.LookRotation(Planar(e.Direction), Vector3.up), new Vector3(width, 0.03f, e.Amount), Shock, 0.35f);
                    break;
                }
                case GameplayEventKind.Blink:
                {
                    var arrival = e.Position + e.Direction * e.Amount;
                    Add(Shape.Ring, Ground(e.Position), Quaternion.identity, Flat(0.55f), Magic, 0.3f);
                    Add(Shape.Ring, Ground(arrival), Quaternion.identity, Flat(0.55f), Magic, 0.3f);
                    Add(Shape.Cube, (e.Position + arrival) * 0.5f + Vector3.up * BodyHeight, Quaternion.LookRotation(Planar(e.Direction), Vector3.up),
                        new Vector3(0.06f, 0.06f, e.Amount), Magic, 0.15f);
                    break;
                }
                case GameplayEventKind.Reflect:
                    Add(Shape.Sphere, e.Position + Vector3.up * BodyHeight, Quaternion.identity, Vector3.one * 1.1f, White, 0.1f, grow: true);
                    break;
                case GameplayEventKind.ElementalReaction:
                {
                    var color = Element(e.Tags);
                    Add(Shape.Ring, Ground(e.Position), Quaternion.identity, Flat(1.2f), color, 0.6f);
                    Add(Shape.Cylinder, e.Position + Vector3.up * 1.5f, Quaternion.identity, new Vector3(0.3f, 1.5f, 0.3f), color, 0.25f);
                    Add(Shape.Cube, e.Position + Vector3.up * 2.9f, Quaternion.Euler(45f, 45f, 0f), Vector3.one * 0.45f, color, 0.6f);
                    break;
                }
                case GameplayEventKind.Heal:
                {
                    var p = world?.GetPlayer(e.PlayerId);
                    var at = (p != null ? p.Position : e.Position) + Vector3.up * HeadHeight;
                    Add(Shape.Cube, at, Quaternion.identity, new Vector3(0.45f, 0.13f, 0.13f), Vampire, 0.5f);
                    Add(Shape.Cube, at, Quaternion.identity, new Vector3(0.13f, 0.45f, 0.13f), Vampire, 0.5f);
                    break;
                }
                case GameplayEventKind.DashTelegraph:
                    _telegraph[e.PlayerId] = e.Amount;
                    break;
            }
        }

        void DrawMarks(float dt)
        {
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                var m = _marks[i];
                m.Age += dt;
                if (m.Age >= m.Life) { _marks.RemoveAt(i); continue; }
                _marks[i] = m;
                var scale = m.Grow ? m.Scale * Mathf.Lerp(0.5f, 1f, m.Age / m.Life) : m.Scale;
                var item = Draw(m.Shape, m.Position, m.Rotation, scale, m.Color);
                if (m.Shape == Shape.Sector) item.Filter.sharedMesh = SectorOf(m.Angle);
            }
        }

        void Add(Shape shape, Vector3 position, Quaternion rotation, Vector3 scale, Color color, float life, float angle = 0f, bool grow = false)
            => _marks.Add(new Mark { Shape = shape, Position = position, Rotation = rotation, Scale = scale, Color = color, Life = life, Angle = angle, Grow = grow });

        // ---- drawing ----

        void Orbit(Shape shape, Vector3 center, float radius, int count, float degreesPerSecond, Vector3 size, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (_time * degreesPerSecond + 360f * i / count) * Mathf.Deg2Rad;
                Draw(shape, center + new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius), Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f), size, color);
            }
        }

        Item Draw(Shape shape, Vector3 position, Quaternion rotation, Vector3 scale, Color color)
        {
            var pool = _pools[(int)shape];
            int i = _used[(int)shape]++;
            if (i >= pool.Count) pool.Add(Make(shape));
            var item = pool[i];
            if (!item.T.gameObject.activeSelf) item.T.gameObject.SetActive(true);
            item.T.SetPositionAndRotation(position, rotation);
            item.T.localScale = scale;
            var material = FxMaterials.Get(color);
            if (item.R.sharedMaterial != material) item.R.sharedMaterial = material;
            return item;
        }

        Item Make(Shape shape)
        {
            var type = shape == Shape.Sphere ? PrimitiveType.Sphere
                : shape == Shape.Cylinder ? PrimitiveType.Cylinder : PrimitiveType.Cube;
            var go = GameObject.CreatePrimitive(type);
            go.name = shape.ToString();
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                // Disabled at once: a destroyed collider only goes at the end of the frame.
                collider.enabled = false;
                if (Application.isPlaying) Object.Destroy(collider); else Object.DestroyImmediate(collider);
            }
            go.transform.SetParent(_root, false);
            var filter = go.GetComponent<MeshFilter>();
            var renderer = go.GetComponent<Renderer>();
            if (shape == Shape.Disc) filter.sharedMesh = _disc != null ? _disc : _disc = SectorMesh(0f, 1f, 360f, 32);
            if (shape == Shape.Ring) filter.sharedMesh = _ring != null ? _ring : _ring = SectorMesh(0.9f, 1f, 360f, 40);
            if (shape == Shape.Disc || shape == Shape.Ring || shape == Shape.Sector)
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Item { T = go.transform, R = renderer, Filter = filter };
        }

        Mesh SectorOf(float angle)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(angle), 1, 360);
            if (!_sectors.TryGetValue(key, out var mesh) || mesh == null) _sectors[key] = mesh = SectorMesh(0.3f, 1f, key, 24);
            return mesh;
        }

        /// <summary>Flat ring sector of radius 1 centred on +Z, facing up.</summary>
        static Mesh SectorMesh(float inner, float outer, float degrees, int segments)
        {
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (int s = 0; s <= segments; s++)
            {
                float a = Mathf.Deg2Rad * (-degrees * 0.5f + degrees * s / segments);
                float sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                vertices[s * 2] = new Vector3(sin * inner, 0f, cos * inner);
                vertices[s * 2 + 1] = new Vector3(sin * outer, 0f, cos * outer);
            }
            for (int s = 0; s < segments; s++)
            {
                int b = s * 2, t = s * 6;
                triangles[t] = b; triangles[t + 1] = b + 1; triangles[t + 2] = b + 3;
                triangles[t + 3] = b; triangles[t + 4] = b + 3; triangles[t + 5] = b + 2;
            }
            var mesh = new Mesh { name = "Placeholder", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Ground(Vector3 p) => new Vector3(p.x, p.y + GroundOffset, p.z);
        static Vector3 Flat(float radius) => new Vector3(radius, 1f, radius);
        static Color Dim(Color c) => Color.Lerp(c, White, 0.5f);

        static Vector3 Planar(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized;
        }
    }
}
