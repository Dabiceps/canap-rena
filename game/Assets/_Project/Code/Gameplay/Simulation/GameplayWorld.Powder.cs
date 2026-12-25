using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Traînée de poudre: one line on the ground. Every length is in metres along it, from its start.</summary>
    public sealed class PowderTrailState : LotObject
    {
        public readonly List<Vector3> Points = new List<Vector3>(64);
        public float Length, HalfWidth, FireSpeed, LoopDamage;
        /// <summary>The powder still runs behind the caster; then Lit = the fire is on it.</summary>
        public bool Laying = true, Lit;
        /// <summary>What has burnt: the fire goes down from BurntFrom and up from BurntTo, and stops at CutFrom and CutTo.</summary>
        public float BurntFrom, BurntTo, CutFrom, CutTo;
        /// <summary>Outline of the closed loop, null if none.</summary>
        public List<Vector3> Loop;
        public float LoopFrom, LoopTo;
        /// <summary>The inside of the loop has blown up, BlownAge seconds ago.</summary>
        public bool Blown;
        public float BlownAge, Elapsed;
        /// <summary>A copy is laid whole: seconds before it catches (0 for the powder of the caster).</summary>
        public float LightIn;
        internal override float Size { get => HalfWidth; set => HalfWidth = value; }
        internal float LayLeft, MaxLength, Over;
        internal readonly List<float> At = new List<float>(64); // length at each point
        internal readonly List<int> Hit = new List<int>(4);
        internal readonly Dictionary<int, int> StruckBy = new Dictionary<int, int>(4);
    }

    public sealed partial class GameplayWorld
    {
        readonly List<PowderTrailState> _powder = new List<PowderTrailState>(4);
        public IReadOnlyList<PowderTrailState> PowderTrails => _powder;

        const float PowderStep = 0.25f, PowderJump = 2f, PowderShortest = 0.15f, PowderLinger = 0.5f;
        const float SmallPowderLength = 4f, SmallPowderFuse = 0.18f, PowderLeash = 3f, LoopGap = 0.8f, LoopLength = 4f, LoopArea = 1.5f;

        internal void StartPowder(PlayerSimulation caster, Carrier carrier, AugTag tags, PowderTrailShape shape)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            for (int i = 0; i < _powder.Count; i++) if (_powder[i].OwnerId == caster.Id && _powder[i].Laying) Light(caster, _powder[i], _powder[i].Length); // Doublé: one line at a time
            float damage = stats.Get(StatIds.SpellDamage, tags) * _castFactor, cap = caster.Tuning.maxHitDamage;
            var trail = new PowderTrailState
            {
                Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, HalfWidth = stats.Get(StatIds.SpellRadius, tags),
                FireSpeed = Mathf.Max(1f, stats.Get(StatIds.SpellSpeed, tags)), MaxLength = stats.Get(StatIds.SpellRange, tags), LayLeft = spell != null ? spell.duration : 3f,
                Damage = Mathf.Min(damage, cap), LoopDamage = Mathf.Min(damage * shape.loopShare, cap),
                Knockback = stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags),
            };
            trail.Launch = trail.Id;
            trail.Position = caster.Position;
            trail.Direction = Flat(caster.Aim, caster.Facing);
            trail.Points.Add(caster.Position);
            trail.At.Add(0f);
            _powder.Add(trail);
            EndSpell(caster, carrier, tags, PlayerSimulation.Planar(caster.Aim), trail.Damage, trail.Id);
        }

        /// <summary>The child of the powder: a short line already laid along the way, that catches at once and burns from end to end.</summary>
        internal bool CopyPowder(PlayerSimulation owner, in SpawnRequest r)
        {
            Vector3 dir = Flat(r.Direction, owner.Facing), side = new Vector3(dir.z, 0f, -dir.x);
            var stats = owner.Kit.Stats(r.Carrier);
            var trail = StandingChild(owner, in r, r.Position, dir, new PowderTrailState { Laying = false, LightIn = SmallPowderFuse });
            trail.HalfWidth = Mathf.Max(0.2f, stats.GetBase(StatIds.SpellRadius) * trail.Scale);
            trail.FireSpeed = Mathf.Max(1f, stats.Get(StatIds.SpellSpeed, trail.Tags));
            trail.Points.Add(r.Position);
            trail.At.Add(0f);
            float full = Mathf.Max(1.2f, SmallPowderLength * trail.Scale);
            for (float d = PowderStep; d <= full + 1e-3f; d += PowderStep)
                if (!LayPoint(trail, r.Position + dir * d + side * (0.22f * Mathf.Sin(d * 2.4f)))) break; // poured by hand, never a ruler line
            if (_impactTargetId >= 0) trail.Hit.Add(_impactTargetId); // born from this body: it leaves it alone
            _powder.Add(trail);
            return true;
        }

        bool LayPoint(PowderTrailState trail, Vector3 at)
        {
            Vector3 last = trail.Points[trail.Points.Count - 1];
            at.y = last.y;
            if (LaneBlocked(at)) return false;
            at = OnGround(at);
            trail.Length += PlayerSimulation.Planar(at - last).magnitude;
            trail.Points.Add(at);
            trail.At.Add(trail.Length);
            return true;
        }

        void StepPowder(float dt)
        {
            int count = _powder.Count;
            for (int i = 0; i < count; i++)
            {
                var trail = _powder[i];
                var owner = GetPlayer(trail.OwnerId);
                if (owner == null || owner.IsRemoved) { trail.Over = PowderLinger; continue; }
                trail.Elapsed += dt;
                trail.Age += dt;
                if (trail.LightIn > 0f) { trail.LightIn -= dt; if (trail.LightIn <= Epsilon) { trail.LightIn = 0f; Light(owner, trail, 0f); } continue; }
                if (trail.Blown) trail.BlownAge += dt;
                if (trail.Laying) Lay(owner, trail, dt);
                else if (trail.Lit) Burn(owner, trail, dt);
                else trail.Over += dt;
            }
            _powder.RemoveAll(t => t.Over >= PowderLinger - Epsilon);
        }

        void Lay(PlayerSimulation owner, PowderTrailState trail, float dt)
        {
            trail.LayLeft -= dt;
            bool there = owner.State == PlayerLifeState.Alive;
            Vector3 last = trail.Points[trail.Points.Count - 1];
            float step = PlayerSimulation.Planar(owner.Position - last).magnitude;
            if (step > PowderJump) there = false; // teleported
            if (there && step >= PowderStep)
            {
                trail.Length += step;
                trail.Points.Add(owner.Position);
                trail.At.Add(trail.Length);
                LotGrow(owner, trail, step * 0.5f, 2f);
                CloseLoop(trail);
            }
            bool held = (owner.SpellsHeld & 1 << Carriers.SpellSlot(trail.Carrier)) != 0 && !owner.Statuses.IsLocked;
            if (there && trail.LayLeft > Epsilon && trail.Length < trail.MaxLength - Epsilon && (held || trail.Elapsed < PowderShortest)) return;
            Light(owner, trail, trail.Length);
        }

        // The widest loop the last point closes: it comes back near an older point.
        void CloseLoop(PowderTrailState trail)
        {
            int n = trail.Points.Count - 1;
            for (int i = 0; i < n && trail.At[n] - trail.At[i] >= LoopLength; i++)
            {
                if (PlayerSimulation.Planar(trail.Points[i] - trail.Points[n]).sqrMagnitude > LoopGap * LoopGap) continue;
                if (Area(trail.Points, i, n) < LoopArea || trail.Loop != null && Area(trail.Points, i, n) <= Area(trail.Loop, 0, trail.Loop.Count - 1)) continue;
                trail.Loop = trail.Points.GetRange(i, n - i + 1);
                trail.LoopFrom = trail.At[i];
                trail.LoopTo = trail.At[n];
                return;
            }
        }

        static float Area(List<Vector3> p, int from, int to)
        {
            float sum = 0f;
            for (int i = from, j = to; i <= to; j = i++) sum += p[j].x * p[i].z - p[i].x * p[j].z;
            return Mathf.Abs(sum) * 0.5f;
        }

        /// <summary>The powder catches at this length: the strong moment of the spell.</summary>
        void Light(PlayerSimulation owner, PowderTrailState trail, float at)
        {
            trail.Laying = false;
            trail.Lit = true;
            trail.BurntFrom = trail.BurntTo = at;
            Vector3 place = PointAt(trail, at), back = PlayerSimulation.Planar(PointAt(trail, at > 0.5f ? at - 0.5f : at + 0.5f) - place);
            if (LeashHeld(owner, trail)) // Laisse: past the end of the powder, the fire runs on where he aims
            {
                Vector3 on = trail.Points[trail.Points.Count - 1], aim = Flat(owner.Aim, owner.Facing);
                for (float d = PowderStep; d <= PowderLeash * Mathf.Max(0.5f, trail.Scale); d += PowderStep) if (!LayPoint(trail, on + aim * d)) break;
            }
            trail.CutFrom = 0f;
            trail.CutTo = trail.Length;
            LotMoment(trail, -1, place, back.sqrMagnitude > Epsilon ? back.normalized : owner.Facing, trail.Damage);
        }

        Vector3 PointAt(PowderTrailState trail, float at)
        {
            for (int i = 1; i < trail.Points.Count; i++)
                if (at <= trail.At[i]) return Vector3.Lerp(trail.Points[i - 1], trail.Points[i], Mathf.InverseLerp(trail.At[i - 1], trail.At[i], at));
            return trail.Points[trail.Points.Count - 1];
        }

        void Burn(PlayerSimulation owner, PowderTrailState trail, float dt)
        {
            float from = trail.BurntFrom, to = trail.BurntTo;
            trail.BurntFrom = Mathf.Max(trail.CutFrom, from - trail.FireSpeed * dt);
            trail.BurntTo = Mathf.Min(trail.CutTo, to + trail.FireSpeed * dt);
            if (trail.BurntFrom < from - Epsilon) BurnPiece(owner, trail, trail.BurntFrom, from, -1f);
            if (trail.BurntTo > to + Epsilon) BurnPiece(owner, trail, to, trail.BurntTo, 1f);
            Vector3 flame = PointAt(trail, trail.BurntFrom < from - Epsilon ? trail.BurntFrom : trail.BurntTo), run = PlayerSimulation.Planar(flame - PointAt(trail, trail.BurntFrom < from - Epsilon ? from : to));
            SowAlong(owner, trail.Carrier, trail.Tags, ref trail.SowCarry, ref trail.SowCount, from - trail.BurntFrom + trail.BurntTo - to, flame, Flat(run, trail.Direction), trail.Launch, trail.Lineage, trail.Scale, trail.Damage);
            if (trail.Loop != null && !trail.Blown && trail.BurntFrom <= trail.LoopFrom + Epsilon && trail.BurntTo >= trail.LoopTo - Epsilon) BlowLoop(owner, trail);
            if (trail.BurntFrom <= trail.CutFrom + Epsilon && trail.BurntTo >= trail.CutTo - Epsilon) trail.Lit = false;
        }

        void BurnPiece(PlayerSimulation owner, PowderTrailState trail, float a, float b, float way)
        {
            Vector3 from = PointAt(trail, a), to = PointAt(trail, b), along = PlayerSimulation.Planar(to - from);
            BreakShadowsAlong(owner.Id, from, to, trail.HalfWidth);
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                Vector3 offset = PlayerSimulation.Planar(target.Position - from);
                float k = along.sqrMagnitude > Epsilon * Epsilon ? Mathf.Clamp01(Vector3.Dot(offset, along) / along.sqrMagnitude) : 0f, reach = trail.HalfWidth + target.HitRadius;
                if ((offset - along * k).sqrMagnitude <= reach * reach) BurnBody(owner, trail, target, trail.Damage, 0f, along * way);
            }
        }

        // One blow per body and per cast, line or loop (SORTS_V3 §2).
        void BurnBody(PlayerSimulation owner, PowderTrailState trail, PlayerSimulation target, float damage, float knockback, Vector3 direction)
        {
            if (target == owner || target.State != PlayerLifeState.Alive || trail.Hit.Contains(target.Id)) return;
            if (target.IsParrying && !target.IsInvulnerable) { trail.Hit.Add(target.Id); target.ParrySucceeded(owner, trail.Tags, trail.Id); return; }
            direction = direction.sqrMagnitude > Epsilon * Epsilon ? direction.normalized : Vector3.forward;
            if (ApplyHit(owner, target, new HitInfo { AttackerId = owner.Id, SubjectId = trail.Id, Carrier = trail.Carrier, Tags = trail.Tags, Generation = trail.Generation, LaunchId = trail.Launch, Damage = damage, Knockback = knockback, Direction = direction }))
                trail.Hit.Add(target.Id);
        }

        void BlowLoop(PlayerSimulation owner, PowderTrailState trail)
        {
            trail.Blown = true;
            var loop = trail.Loop;
            Vector3 center = Vector3.zero;
            for (int i = 0; i < loop.Count; i++) center += loop[i] / loop.Count;
            Emit(new GameplayEvent(GameplayEventKind.Explosion, owner.Id, -1, trail.Id, trail.Tags, center, Vector3.forward, Mathf.Sqrt(Area(loop, 0, loop.Count - 1) / Mathf.PI)));
            for (int t = 0; t < _players.Count; t++)
                if (Inside(loop, _players[t].Position)) BurnBody(owner, trail, _players[t], trail.LoopDamage, trail.Knockback, PlayerSimulation.Planar(_players[t].Position - center));
        }

        static bool Inside(List<Vector3> loop, Vector3 at)
        {
            bool inside = false;
            for (int i = 0, j = loop.Count - 1; i < loop.Count; j = i++)
                if (loop[i].z > at.z != loop[j].z > at.z && at.x < (loop[j].x - loop[i].x) * (at.z - loop[i].z) / (loop[j].z - loop[i].z) + loop[i].x) inside = !inside;
            return inside;
        }

        /// <summary>The weapon of another player on the line: too early, it lights it there; already lit, it cuts what has not burnt yet.</summary>
        void StrikePowder(PlayerSimulation attacker, float range, float halfArc)
        {
            for (int i = 0; i < _powder.Count; i++)
            {
                var trail = _powder[i];
                if (trail.OwnerId == attacker.Id || !trail.Laying && !trail.Lit) continue;
                if (trail.StruckBy.TryGetValue(attacker.Id, out int strike) && strike == attacker.CurrentStrikeId) continue;
                float at = -1f, best = range + trail.HalfWidth;
                for (int p = 0; p < trail.Points.Count; p++)
                {
                    if (trail.Lit && trail.At[p] >= trail.BurntFrom && trail.At[p] <= trail.BurntTo) continue;
                    Vector3 offset = PlayerSimulation.Planar(trail.Points[p] - attacker.Position);
                    float distance = offset.magnitude;
                    if (distance > best || distance > 0.3f && Vector3.Angle(attacker.ActionDirection, offset) > halfArc) continue;
                    best = distance;
                    at = trail.At[p];
                }
                if (at < 0f) continue;
                trail.StruckBy[attacker.Id] = attacker.CurrentStrikeId;
                var owner = GetPlayer(trail.OwnerId);
                if (trail.Laying) { if (owner != null && !owner.IsRemoved) Light(owner, trail, at); }
                else if (at < trail.BurntFrom) trail.CutFrom = Mathf.Max(trail.CutFrom, at);
                else trail.CutTo = Mathf.Min(trail.CutTo, at);
            }
        }
    }
}
