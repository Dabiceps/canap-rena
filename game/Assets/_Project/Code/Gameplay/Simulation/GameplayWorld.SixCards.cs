using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The six cards of the ball (Semis, Pluie, Satellites, Avalanche, Laisse, Fusion) on the spells that are not shots. Each one is read from the stats of the carrier
    /// and acts on the object of the spell (its state, its shape's SpawnChild), never on a pair of spell and card.
    /// </summary>
    public sealed partial class GameplayWorld
    {
        const string SowId = "AUG_PROJ_SOW", RainId = "AUG_PROJ_RAIN", AvalancheId = "AUG_PROJ_AVALANCHE", LeashId = "AUG_PROJ_LEASH", FusionId = "AUG_PROJ_FUSION", SatellitesId = "AUG_PROJ_SATELLITES";

        /// <summary>True when the carrier holds the card; <paramref name="bit"/> is its mark in a lineage.</summary>
        bool BuildCard(PlayerSimulation owner, Carrier carrier, string id, out ulong bit)
        {
            bit = 0UL;
            var loadout = owner.Kit.Loadout(carrier);
            if (loadout == null) return false;
            var all = loadout.Instances;
            for (int i = 0; i < all.Count; i++) if (all[i].Definition.id == id) { bit = all[i].Bit; return true; }
            return false;
        }

        /// <summary>Avalanche: how much of its starting size an object gains over <paramref name="travel"/> metres (0 without the card). It stops at three times its size.</summary>
        float GrowStep(PlayerSimulation owner, Carrier carrier, AugTag tags, float travel)
            => Mathf.Max(0f, owner.Kit.Stats(carrier).Get(StatIds.AvalancheGrowth, tags | AugTag.PROJ)) * travel;

        /// <summary>Laisse: the object turns by the angle its caster turns the aim (360 degrees per second at most), as the shot does.</summary>
        void LeashSteer(PlayerSimulation owner, Carrier carrier, AugTag tags, ref float yaw, ref bool started, ref Vector3 direction, float dt)
        {
            float turn = LeashTurn(owner, carrier, tags, ref yaw, ref started, dt);
            if (turn != 0f) direction = Quaternion.AngleAxis(turn, Vector3.up) * direction;
        }

        /// <summary>Degrees the aim of the caster has turned since the last step (0 without the card).</summary>
        float LeashTurn(PlayerSimulation owner, Carrier carrier, AugTag tags, ref float yaw, ref bool started, float dt)
        {
            if (owner.Kit.Stats(carrier).Get(StatIds.Leash, tags | AugTag.PROJ) <= 0.5f) return 0f;
            Vector3 aim = PlayerSimulation.Planar(owner.Aim);
            if (aim.sqrMagnitude < Epsilon) return 0f;
            float now = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            if (!started) { started = true; yaw = now; return 0f; }
            float turn = Mathf.Clamp(Mathf.DeltaAngle(yaw, now), -360f * dt, 360f * dt);
            yaw += turn;
            return Mathf.Abs(turn) < 1e-3f ? 0f : turn;
        }

        /// <summary>Semis on an object that moves or strikes along a way: a small copy of the spell every 2 m, left then right. A seed does not sow.</summary>
        void SowAlong(PlayerSimulation owner, Carrier carrier, AugTag tags, ref float carry, ref int count, float travel, Vector3 position, Vector3 direction, int launch, ulong lineage, float scale, float damage)
        {
            if (launch == 0 || !BuildCard(owner, carrier, SowId, out ulong bit) || (lineage & bit) != 0UL) return;
            float step = Mathf.Max(0.5f, owner.Kit.Stats(carrier).Get(StatIds.SowEvery, tags | AugTag.PROJ));
            carry += travel;
            while (carry >= step)
            {
                carry -= step;
                float side = count++ % 2 == 0 ? 90f : -90f;
                bool before = _sowing;
                _sowing = true;
                Spawn(new SpawnRequest
                {
                    OwnerId = owner.Id, Carrier = carrier, Kind = OffensiveKind.Projectile, Tags = tags | AugTag.PROJ, Generation = 1, Position = position,
                    Direction = Quaternion.AngleAxis(side, Vector3.up) * direction, Damage = damage * 0.5f, CopyFactor = 0.5f, CopyTurn = side,
                    Lineage = lineage | bit, Scale = scale * 0.65f, ScaleToMother = 0.65f, LaunchId = launch,
                });
                _sowing = before;
            }
        }

        // ---- The same six on an object of a spell (LotObject): each spell says in its own step when it travels, waits or turns ----

        /// <summary>The copy being made falls or springs at the very place of the request (a drop, a satellite, a twin); it is a seed left on the way.</summary>
        bool _dropping, _sowing;

        /// <summary>What stands still grows and sows with the time it waits: a second is worth that many metres.</summary>
        const float WaitGrowth = 1.8f, WaitSowing = 1.6f;
        const float StandingOrbitSpeed = 130f; // degrees per second: a plate or a shadow can still be read

        float LotTurn(PlayerSimulation owner, LotObject o, float dt) => LeashTurn(owner, o.Carrier, o.Tags, ref o.LeashYaw, ref o.LeashStarted, dt);

        bool LeashHeld(PlayerSimulation owner, LotObject o) => owner.Kit.Stats(o.Carrier).Get(StatIds.Leash, o.Tags | AugTag.PROJ) > 0.5f;

        bool Orbits(PlayerSimulation owner, LotObject o) => BuildCard(owner, o.Carrier, SatellitesId, out _);

        void LotSow(PlayerSimulation owner, LotObject o, float travel)
            => SowAlong(owner, o.Carrier, o.Tags, ref o.SowCarry, ref o.SowCount, travel, o.Position, o.Direction, o.Launch, o.Lineage, o.Scale, o.Damage);

        void LotGrow(PlayerSimulation owner, LotObject o, float travel, float most = AvalancheMaxGrowth)
        {
            float grow = GrowStep(owner, o.Carrier, o.Tags, travel);
            if (grow <= 0f) return;
            if (o.StartSize <= 0f) o.StartSize = o.Size;
            float cap = o.StartSize * most;
            if (o.Size < cap) o.Size = Mathf.Min(cap, o.Size + o.StartSize * grow);
        }

        /// <summary>What Avalanche or Fusion made bigger pushes harder: twice at most.</summary>
        static float Heavy(LotObject o) => o.StartSize > 0f ? Mathf.Clamp(o.Size / o.StartSize, 1f, 2f) : 1f;

        /// <summary>It goes round its caster by this angle, unless there is no ground there.</summary>
        void TurnAround(PlayerSimulation owner, LotObject o, float degrees, bool turned)
        {
            if (degrees == 0f) return;
            var by = Quaternion.AngleAxis(degrees, Vector3.up);
            Vector3 at = owner.Position + by * PlayerSimulation.Planar(o.Position - owner.Position);
            at.y = o.Position.y;
            if (CanStand(ref at)) o.Position = at;
            if (!turned) return;
            o.Direction = by * o.Direction;
            if (o is ShadowState s) s.Axis = by * s.Axis;
        }

        /// <summary>The strong moment of an object whose blow is already shown by its own event: the cards act, nothing more is drawn.</summary>
        void QuietMoment(LotObject o, int targetId, Vector3 at, Vector3 dir, float damage)
        {
            var owner = GetPlayer(o.OwnerId);
            _inMoment = true;
            DispatchCarrierImpact(owner, o.Carrier, o.Tags, o.Id, targetId, at, dir, damage, o.Generation, o.Launch, o.Lineage, o.Scale);
            _inMoment = false;
            if (owner != null && CardOn(owner.Kit.Loadout(o.Carrier), SpellMagnetId)) MagnetMoment(owner, targetId, at);
        }

        // ---- Satellites and Fusion on a spell with nothing to orbit or to meet: a small ball of its matter that holds a small copy of the spell ----

        readonly List<CardOrbState> _cardOrbs = new List<CardOrbState>(8);
        public IReadOnlyList<CardOrbState> CardOrbs => _cardOrbs;
        const float CardOrbRadius = 0.28f, SatelliteTouch = 0.35f, TwinAside = 1.5f, TwinSpeed = 26f, TwinSwell = 1.3f, TwinLongest = 1.2f, TwinWait = 0.08f;
        const int SatelliteCount = 3;

        /// <summary>At the cast. Satellites: three small copies turn around the caster, each goes off on whoever it touches, all leave at the next cast. Fusion: a twin is born beside the spell and joins it.</summary>
        void CardOrbsAtCast(PlayerSimulation caster, Carrier carrier, AugTag tags, SpellShape shape, Vector3 aim, float amount, int launch, int subjectId)
        {
            if (_sosieCopying) return;
            aim = Flat(aim, caster.Facing);
            if (shape != null && shape.MakesChildren && !shape.OrbitsItself && BuildCard(caster, carrier, SatellitesId, out ulong bit))
            {
                for (int i = 0; i < _cardOrbs.Count; i++)
                {
                    var o = _cardOrbs[i];
                    if (o.Twin || o.OwnerId != caster.Id || o.Carrier != carrier) continue;
                    _cardOrbs.RemoveAt(i--);
                    GoOff(caster, o, aim);
                }
                for (int i = 0; i < SatelliteCount; i++)
                {
                    var o = NewCardOrb(caster, carrier, tags, caster.Position, aim, amount, launch, bit);
                    o.Angle = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg + 360f / SatelliteCount * i;
                    o.Remaining = OrbitSeconds;
                    PlaceSatellite(caster, o);
                }
            }
            if (BuildCard(caster, carrier, FusionId, out bit))
            {
                var twin = NewCardOrb(caster, carrier, tags, caster.Position + new Vector3(aim.z, 0f, -aim.x) * TwinAside, aim, amount, launch, bit);
                twin.Twin = true;
                twin.MotherId = subjectId;
                twin.Remaining = TwinLongest;
            }
        }

        CardOrbState NewCardOrb(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 at, Vector3 dir, float amount, int launch, ulong bit)
        {
            var o = new CardOrbState
            {
                Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = at, Direction = dir, Generation = 1, Launch = launch, Lineage = bit,
                Scale = 0.65f, Damage = amount * 0.5f, Radius = CardOrbRadius,
            };
            _cardOrbs.Add(o);
            return o;
        }

        static void PlaceSatellite(PlayerSimulation owner, CardOrbState o)
        {
            o.Direction = Quaternion.AngleAxis(o.Angle, Vector3.up) * Vector3.forward;
            o.Position = owner.Position + o.Direction * (OrbitRadius + o.Radius);
        }

        /// <summary>It opens: the small copy of the spell is made there.</summary>
        void GoOff(PlayerSimulation owner, CardOrbState o, Vector3 dir)
        {
            bool before = _dropping;
            _dropping = true;
            Spawn(new SpawnRequest
            {
                OwnerId = owner.Id, Carrier = o.Carrier, Kind = OffensiveKind.Projectile, Tags = o.Tags | AugTag.PROJ, Generation = 1, Position = o.Position, Direction = dir,
                Damage = o.Damage, CopyFactor = 0.5f, Lineage = o.Lineage, Scale = o.Scale, ScaleToMother = 0.65f, LaunchId = o.Launch,
            });
            _dropping = before;
        }

        void StepCardOrbs(float dt)
        {
            int count = _cardOrbs.Count;
            for (int i = 0; i < count && i < _cardOrbs.Count; i++)
            {
                var o = _cardOrbs[i];
                if (LotOwnerGone(o)) { _cardOrbs.RemoveAt(i--); count--; continue; }
                var owner = GetPlayer(o.OwnerId);
                o.Age += dt;
                o.Remaining -= dt;
                if (o.Twin)
                {
                    bool there = PlaceOf(o.MotherId, out Vector3 mother);
                    if (there && o.Remaining > Epsilon)
                    {
                        if (o.Age < TwinWait) continue;
                        Vector3 to = PlayerSimulation.Planar(mother - o.Position);
                        float step = TwinSpeed * dt;
                        if (to.magnitude > step + 0.2f) { o.Position += to.normalized * step; o.Position = new Vector3(o.Position.x, mother.y, o.Position.z); continue; }
                        _cardOrbs.RemoveAt(i--); count--;
                        Swallow(o);
                        continue;
                    }
                    _cardOrbs.RemoveAt(i--); count--;
                    GoOff(owner, o, o.Direction); // the spell is already gone: the twin does it again, small
                    continue;
                }
                o.Angle = Mathf.Repeat(o.Angle + OrbitDegreesPerSecond * dt, 360f);
                PlaceSatellite(owner, o);
                bool touched = NearestAround(o.OwnerId, o.Position, o.Radius + SatelliteTouch) != null;
                if (!touched && o.Remaining > Epsilon) continue;
                _cardOrbs.RemoveAt(i--); count--;
                GoOff(owner, o, touched ? o.Direction : Flat(owner.Aim, owner.Facing));
            }
        }

        LotObject AnyLot(int id) => LotById(id) ?? ById(_iceBlocks, id) ?? ById(_jets, id) ?? ById(_recalls, id) ?? ById(_powder, id) ?? ById(_mirrors, id) ?? ById(_shadows, id);

        /// <summary>Where an object of a spell is now. False when it is over.</summary>
        bool PlaceOf(int id, out Vector3 at)
        {
            at = Vector3.zero;
            var p = FindProjectile(id);
            if (p != null && p.Alive) { at = p.Position; return true; }
            for (int i = 0; i < _tornadoes.Count; i++) if (_tornadoes[i].Id == id) { at = _tornadoes[i].Position; return true; }
            for (int i = 0; i < _waves.Count; i++) if (_waves[i].Id == id) { at = _waves[i].Position; return true; }
            for (int i = 0; i < _walls.Count; i++) if (_walls[i].Id == id) { at = _walls[i].Center; return true; }
            for (int i = 0; i < _lines.Count; i++) if (_lines[i].Launch == id && _lines[i].Generation == 0) { at = _lines[i].From + _lines[i].Direction * Mathf.Min(1f, _lines[i].Length); return true; }
            var o = AnyLot(id);
            if (o == null || o is WindShiftState w && w.Blown) return false;
            at = o is RecallState r ? r.Spark : o is PowderTrailState t ? t.Points[t.Points.Count - 1] : o.Position;
            return true;
        }

        /// <summary>The twin has joined the spell: it is bigger and hits harder.</summary>
        void Swallow(CardOrbState twin)
        {
            int id = twin.MotherId;
            float more = twin.Damage * 0.5f;
            var p = FindProjectile(id);
            if (p != null) { p.Radius *= TwinSwell; p.StartRadius *= TwinSwell; p.Damage += more; p.Fused++; return; }
            for (int i = 0; i < _tornadoes.Count; i++) if (_tornadoes[i].Id == id) { var w = _tornadoes[i]; w.CoreRadius *= TwinSwell; w.PullRadius *= TwinSwell; w.StartCore *= TwinSwell; w.StartPull *= TwinSwell; w.Damage += more; w.Fused++; return; }
            for (int i = 0; i < _waves.Count; i++) if (_waves[i].Id == id) { var w = _waves[i]; w.HalfWidth *= TwinSwell; w.StartHalf *= TwinSwell; w.Damage += more; w.Fused++; return; }
            for (int i = 0; i < _walls.Count; i++) if (_walls[i].Id == id) { _walls[i].Reach *= TwinSwell; _walls[i].Damage += more; return; }
            for (int i = 0; i < _lines.Count; i++) if (_lines[i].Launch == id && _lines[i].Generation == 0) { _lines[i].HalfWidth *= TwinSwell; _lines[i].Damage += more; return; }
            var o = AnyLot(id);
            if (o == null) return;
            if (o.StartSize <= 0f) o.StartSize = o.Size;
            o.Size *= TwinSwell;
            o.Absorb(twin.Damage, o is LoneShadow lone ? lone.Share * 0.5f : o is ShadowState s ? s.Share * 0.5f : 0f);
            o.Fused++;
        }

        void FuseLots()
        {
            Fuse(_snares); Fuse(_sliders); Fuse(_sosies); Fuse(_smallBlocks); Fuse(_smallJets); Fuse(_shadows); Fuse(_mirrors); Fuse(_rolls); Fuse(_lateShadows);
            for (int i = 0; i < _waves.Count; i++)
            {
                var a = _waves[i];
                var owner = GetPlayer(a.OwnerId);
                if (owner == null || a.Fused >= 3 || a.Age < 0.35f || !BuildCard(owner, a.Carrier, FusionId, out _)) continue;
                for (int j = i + 1; j < _waves.Count; j++)
                {
                    var b = _waves[j];
                    if (b.Generation == 0 || b.OwnerId != a.OwnerId || b.Carrier != a.Carrier || b.Age < 0.35f || PlayerSimulation.Planar(a.Position - b.Position).magnitude > (a.HalfWidth + b.HalfWidth) * 0.6f) continue;
                    a.HalfWidth *= TwinSwell; a.StartHalf *= TwinSwell; a.Damage += b.Damage * 0.5f; a.Remaining = Mathf.Max(a.Remaining, b.Remaining); a.Fused++;
                    _waves.RemoveAt(j);
                    break;
                }
            }
        }

        /// <summary>Fusion: two objects of the same spell and the same caster that touch make one, bigger. Only a copy is swallowed: the first one of a cast never disappears.</summary>
        void Fuse<T>(List<T> all) where T : LotObject
        {
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i];
                var owner = GetPlayer(a.OwnerId);
                if (owner == null || a.Fused >= 3 || a.Age < 0.35f || !BuildCard(owner, a.Carrier, FusionId, out _)) continue;
                for (int j = 0; j < all.Count; j++)
                {
                    var b = all[j];
                    if (b == a || b.Generation == 0 || a.Generation > 0 && j < i || b.OwnerId != a.OwnerId || b.Carrier != a.Carrier || b.Age < 0.35f) continue;
                    if (PlayerSimulation.Planar(a.Position - b.Position).magnitude > a.Body + b.Body) continue;
                    if (a.StartSize <= 0f) a.StartSize = a.Size;
                    a.Size *= TwinSwell;
                    a.Absorb(b.Damage, b is LoneShadow lone ? lone.Share : b is ShadowState s ? s.Share : 0f);
                    a.Fused += b.Fused + 1;
                    all.RemoveAt(j);
                    if (j < i) i--;
                    break;
                }
            }
        }
    }

    /// <summary>A small ball that holds a small copy of a spell: a satellite of its caster, or the twin that joins the spell (Fusion).</summary>
    public sealed class CardOrbState : LotObject
    {
        public float Radius, Remaining;
        public bool Twin;
        public float Angle;
        internal int MotherId;
    }
}
