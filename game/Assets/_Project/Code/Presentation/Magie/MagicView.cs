using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// The real effects of the spells and of the family passives, drawn again every image from what the simulation says: this code never drives it.
    /// One file per family. What moves is read from the world; what is over (an impact, a break, a fall) lives a moment in a fixed list.
    /// The colour is the family's, never a player's; what hurts is drawn at its true size.
    /// </summary>
    public sealed partial class MagicView
    {
        /// <summary>Height of a shot above the feet (the simulation flies it at the feet).</summary>
        const float ShotHeight = 0.85f;
        /// <summary>Marks on the ground: above the street, under the ring of the players (0.04), which stays readable whatever falls on it.</summary>
        const float Floor = 0.026f;
        const int MaxFx = 160, MaxTracks = 96;

        enum Fx { FireHit, FireBlast, Fuse, IceTooth, Frost, IceBreak, Strike, Arc, ZigzagEnd, Turn, Spark, WaveEnd, Splash, WallLand, WindEnd, Gust, Stroke, InkTear, InkSink, InkRun, InkMark, HollowBlast, ShellBreak, MirrorBreak, Sweep, Crack, Crown, Blot, Charge, Rebound, Skip, Drop, Gulp, SnareShut, WindTurn, WindHook, ChunkBreak, Wake, /* combos */ Left }

        struct Effect
        {
            public bool On;
            public Fx Kind;
            public float T, Life, Size, Extra;
            public int Seed, Subject;
            public Vector3 P, D;
            public AugTag Tags;
            public Vector4 Data;
            public List<Vector3> Path;
        }

        enum Thing { Shot, Wave, Wall, Tornado, Shadow, Mirror, Powder, Recall, Line, Block, Jet, Orb, /* third set, kept last */ Snare, Slider, Wind, Double, Chunk, Surf, Late, Roll }

        /// <summary>What is known of a thing of the world beyond its state: when it was first seen, where from. Matched by kind and number.</summary>
        sealed class Track
        {
            public bool On, Seen, Touched;
            public Thing Kind;
            public int Id, Owner;
            public Vector3 Start, P, D, Drawn, Lag;
            public int Corners;
            public float Age, Carry, Radius, Lean, Arm, Side, Extra;
            public AugTag Tags;
            public Vector4 Lanes, HitA, HitB, HitC;
            public float Lane5;
            public bool Shard, Spike, Falling, Copy;
            public List<Vector3> Path;
            public Stuff Of; // element taken from another spell (MagicView.Combos.cs), since when, from where, last patch laid
            public float TakenAt;
            public Vector3 From, Laid;
            public Build Build; // what the cards of its spell add to a ball of fire
        }

        readonly MagicPool _pool;
        readonly MagicMotes _motes;
        readonly MagicStrokes _strokes;
        readonly Effect[] _fx = new Effect[MaxFx];
        readonly Track[] _tracks = new Track[MaxTracks];
        readonly GameObject _root;
        GameplayWorld _world;
        Camera _cam;
        Vector3 _eye;
        float _time, _ahead, _dt;
        int _serial, _warm;
        Vector4 _dust = new Vector4(0.42f, 0.38f, 0.40f, 1f);
        readonly List<Vector4> _rows = new List<Vector4>(16);

        /// <summary>Off = the grey shapes everywhere (cost comparison in the tests).</summary>
        public static bool Active = true;
        public bool Ready => Active && _pool.Ready;
        /// <summary>Tests: ribbons drawn (lines of the Zigzag), shapes on screen, shapes made, small things alive, moments alive.</summary>
        public int Lines => _strokes != null ? _strokes.Drawn : 0;
        public int Drawn => _pool.Drawn + (_strokes != null ? _strokes.Drawn : 0);
        public int Created => _pool.Created;
        public int Motes => _motes != null ? _motes.Alive : 0;
        public int Moments { get { int n = 0; for (int i = 0; i < MaxFx; i++) if (_fx[i].On) n++; return n; } }

        /// <summary>Tests: called once per image, where the things of the world are drawn (see <see cref="Stage"/>).</summary>
        public System.Action Staged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = true;

        public MagicView(Transform parent)
        {
            _root = new GameObject("Magie");
            _root.transform.SetParent(parent, false);
            _root.AddComponent<Owner>().View = this;
            _pool = new MagicPool(_root.transform);
            if (_pool.Ready) { _motes = new MagicMotes(_root.transform); _strokes = new MagicStrokes(_root.transform); }
            for (int i = 0; i < MaxTracks; i++) { _tracks[i] = new Track(); _tracks[i].Build.Trace = new Vector4[TraceLength]; }
        }

        sealed class Owner : MonoBehaviour { public MagicView View; void OnDestroy() => View?.Dispose(); }

        void Dispose() { CleanBlades(); _pool.Dispose(); _motes?.Dispose(); _strokes?.Dispose(); }

        // ---- each image ----

        /// <summary>Opens the image: moves what flies, draws the moments. The things of the world are then drawn one by one, and <see cref="End"/> closes.</summary>
        public void Begin(GameplayWorld world, float dt)
        {
            _time += dt; _dt = dt;
            _crowd = Smooth(140f, 280f, _pool.Drawn);
            _balls = _ballsNow; _ballsNow = 0; _sinceBuilt += dt; _glowCount = 0; _forms = _formsNow; _formsNow = 0;
            _pool.Begin();
            if (_cam == null || !_cam.isActiveAndEnabled) _cam = Camera.main;
            if (world != _world) { Forget(); _world = world; }
            if (!Ready || _cam == null || world == null) return;
            _eye = _cam.transform.position;
            _ahead = Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime); // the simulation moves by steps: fill in between
            if (_warm < 3) Warm();
            if (_serial++ % 120 == 0) ReadMap();
            ReadBodies();
            for (int i = 0; i < MaxTracks; i++) _tracks[i].Seen = false;
            _strokes.Begin(_eye);
            _motes.Look(_cam.transform);
            _motes.Tick(dt);
            for (int i = 0; i < MaxFx; i++)
            {
                if (!_fx[i].On) continue;
                ref var e = ref _fx[i];
                if (e.T >= e.Life) { e.On = false; e.Path = null; continue; }
                Play(ref e);
                e.T += dt;
            }
            DrawChunks();
            DrawWaves(); DrawTornadoes(); DrawWalls(); DrawShadows(); DrawThreads(); DrawFrost(); DrawMirrors(); DrawRecalls(); DrawPowders(); DrawBodies(); DrawJets(); DrawLot3(); DressBodies(); DrawSmall();
            Staged?.Invoke();
        }

        public void End()
        {
            if (Ready && _world != null && _cam != null)
            {
                for (int i = 0; i < MaxTracks; i++)
                {
                    var t = _tracks[i];
                    if (!t.On) continue;
                    if (t.Seen) { t.Age += _dt; continue; }
                    t.On = false;
                    Gone(t);
                    t.Path = null;
                }
                DrawGlows();
                _motes.End();
                _strokes.End();
            }
            else if (_motes != null) { _motes.Clear(); _strokes.Hide(); }
            _pool.End();
        }

        void Forget()
        {
            for (int i = 0; i < MaxFx; i++) { _fx[i].On = false; _fx[i].Path = null; }
            foreach (var t in _tracks) { t.On = false; t.Path = null; }
            System.Array.Clear(_locked, 0, _locked.Length);
            _flying = 0;
            _motes?.Clear();
            _strokes?.Hide();
            _blocks = null;
            CleanBlades();
        }

        // Everything is drawn once, too small to be seen, during the first images: no hitch on the first spell.
        void Warm()
        {
            _warm++;
            var p = _cam.transform.position + _cam.transform.forward * 12f;
            for (int k = 0; k < (int)Look.Count; k++) _pool.Draw((Look)k, p, Quaternion.identity, Vector3.one * 0.002f, 0, new Vector4(k == (int)Look.FireWall ? 2f : k == (int)Look.FireGround ? 3f : 0f, 0f, 0.1f, 0.01f), Vector4.one * 0.01f);
            _motes.Emit(Mote.Glow, p, Vector3.zero, 0.002f, 0.05f, Color.clear);
        }

        // The colour of the floor of this map, for its dust: the stones and the dust of a spell are taken from the ground it is cast on.
        void ReadMap()
        {
            _rows.Clear();
            Shader.GetGlobalVectorArray("_StreetTop", _rows);
            if (_rows.Count < 2 || _rows[1].x + _rows[1].y + _rows[1].z < 0.02f) return;
            Vector4 c = _rows[1], sky = Shader.GetGlobalVector("_StreetSky");
            _dust = new Vector4(c.x * (sky.x + 0.62f), c.y * (sky.y + 0.60f), c.z * (sky.z + 0.58f), 1f);
        }

        Color Dust(float alpha, float light = 1f) => new Color(_dust.x * light, _dust.y * light, _dust.z * light, alpha);

        // ---- moments ----

        ref Effect Add(Fx kind, Vector3 p, Vector3 d, float life, float size = 1f)
        {
            int at = 0; float least = float.MaxValue;
            for (int i = 0; i < MaxFx; i++)
            {
                if (!_fx[i].On) { at = i; break; }
                float left = _fx[i].Life - _fx[i].T;
                if (left < least) { least = left; at = i; }
            }
            _fx[at] = new Effect { On = true, Kind = kind, P = p, D = d, Life = life, Size = size, Seed = ++_serial % 997 };
            return ref _fx[at];
        }

        void Play(ref Effect e)
        {
            switch (e.Kind)
            {
                case Fx.FireHit: case Fx.FireBlast: PlayFire(ref e); break;
                case Fx.Fuse: PlayFuse(ref e); break;
                case Fx.IceTooth: PlayTooth(ref e); break;
                case Fx.Frost: PlayFrost(ref e); break;
                case Fx.IceBreak: PlayIceBreak(ref e); break;
                case Fx.ShellBreak: PlayShellBreak(ref e); break;
                case Fx.MirrorBreak: PlayMirrorBreak(ref e); break;
                case Fx.Strike: PlayStrike(ref e); break;
                case Fx.Arc: PlayArc(ref e); break;
                case Fx.ZigzagEnd: PlayZigzagEnd(ref e); break;
                case Fx.Turn: PlayTurn(ref e); break;
                case Fx.Spark: PlaySpark(ref e); break;
                case Fx.WaveEnd: PlayWaveEnd(ref e); break;
                case Fx.Splash: PlaySplash(ref e); break;
                case Fx.WallLand: PlayWallLand(ref e); break;
                case Fx.WindEnd: PlayWindEnd(ref e); break;
                case Fx.Gust: PlayGust(ref e); break;
                case Fx.Stroke: PlayStroke(ref e); break;
                case Fx.InkTear: case Fx.InkSink: PlayInkEnd(ref e); break;
                case Fx.InkRun: PlayInkRun(ref e); break;
                case Fx.InkMark: PlayInkMark(ref e); break;
                case Fx.HollowBlast: PlayHollowBlast(ref e); break;
                case Fx.Sweep: PlaySweep(ref e); break;
                case Fx.Crack: PlayCrack(ref e); break;
                case Fx.Crown: PlayCrown(ref e); break;
                case Fx.Blot: PlayBlot(ref e); break;
                case Fx.Charge: PlayCharge(ref e); break;
                case Fx.Rebound: PlayRebound(ref e); break;
                case Fx.Skip: PlaySkip(ref e); break;
                case Fx.Drop: PlayDrop(ref e); break;
                case Fx.Gulp: PlayGulp(ref e); break;
                case Fx.Left: PlayLeft(ref e); break;
                default: PlayLot3(ref e); break;
            }
        }

        // ---- things followed from one image to the next ----

        Track Follow(Thing kind, int id, Vector3 p, Vector3 d, out bool fresh)
        {
            Track free = null;
            fresh = false;
            for (int i = 0; i < MaxTracks; i++)
            {
                var t = _tracks[i];
                if (t.On && t.Kind == kind && t.Id == id) { t.Seen = true; t.P = p; t.D = d; return t; }
                if (!t.On && free == null) free = t;
            }
            if (free == null) return null;
            fresh = true;
            free.On = free.Seen = true; free.Touched = free.Shard = free.Spike = free.Falling = free.Copy = false; free.Kind = kind; free.Id = id; free.Owner = -1; free.Path = null;
            free.Start = free.P = free.Drawn = p; free.D = d; free.Lag = Vector3.zero; free.Age = free.Carry = free.Lean = free.Arm = free.Extra = 0f; free.Side = 1f; free.Tags = AugTag.None; free.Lanes = Vector4.one; free.HitA = free.HitB = free.HitC = Vector4.zero; free.Lane5 = 1f; free.Build.Marks = 0; free.Of = Stuff.None;
            return free;
        }

        Track Find(Thing kind, int id)
        {
            for (int i = 0; i < MaxTracks; i++) if (_tracks[i].On && _tracks[i].Kind == kind && _tracks[i].Id == id) return _tracks[i];
            return null;
        }

        void Gone(Track t)
        {
            switch (t.Kind)
            {
                case Thing.Shot: ShotGone(t); break;
                case Thing.Wave: WaveGone(t); break;
                case Thing.Wall: WallGone(t); break;
                case Thing.Tornado: TornadoGone(t); break;
                case Thing.Shadow: ShadowGone(t); break;
                case Thing.Mirror: MirrorGone(t); break;
                case Thing.Orb: Land(t.Tags & GameplayWorld.Families, t.P, t.D, 0.7f, false, false); break;
                default: Lot3Gone(t); break;
            }
        }

        /// <summary>True when this shot has its effect: its grey shape is then not drawn.</summary>
        public bool Shot(ProjectileState p)
        {
            if (!Ready || _cam == null) return false;
            var family = FamilyOf(p);
            if (family == AugTag.None || p.Carrier == Carrier.Strike && !p.ShadowShot) return false;
            var d = Planar(p.Direction);
            float speed = p.RainTime > 0f ? 0f : p.Speed;
            if (p.Orbiting) { var owner = _world.GetPlayer(p.OwnerId); if (owner != null) speed = Mathf.Min(p.Speed, Planar2(p.Position - owner.Position).magnitude * 4.54f); } // 260 degrees per second
            var at = p.Position + d * (speed * _ahead);
            var t = Follow(Thing.Shot, p.Id, at, d, out bool fresh);
            if (t == null) return false;
            if (fresh) { t.Owner = p.OwnerId; t.Tags = p.Tags | family; t.Path = p.Corners; t.Corners = p.Corners != null ? p.Corners.Count : 0; t.Copy = p.Generation > 0; t.Shard = p.Shard; t.Spike = p.SplitShards > 0; if ((family & AugTag.FIRE) != 0) ReadBuild(t, p); else ReadCards(t, p.OwnerId, p.Carrier, p.Lineage, p.Radius / Bare(p.OwnerId, p.Carrier, p.Radius), p.Scale < 0.7f); }
            t.Radius = Mathf.Lerp(p.Radius, t.Radius <= 0f ? p.Radius : t.Radius, Mathf.Exp(-_dt * 18f)); // a shot that eats another swells, it does not jump
            if ((family & AugTag.FIRE) != 0) { if (t.Build.Marks != 0 || t.Build.Child) DrawBuilt(t, p); else DrawBall(t); }
            else if ((family & AugTag.FROST) != 0) DrawSpike(t);
            else if ((family & AugTag.SHOCK) != 0) DrawZigzag(t);
            else if ((family & AugTag.SHADOW) != 0) DrawInkShot(t);
            else if ((family & AugTag.WATER) != 0) DrawWaterShot(t);
            else if ((family & AugTag.STONE) != 0) DrawRock(t);
            else DrawGustShot(t);
            if ((family & AugTag.FIRE) == 0) DressShot(t, p, family);
            t.Drawn = at;
            return true;
        }

        void ShotGone(Track t)
        {
            if ((t.Tags & AugTag.FIRE) != 0) RainLands(t);
            if (Swallowed(t)) return;
            if ((t.Tags & AugTag.SHOCK) != 0 && (t.Tags & (AugTag.FIRE | AugTag.FROST)) == 0) { ZigzagGone(t); return; }
            if (t.Touched) return;
            var family = t.Tags & GameplayWorld.Families; // the end of its range: it goes out, smaller than an impact
            if ((family & AugTag.FIRE) != 0) Add(Fx.FireHit, t.P, t.D, FireLife, 0.42f * Growth(t.Radius)).Extra = ShotHeight;
            else if ((family & AugTag.FROST) != 0) Chips(Up(t.P, 0.3f), t.D * 2.2f, t.Shard ? 5 : 11, 0.16f);
        }

        /// <summary>Tests: this shot is followed, so it has its effect.</summary>
        public bool Knows(int shotId) => Find(Thing.Shot, shotId) != null;

        /// <summary>The family of a shot. A copy made by a card carries none: it takes the one of the spell it came out of, or keeps the one it was first seen with (parried).</summary>
        AugTag FamilyOf(ProjectileState p)
        {
            var own = p.Tags & GameplayWorld.Families;
            if (own != AugTag.None) return own;
            var known = Find(Thing.Shot, p.Id);
            if (known != null) return known.Tags & GameplayWorld.Families;
            if (!Carriers.IsSpell(p.Carrier)) return AugTag.None;
            var spell = _world.GetPlayer(p.OwnerId)?.Kit?.Spell(Carriers.SpellSlot(p.Carrier));
            return spell != null ? spell.element & GameplayWorld.Families : AugTag.None;
        }

        /// <summary>True when this patch on the ground has its effect.</summary>
        public bool Zone(ZoneState z)
        {
            if (!Ready || _cam == null) return false;
            float fade = Mathf.Clamp01(Mathf.Min((z.Duration - z.Remaining) * 6f, z.Remaining * 2.5f)), size = z.Radius * 2f, seed = z.Id % 61 * 1.7f;
            var at = Up(z.Position, Floor);
            if ((z.Tags & AugTag.FIRE) != 0)
            {
                FireGlow(z.Position, z.Radius * 1.7f, 0.55f * fade);
                if (_motes.Rand() < _dt * 5f) _motes.Emit(Mote.FireDrop, at + _motes.Around(0.1f) * z.Radius * 0.7f, Vector3.up * _motes.Rand(0.7f, 1.5f), 0.10f, 0.45f, Ember, 1.7f);
                return _pool.Draw(Look.FireGround, at, Quaternion.identity, Flat(size), 1, new Vector4(6f, _time, 0f, fade), new Vector4(z.Radius, 0f), new Vector4(seed, 0f));
            }
            if ((z.Tags & AugTag.STEAM) != 0)
            {
                if (_motes.Rand() < _dt * 12f) _motes.Emit(Mote.Dust, at + _motes.Around(0.2f) * z.Radius * 0.7f, Vector3.up * 0.7f, 0.9f, 1.1f, new Color(0.62f, 0.68f, 0.72f, 0.5f), 0f, 0f, 0.6f, -1000f, 1.6f);
                return true;
            }
            if ((z.Tags & AugTag.FROST) != 0) return _pool.Draw(Look.Ground, at, Quaternion.identity, Flat(size * 1.1f), 1, new Vector4(0f, _time, 1.1f, fade), new Vector4(z.Radius, 0f, seed, 0f));
            if ((z.Tags & (AugTag.WATER | AugTag.PUDDLE)) != 0) return _pool.Draw(Look.Ground, at, Quaternion.identity, Flat(size), 1, new Vector4(2f, _time, 1f, fade), new Vector4(z.Radius, 0f, seed, 0.2f));
            if ((z.Tags & AugTag.SHOCK) != 0)
            {
                _pool.Draw(Look.Light, Up(z.Position, Floor), Quaternion.identity, Flat(size * 1.4f), 0, ShockLight * (0.35f * fade), new Vector4(z.Radius * 1.4f, 0f));
                return _pool.Draw(Look.Ground, at, Quaternion.identity, Flat(size * 1.1f), 1, new Vector4(7f, _time, 1f, fade), new Vector4(z.Radius, 0f));
            }
            return false;
        }

        // ---- events ----

        /// <summary>True when the event has its effect here: its grey mark is skipped. The stop, the shakes and the white of the bodies stay with the caller.</summary>
        public bool OnEvent(in GameplayEvent e)
        {
            if (!Ready || _world == null || _cam == null) return false;
            if (Lot3Event(e)) return true;
            var family = e.Tags & GameplayWorld.Families;
            switch (e.Kind)
            {
                case GameplayEventKind.Cast: return Cast(e, family);
                case GameplayEventKind.Hit:
                {
                    var t = e.Continuous ? null : Find(Thing.Shot, e.SubjectId);
                    if (family == AugTag.None && t != null) family = t.Tags & GameplayWorld.Families;
                    bool shot = t != null || !e.Continuous && (e.Tags & AugTag.PROJ) != 0 && (e.Tags & AugTag.EXPLO) == 0; // point-blank: it touched before its first image
                    if (!shot || family == AugTag.None) return false;
                    if (t != null) t.Touched = true;
                    if (t != null && (family & AugTag.SHOCK) != 0 && (family & (AugTag.FIRE | AugTag.FROST)) == 0) { Discharge(Feet(e.OtherId, e.Position), t.D, t.Copy ? 0.6f : 0.95f); return true; }
                    Land(family, Feet(e.OtherId, e.Position), Planar(e.Direction), t != null ? Growth(t.Radius) : 1f, false, t != null && (t.Shard || t.Spike));
                    return true;
                }
                case GameplayEventKind.ProjectileImpact:
                {
                    var t = Find(Thing.Shot, e.SubjectId);
                    if (family == AugTag.None && t != null) family = t.Tags & GameplayWorld.Families;
                    if (family == AugTag.None) return false;
                    if (t != null) t.Touched = true;
                    if (t != null && (family & AugTag.SHOCK) != 0 && (family & (AugTag.FIRE | AugTag.FROST)) == 0) { Discharge(e.Position, t.D, t.Copy ? 0.5f : 0.8f); return true; }
                    Land(family, e.Position, Planar(e.Direction), 0.75f * (t != null ? Growth(t.Radius) : 1f), true, t != null && (t.Shard || t.Spike));
                    return true;
                }
                case GameplayEventKind.Explosion when Find(Thing.Mirror, e.SubjectId) != null: return true; // a mirror breaks by itself, it hurts no one around
                case GameplayEventKind.Explosion when Find(Thing.Powder, e.SubjectId) != null: BlowPowder(e.SubjectId); return true;
                case GameplayEventKind.Explosion: return Blast(e, family);
                case GameplayEventKind.FuseLit: { ref var f = ref Add(Fx.Fuse, e.Position, Vector3.zero, Mathf.Max(0.05f, e.Amount), 1.1f); f.Tags = family; return true; }
                case GameplayEventKind.Blink when Find(Thing.Recall, e.SubjectId) != null:
                    RecallStrikes(e.SubjectId, e.Position, e.Position + Planar(e.Direction) * e.Amount); return true;
                case GameplayEventKind.LineStrike: return Line(e);
                case GameplayEventKind.SpellMoment: return Moment(e, family);
                case GameplayEventKind.StatusApplied: Laid(e, family); return true;
                case GameplayEventKind.StatusLock: Frozen(e.Position); return true;
                case GameplayEventKind.ElementalReaction: return React(e, family);
                case GameplayEventKind.ShadowStrike: case GameplayEventKind.ShadowBroken: case GameplayEventKind.ShadowCopy: ShadowEvent(e); return true;
            }
            return false;
        }

        // The hand opens: a small sign of the family where the spell leaves, so that one knows whose it is.
        bool Cast(in GameplayEvent e, AugTag family)
        {
            Vector3 d = Planar(e.Direction), hand = e.Position + d * 0.45f + Vector3.up * ShotHeight, foot = e.Position + d * 0.5f + Vector3.up * 0.12f;
            float y = e.Position.y;
            if ((family & AugTag.FIRE) != 0) { for (int i = 0; i < 6; i++) _motes.Emit(Mote.FireDrop, hand, d * _motes.Rand(1.5f, 4f) + _motes.Around(1f) * 1.4f, 0.13f, _motes.Rand(0.14f, 0.28f), Ember, 2.2f, 0f, 3f); }
            else if ((family & AugTag.FROST) != 0) Chips(foot + Vector3.up * 0.15f, d * 2.5f, 7, 0.12f);
            else if ((family & AugTag.SHOCK) != 0) Add(Fx.Spark, hand, d, 0.18f, 0.6f);
            else if ((family & AugTag.WATER) != 0) Drops(foot, d * 2f, 10, 2.6f, y);
            else if ((family & AugTag.STONE) != 0) Puffs(foot, d * 1.5f, 5, 0.6f, 0.5f);
            else if ((family & AugTag.WIND) != 0) { Puffs(foot, d * 1.2f, 4, 0.6f, 0.4f); Leaves(foot, d * 2f, 4); }
            else if ((family & AugTag.SHADOW) != 0) { for (int i = 0; i < 5; i++) _motes.Emit(Mote.InkDrop, hand, d * _motes.Rand(1f, 3f) + _motes.Around(1f), 0.14f, 0.35f, InkColor, 1.8f, 7f, 0f, y); }
            else return false;
            return true;
        }

        void Land(AugTag family, Vector3 feet, Vector3 d, float size, bool wall, bool ice)
        {
            if ((family & AugTag.FIRE) != 0) Add(Fx.FireHit, feet, d, FireLife, 0.76f * size).Extra = wall ? ShotHeight : 0f;
            else if ((family & AugTag.FROST) != 0) { Chips(Up(feet, ice ? 0.45f : ShotHeight), d * 1.8f, 12, 0.17f); Add(Fx.Frost, feet, d, 0.9f, 0.55f); }
            else if ((family & AugTag.SHOCK) != 0) Add(Fx.Spark, Up(feet, ShotHeight), d, 0.24f, 1.1f);
            else if ((family & AugTag.WATER) != 0) Add(Fx.Splash, feet, d, 0.7f, 0.7f);
            else if ((family & AugTag.STONE) != 0) { Puffs(Up(feet, 0.3f), d, 6, 0.7f, 0.6f); Grit(Up(feet, 0.4f), d * 1.5f, 8, 3f, feet.y); }
            else if ((family & AugTag.WIND) != 0) Add(Fx.Gust, feet, d, 0.35f, 0.8f);
            else if ((family & AugTag.SHADOW) != 0) InkBurst(Up(feet, ShotHeight), d, 9, feet.y);
        }

        // An area: its edge on the ground is the radius of the damage.
        bool Blast(in GameplayEvent e, AugTag family)
        {
            for (int i = 0; i < MaxFx; i++) // the fuse that led here, and the direct hit that this explosion replaces
                if (_fx[i].On && (_fx[i].Kind == Fx.Fuse && Planar2(_fx[i].P - e.Position).sqrMagnitude < 0.6f && _fx[i].T > 0.1f || _fx[i].Kind == Fx.FireHit && _fx[i].T <= 0.03f && Planar2(_fx[i].P - e.Position).sqrMagnitude < 1.5f))
                { _fx[i].On = false; if (_fx[i].Kind == Fx.FireHit) family |= AugTag.FIRE; }
            float r = Mathf.Max(0.3f, e.Amount);
            if ((family & AugTag.FIRE) != 0) Add(Fx.FireBlast, e.Position, Vector3.zero, BlastLife, r);
            else if ((family & AugTag.FROST) != 0) IceBlast(e.Position, r);
            else if ((family & AugTag.SHOCK) != 0) { ref var s = ref Add(Fx.Spark, Up(e.Position, 0.3f), Vector3.zero, 0.3f, r); s.Extra = r; }
            else if ((family & AugTag.WATER) != 0) Add(Fx.Splash, e.Position, Vector3.zero, 0.9f, r);
            else if ((family & AugTag.SHADOW) != 0) { ref var k = ref Add(Fx.InkMark, e.Position, Vector3.zero, 0.5f, r); k.Extra = 1f; InkBurst(Up(e.Position, 0.3f), Vector3.zero, 12, e.Position.y); }
            else if (HollowOf(e.Position) is var own && own != AugTag.None) HollowBurst(e.Position, r, own);
            else HollowBlast(e.Position, r);
            return true;
        }

        bool Moment(in GameplayEvent e, AugTag family)
        {
            var d = Planar(e.Direction);
            if ((family & AugTag.STONE) != 0) WallLands(e, d);
            else if ((family & AugTag.SHOCK) != 0) { if (Find(Thing.Shot, e.SubjectId) == null) Add(Fx.Spark, Up(e.Position, 0.15f), d, 0.26f, 1f); } // a turn of the zigzag draws itself
            else if ((family & AugTag.FROST) != 0) { if (Find(Thing.Mirror, e.SubjectId) != null) { Struck(e.SubjectId, e.Position, d); return true; } if (OwnsBlock(e.SubjectId)) BlockRises(e.Position); else SpikeBreaks(e, d); }
            else if ((family & AugTag.WATER) != 0) WaveHits(e.Position, d);
            else if ((family & AugTag.WIND) != 0) { Add(Fx.Gust, e.Position, d, 0.45f, 1.3f); Leaves(Up(e.Position, 0.5f), d * 5f, 6); Roll(e.Position, 0.3f, 8, 3.6f, 0.75f, Billow(0.6f), 0.5f); Rubble(false, Up(e.Position, 0.2f), d, 5, 3.6f, 0.12f, e.Position.y); Kick(d, 0.45f); } // it lets go of someone
            else if ((family & AugTag.SHADOW) != 0) InkHits(e.Position, d);
            else if ((family & AugTag.FIRE) != 0) { if (Find(Thing.Powder, e.SubjectId) != null) return true; if (Find(Thing.Jet, e.SubjectId) is Track { Copy: true }) SmallJetLands(e.Position); else JetLands(e.Position); }
            else return false;
            return true;
        }

        bool OwnsBlock(int id)
        {
            for (int i = 0; i < _world.IceBlocks.Count; i++) if (_world.IceBlocks[i].Id == id) return true;
            return false;
        }

        bool React(in GameplayEvent e, AugTag family)
        {
            if (family == AugTag.None && (e.Tags & AugTag.STEAM) == 0) return false;
            if ((family & AugTag.FIRE) != 0) Add(Fx.FireHit, e.Position, Vector3.forward, FireLife, 0.9f);
            if ((family & AugTag.FROST) != 0) { Add(Fx.IceBreak, e.Position, Vector3.zero, 0.7f, 0.95f).Extra = 7f; Chips(Up(e.Position, 0.8f), Vector3.zero, 14, 0.18f); }
            if ((family & AugTag.SHOCK) != 0) Add(Fx.Spark, Up(e.Position, 0.9f), Vector3.zero, 0.34f, 1.7f);
            if ((family & AugTag.WATER) != 0 || (e.Tags & AugTag.STEAM) != 0)
            {
                Add(Fx.Splash, e.Position, Vector3.zero, 0.6f, 0.9f);
                for (int i = 0; i < 6; i++) _motes.Emit(Mote.Dust, Up(e.Position, 0.6f) + _motes.Around(0.6f) * 0.4f, _motes.Around(1f) + Vector3.up * 0.6f, 0.7f, 0.8f, new Color(0.7f, 0.78f, 0.8f, 0.5f), 0f, 0f, 1.5f, -1000f, 1.7f);
            }
            return true;
        }

        Vector3 Feet(int id, Vector3 otherwise) { var p = _world.GetPlayer(id); return p != null ? p.Position : otherwise; }

        // ---- small things shared by the families ----

        /// <summary>Dust of the floor.</summary>
        void Puffs(Vector3 p, Vector3 v, int n, float size, float spread)
        {
            for (int i = 0; i < n; i++) _motes.Emit(Mote.Dust, p + _motes.Around(0.2f) * spread * 0.4f, v * _motes.Rand(0.4f, 1f) + _motes.Around(0.7f) * spread * 1.6f, size * _motes.Rand(0.7f, 1.3f), _motes.Rand(0.45f, 0.85f), Dust(0.75f, 1.1f), 0f, 0f, 3.2f, -1000f, 1.8f);
        }

        void Grit(Vector3 p, Vector3 v, int n, float force, float floor)
        {
            for (int i = 0; i < n; i++) _motes.Emit(Mote.Grit, p + _motes.Around(0.4f) * 0.25f, v * _motes.Rand(0.4f, 1.2f) + _motes.Around(1.5f) * force * _motes.Rand(0.4f, 1f), _motes.Rand(0.09f, 0.20f), _motes.Rand(0.5f, 0.95f), Dust(1f, _motes.Rand(0.55f, 0.95f)), 0f, 13f, 0f, floor + 0.05f);
        }

        void Leaves(Vector3 p, Vector3 v, int n)
        {
            for (int i = 0; i < n; i++) _motes.Emit(Mote.Leaf, p + _motes.Around(0.6f) * 0.4f, v * _motes.Rand(0.4f, 1f) + _motes.Around(1.4f) * 1.5f, _motes.Rand(0.17f, 0.25f), _motes.Rand(0.6f, 1.1f), LeafColor(i), 0f, 1.2f, 1.6f);
        }

        static Color LeafColor(int i) => i % 3 == 0 ? new Color(0.42f, 0.13f, 0.03f, 1f) : i % 3 == 1 ? new Color(0.30f, 0.24f, 0.04f, 1f) : new Color(0.11f, 0.17f, 0.045f, 1f);

        // ---- helpers ----

        /// <summary>Drawn size of a shot against the one the drawing was made for (0.25 m).</summary>
        static float Growth(float radius) => Mathf.Clamp(Mathf.Sqrt(Mathf.Max(radius, 0.05f) / 0.25f), 0.75f, 1.8f);
        static Vector3 Up(Vector3 p, float y) { p.y += y; return p; }
        static Vector3 Flat(float size) => new Vector3(size, 1f, size);
        static Vector3 Side(Vector3 d) => new Vector3(d.z, 0f, -d.x);
        static Vector3 Planar2(Vector3 v) { v.y = 0f; return v; }
        static Vector3 Planar(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }
        static Quaternion Along(Vector3 d) => Quaternion.LookRotation(d, Vector3.up);

        /// <summary>A quad whose X lies along <paramref name="x"/> and that faces the eye.</summary>
        Quaternion Facing(Vector3 at, Vector3 x)
        {
            var f = at - _eye;
            f -= x * Vector3.Dot(f, x);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.Cross(x, Vector3.up);
            f.Normalize();
            var up = Vector3.Cross(f, x);
            return up.y >= 0f ? Quaternion.LookRotation(f, up) : Quaternion.LookRotation(-f, -up);
        }

        Quaternion FacingEye(Vector3 at) => Facing(at, _cam.transform.right);
        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
    }
}
