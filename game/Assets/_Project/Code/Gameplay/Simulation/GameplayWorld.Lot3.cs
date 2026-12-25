using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>What every object of the third lot carries (coordination/sessions/sorts-lot3.md): who made it, and its place in the cast of BUILDS.md.</summary>
    public abstract class LotObject
    {
        public int Id, OwnerId;
        public Carrier Carrier;
        public AugTag Tags;
        public Vector3 Position, Direction;
        /// <summary>0 = the first one of the cast, 1 and more = the copy of a card.</summary>
        public int Generation;
        public int Launch;
        public ulong Lineage;
        /// <summary>Size relative to the first one of the cast.</summary>
        public float Scale = 1f;
        /// <summary>Seconds since it was born.</summary>
        public float Age;
        public float Damage, Knockback;
        /// <summary>Fusion: how many it has swallowed (3 at most).</summary>
        public int Fused;
        internal float SowCarry = 1.6f, LeashYaw, StartSize; // the first seed falls almost at once: some of them live for a moment only
        internal int SowCount;
        internal bool LeashStarted;
        /// <summary>What Avalanche and Fusion make bigger: the measure this spell is read by.</summary>
        internal virtual float Size { get => 1f; set { } }
        /// <summary>Half of its width on the ground: two of them touch at the sum.</summary>
        internal virtual float Body => 0.5f;
        /// <summary>Fusion: what it takes from the one it swallows, besides the size.</summary>
        internal virtual void Absorb(float damage, float share) => Damage += damage * 0.5f;
    }

    /// <summary>A shadow standing on its own: it blocks nobody, one blow breaks it.</summary>
    public abstract class LoneShadow : LotObject
    {
        public Vector3 Facing;
        public float Radius, Remaining;
        /// <summary>Share of the damage of its caster.</summary>
        public float Share;
        internal bool Broken;
        internal override float Size { get => Radius; set => Radius = value; }
        internal override void Absorb(float damage, float share) { base.Absorb(damage, share); Share += share * 0.5f; }
    }

    public sealed partial class GameplayWorld
    {
        struct LotEcho { public float Left; public SpawnRequest Request; }

        readonly List<LotEcho> _lotEchoes = new List<LotEcho>(8);
        readonly List<LotObject> _newborns = new List<LotObject>(8);
        /// <summary>The copy being made is an echo: it is born at the very place of the first.</summary>
        bool _echoing;

        // ---- Birth ----

        /// <summary>The first object of a cast (between BeginSpell and EndSpell): it names the cast.</summary>
        T CastLot<T>(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 at, Vector3 dir, T o) where T : LotObject
        {
            FillLot(caster, carrier, tags, at, dir, o);
            o.Launch = o.Id;
            _spellLaunch = o.Id;
            o.Damage = caster.Kit.Stats(carrier).Get(StatIds.SpellDamage, tags) * _castFactor;
            return o;
        }

        /// <summary>The same spell, smaller, made by a card. It has its family and every card of its carrier; its own OnCast runs at the next step.</summary>
        T ChildLot<T>(PlayerSimulation owner, in SpawnRequest r, Vector3 at, Vector3 dir, T o) where T : LotObject
        {
            FillLot(owner, r.Carrier, AugTag.PROJ | (owner.Kit.Spell(Carriers.SpellSlot(r.Carrier))?.element ?? AugTag.None), at, dir, o);
            o.Launch = r.LaunchId;
            o.Lineage = r.Lineage;
            o.Scale = r.Scale > 0f ? r.Scale : 1f;
            o.Generation = Mathf.Max(1, r.Generation);
            o.Damage = Mathf.Min(r.Damage, owner.Tuning.maxHitDamage);
            _newborns.Add(o);
            return o;
        }

        /// <summary>A child of a spell of the first lots: as <see cref="ChildLot{T}"/>, and an echo finds where it was made.</summary>
        T StandingChild<T>(PlayerSimulation owner, in SpawnRequest r, Vector3 at, Vector3 dir, T o) where T : LotObject
        {
            ChildLot(owner, in r, at, dir, o);
            RememberStanding(o.Id, owner, o.Carrier, o.Tags, o.Position, o.Direction, o.Damage, o.Scale, o.Launch, o.Lineage, 1);
            return o;
        }

        void FillLot(PlayerSimulation owner, Carrier carrier, AugTag tags, Vector3 at, Vector3 dir, LotObject o)
        {
            var stats = owner.Kit.Stats(carrier);
            o.Id = NextObjectId(); o.OwnerId = owner.Id; o.Carrier = carrier; o.Tags = tags; o.Position = at; o.Direction = Flat(dir, owner.Facing);
            o.Knockback = stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags);
        }

        static Vector3 Flat(Vector3 v, Vector3 otherwise)
        {
            v = PlayerSimulation.Planar(v);
            return v.sqrMagnitude > Epsilon ? v.normalized : otherwise;
        }

        /// <summary>Where a copy is born: at the place of the first (echo), beside it in front of the caster (a fan at the cast), or around the strong moment.</summary>
        Vector3 ChildPlace(in SpawnRequest r, float castReach, float around)
        {
            if (_echoing || _dropping) return r.Position;
            Vector3 dir = PlayerSimulation.Planar(r.Direction).normalized;
            return r.Position + dir * (_impacting == 0 && r.Generation == 1 && !_sowing ? castReach : around);
        }

        /// <summary>The last standing place on the way from a to b.</summary>
        Vector3 StandingPlace(Vector3 from, Vector3 to)
        {
            Vector3 way = PlayerSimulation.Planar(to - from), best = from;
            int n = Mathf.Max(1, Mathf.CeilToInt(way.magnitude / 0.25f));
            for (int i = 1; i <= n; i++)
            {
                Vector3 at = from + way * ((float)i / n);
                at.y = best.y;
                if (LineBlocked(at)) break;
                if (CanStand(ref at)) best = at;
            }
            return best;
        }

        /// <summary>The size of a spell object: its cards for the first one, the bare spell times its scale for a copy (like the shots).</summary>
        float LotRadius(PlayerSimulation owner, Carrier carrier, AugTag tags, LotObject o)
        {
            var stats = owner.Kit.Stats(carrier);
            return (o.Generation > 0 ? stats.GetBase(StatIds.SpellRadius) * o.Scale : stats.Get(StatIds.SpellRadius, tags));
        }

        int LotBounces(PlayerSimulation owner, LotObject o) => Mathf.Max(0, Mathf.RoundToInt(owner.Kit.Stats(o.Carrier).Get(StatIds.Bounces, o.Tags | AugTag.PROJ)));

        // ---- What they do ----

        /// <summary>A hit of the spell, counted in its cast. A parry stops it. False when it did not touch.</summary>
        bool LotBlow(LotObject o, PlayerSimulation target, float damage, float knockback, Vector3 dir)
        {
            var owner = GetPlayer(o.OwnerId);
            if (target.IsParrying && !target.IsInvulnerable) { target.ParrySucceeded(owner, o.Tags, o.Id); return false; }
            return ApplyHit(owner, target, new HitInfo
            {
                AttackerId = owner.Id, SubjectId = o.Id, Carrier = o.Carrier, Tags = o.Tags, Generation = o.Generation, LaunchId = o.Launch,
                Damage = Mathf.Min(damage, owner.Tuning.maxHitDamage), Knockback = knockback * Heavy(o), Direction = dir,
            });
        }

        void LotMoment(LotObject o, int targetId, Vector3 at, Vector3 dir, float damage, float shown = 1f)
            => StrongMoment(GetPlayer(o.OwnerId), o.Carrier, o.Tags, o.Id, targetId, at, dir, damage, shown, null, o.Generation, AugTag.None, o.Launch, o.Lineage, o.Scale);

        /// <summary>Tête chercheuse, in degrees per second: 0 without the card.</summary>
        static float LotSeek(PlayerSimulation owner, LotObject o) => owner == null ? 0f : Mathf.Max(0f, owner.Kit.Stats(o.Carrier).Get(StatIds.SeekTurnRate, o.Tags | AugTag.PROJ));

        /// <summary>The strong moment of a spell without a blow of its own: the nearest one around feels it (no damage: the family, and what the cards add).</summary>
        PlayerSimulation LotTouch(LotObject o, Vector3 at, float reach, Vector3 dir)
        {
            var near = NearestAround(o.OwnerId, at, reach);
            if (near == null) return null;
            if (near.IsParrying && !near.IsInvulnerable) { near.ParrySucceeded(GetPlayer(o.OwnerId), o.Tags, o.Id); return null; }
            return LotBlow(o, near, 0f, 0f, dir) ? near : null;
        }

        bool LotOwnerGone(LotObject o)
        {
            var owner = GetPlayer(o.OwnerId);
            return owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive;
        }

        /// <summary>The nearest one the caster can touch around a place, null if none.</summary>
        PlayerSimulation NearestAround(int ownerId, Vector3 at, float reach)
        {
            var best = NearestEnemy(ownerId, at);
            return best != null && PlayerSimulation.Planar(best.Position - at).magnitude <= reach ? best : null;
        }

        // ---- The hooks of the shared files ----

        void StepLot3(float dt)
        {
            for (int i = 0; i < _players.Count; i++) { _players[i].CarrySpeed = 1f; _players[i].Lifted = false; }
            BirthsOfLot3();
            StepLotEchoes(dt);
            StepSnares(dt);
            StepSliders(dt);
            StepWindShifts(dt);
            StepSosies(dt);
            StepChunks(dt);
            StepSurfs(dt);
            StepLateShadows(dt);
            StepRolls(dt);
            StepCardOrbs(dt);
            FuseLots();
        }

        void ClearLot3()
        {
            _lotEchoes.Clear(); _newborns.Clear();
            _snares.Clear(); _sliders.Clear(); _windShifts.Clear(); _sosies.Clear(); _chunks.Clear(); _surfs.Clear(); _rolls.Clear();
            _lateShadows.Clear(); _pasts.Clear(); _cardOrbs.Clear();
            Tilt = Vector3.zero;
            for (int i = 0; i < _players.Count; i++) { _players[i].CarrySpeed = 1f; _players[i].Lifted = false; }
        }

        /// <summary>A copy asks the cards it has not met yet for what they do at a cast, like a child of the fireball.</summary>
        void BirthsOfLot3()
        {
            int n = _newborns.Count;
            for (int i = 0; i < n; i++)
            {
                var o = _newborns[i];
                if (LotOwnerGone(o)) continue;
                Trigger(GetPlayer(o.OwnerId), TriggerKind.OnCast, o.Carrier, new TriggerArgs
                {
                    SubjectTags = o.Tags, SubjectId = o.Id, TargetId = -1, Generation = o.Generation, Position = o.Position, Direction = o.Direction, Amount = o.Damage,
                    Lineage = o.Lineage, Scale = o.Scale, LaunchId = o.Launch,
                });
            }
            _newborns.RemoveRange(0, n);
        }

        /// <summary>Objects of this cast alive now (they count in its 40).</summary>
        int LiveInLot3(int launch)
        {
            int n = Alive(_snares, launch) + Alive(_sliders, launch) + Alive(_windShifts, launch) + Alive(_sosies, launch) + Alive(_chunks, launch)
                + Alive(_surfs, launch) + Alive(_lateShadows, launch) + Alive(_rolls, launch) + Alive(_cardOrbs, launch)
                + Alive(_iceBlocks, launch) + Alive(_smallBlocks, launch) + Alive(_jets, launch) + Alive(_smallJets, launch) + Alive(_recalls, launch)
                + Alive(_powder, launch) + Alive(_mirrors, launch) + Alive(_shadows, launch);
            for (int i = 0; i < _lotEchoes.Count; i++) if (_lotEchoes[i].Request.LaunchId == launch) n++;
            return n;
        }

        static int Alive<T>(List<T> all, int launch) where T : LotObject
        {
            int n = 0;
            for (int i = 0; i < all.Count; i++) if (all[i].Launch == launch) n++;
            return n;
        }

        LotObject LotById(int id) => ById(_snares, id) ?? ById(_sliders, id) ?? ById(_windShifts, id) ?? ById(_sosies, id) ?? ById(_chunks, id) ?? ById(_surfs, id) ?? ById(_lateShadows, id) ?? ById(_rolls, id);

        static LotObject ById<T>(List<T> all, int id) where T : LotObject
        {
            for (int i = 0; i < all.Count; i++) if (all[i].Id == id) return all[i];
            return null;
        }

        /// <summary>Écho on a spell of this lot: the whole spell again, from where the first one was born. False when the subject is not one of ours.</summary>
        bool EchoLot3(PlayerSimulation owner, int subjectId, float delay, float factor, ulong lineage)
        {
            var o = LotById(subjectId);
            if (o == null || owner == null || delay <= 0f || factor <= 0f) return false;
            if (o.Scale < PlayerTuning.MinScale - 1e-4f || LiveInLaunch(o.Launch) >= owner.Tuning.maxObjectsPerLaunch) return true;
            _lotEchoes.Add(new LotEcho
            {
                Left = delay,
                Request = new SpawnRequest
                {
                    OwnerId = owner.Id, Kind = OffensiveKind.Projectile, Carrier = o.Carrier, Tags = o.Tags, Generation = o.Generation + 1, Position = o.Position,
                    Direction = o.Direction, Damage = o.Damage * factor, CopyFactor = factor, Lineage = lineage | o.Lineage, Scale = o.Scale, ScaleToMother = 1f, LaunchId = o.Launch,
                },
            });
            return true;
        }

        void StepLotEchoes(float dt)
        {
            for (int i = 0; i < _lotEchoes.Count; i++)
            {
                var e = _lotEchoes[i];
                e.Left -= dt;
                _lotEchoes[i] = e;
                if (e.Left > Epsilon) continue;
                _lotEchoes.RemoveAt(i--);
                var owner = GetPlayer(e.Request.OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive) continue;
                _echoing = true;
                owner.Kit.Spell(Carriers.SpellSlot(e.Request.Carrier))?.shape?.SpawnChild(this, owner, in e.Request, e.Request.Tags | AugTag.PROJ, e.Request.Direction);
                _echoing = false;
            }
        }

        // ---- The shadows that stand alone: one blow breaks them ----

        void BreakLoneShadowsInArc(PlayerSimulation attacker, float range, float halfArc)
        {
            BreakIn(_sosies); BreakIn(_lateShadows);
            void BreakIn<T>(List<T> all) where T : LoneShadow
            {
                for (int i = all.Count - 1; i >= 0; i--)
                {
                    var s = all[i];
                    if (s.OwnerId == attacker.Id || s.Broken) continue;
                    Vector3 offset = PlayerSimulation.Planar(s.Position - attacker.Position);
                    if (offset.magnitude > range + s.Radius || (offset.sqrMagnitude > Epsilon && Vector3.Angle(attacker.ActionDirection, offset) > halfArc)) continue;
                    BreakLone(s, attacker.Id);
                }
            }
        }

        bool BreakLoneShadowsAlong(int attackerId, Vector3 from, Vector3 to, float radius)
        {
            return Break(_sosies) | Break(_lateShadows);
            bool Break<T>(List<T> all) where T : LoneShadow
            {
                bool any = false;
                Vector3 segment = PlayerSimulation.Planar(to - from);
                for (int i = 0; i < all.Count; i++)
                {
                    var s = all[i];
                    if (s.OwnerId == attackerId || s.Broken) continue;
                    Vector3 offset = PlayerSimulation.Planar(s.Position - from);
                    float k = segment.sqrMagnitude > Epsilon ? Mathf.Clamp01(Vector3.Dot(offset, segment) / segment.sqrMagnitude) : 0f, reach = radius + s.Radius;
                    if ((offset - segment * k).sqrMagnitude > reach * reach) continue;
                    BreakLone(s, attackerId);
                    any = true;
                }
                return any;
            }
        }

        // It leaves its list at its own step: a list is never cut while it is being read.
        void BreakLone(LoneShadow s, int byId)
        {
            s.Broken = true;
            Emit(new GameplayEvent(GameplayEventKind.ShadowBroken, s.OwnerId, byId, s.Id, s.Tags, s.Position, s.Facing));
        }
    }
}
