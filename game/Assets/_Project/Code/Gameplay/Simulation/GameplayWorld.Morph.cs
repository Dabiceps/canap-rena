using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A statue that casts the spell of L1 for its owner (metamorphosis Autel).</summary>
    public sealed class AltarStatue
    {
        public int OwnerId;
        public Vector3 Position;
        public float Health;
        public float Timer;
        public float Period;
        public int LastStrikeSeen = -1;
        /// <summary>0 to 1: how close the next cast is (the presentation grows a ring with it: the danger is announced).</summary>
        public float Charge => Period > 0f ? Mathf.Clamp01(Timer / Period) : 0f;
    }

    /// <summary>The weapon of a player who has the Arme vivante: it flies where the right stick sends it.</summary>
    public sealed class LivingBlade
    {
        public int OwnerId;
        public Vector3 Position;
        public Vector3 Velocity;
        public readonly float[] HitCooldown = new float[8];
    }

    public sealed partial class GameplayWorld
    {
        public const float AltarHealth = 40f, AltarMinPeriod = 2.5f, AltarMaxPeriod = 8f, AltarRange = 14f;
        public const float BladeReach = 7f, BladeSpeed = 11f, BladeReturnSpeed = 15f, BladeRadius = 0.9f, BladeHitCooldown = 0.45f, BladeDamageShare = 0.7f;
        public const float MaxHit = 60f;

        readonly List<AltarStatue> _altars = new List<AltarStatue>(4);
        readonly List<LivingBlade> _blades = new List<LivingBlade>(4);
        public IReadOnlyList<AltarStatue> Altars => _altars;
        public IReadOnlyList<LivingBlade> Blades => _blades;

        void ClearMorphObjects()
        {
            _altars.Clear();
            _blades.Clear();
        }

        void StepMorphs(float dt)
        {
            StepAltars(dt);
            StepBlades(dt);
        }

        // ---- Giant -------------------------------------------------------------------------------------------------------

        /// <summary>The Giant's landing: everybody around is hit with the strike damage x 1.3 (60 at most), pushed away; the dash carrier's cards answer.</summary>
        internal void MorphSlam(PlayerSimulation owner, Vector3 center)
        {
            float damage = Mathf.Min(MaxHit, owner.Kit.Stats(Carrier.Strike).Get(StatIds.StrikeDamage, AugTag.MELEE) * 1.3f);
            var tags = AugTag.DASH | AugTag.EXPLO;
            var previous = _carrier;
            _carrier = Carrier.Dash;
            bool any = false;
            int subject = NextObjectId();
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == owner || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - center);
                if (offset.magnitude > PlayerSimulation.GiantSlamRadius + target.HitRadius) continue;
                Vector3 dir = offset.sqrMagnitude > Epsilon ? offset.normalized : owner.Facing;
                var hit = new HitInfo { AttackerId = owner.Id, Carrier = Carrier.Dash, Tags = tags, Generation = 0, Damage = damage, Direction = dir,
                    SubjectId = subject, Knockback = PlayerSimulation.GiantSlamKnockback * owner.Kit.Stats(Carrier.Dash).Get(StatIds.Knockback, tags) };
                if (ApplyHit(owner, target, hit)) { any = true; DispatchCarrierImpact(owner, Carrier.Dash, tags, subject, target.Id, target.Position, dir, damage); }
            }
            _carrier = previous;
            if (!any) DispatchCarrierImpact(owner, Carrier.Dash, tags, subject, -1, center, owner.Facing, damage);
            Emit(new GameplayEvent(GameplayEventKind.Explosion, owner.Id, -1, subject, tags, center, owner.Facing, PlayerSimulation.GiantSlamRadius));
            BreakBlocksAround(owner, center, PlayerSimulation.GiantSlamRadius * 0.6f);
        }

        /// <summary>The destructible blocks within <paramref name="reach"/> of the point fall (the Giant walks through crates).</summary>
        internal void BreakBlocksAround(PlayerSimulation owner, Vector3 point, float reach)
        {
            var terrain = Terrain;
            if (terrain == null) return;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(point.x - reach)), x1 = Mathf.Min(terrain.Width - 1, Mathf.FloorToInt(point.x + reach));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(point.z - reach)), z1 = Mathf.Min(terrain.Depth - 1, Mathf.FloorToInt(point.z + reach));
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    float dx = Mathf.Max(Mathf.Max(cx - point.x, point.x - (cx + 1)), 0f), dz = Mathf.Max(Mathf.Max(cz - point.z, point.z - (cz + 1)), 0f);
                    if (dx * dx + dz * dz > reach * reach) continue;
                    if (!terrain.DestroyBlock(cx, cz)) continue;
                    ForgetTemporary(cx, cz);
                    EmitTerrainChanged(terrain, owner != null ? owner.Id : -1, cx, cz, 0);
                }
        }

        // ---- Altar -------------------------------------------------------------------------------------------------------

        /// <summary>Puts the owner's statue down (one at a time: the old one goes).</summary>
        internal void PlaceAltar(PlayerSimulation owner, Vector3 position)
        {
            for (int i = _altars.Count - 1; i >= 0; i--) if (_altars[i].OwnerId == owner.Id) _altars.RemoveAt(i);
            float cooldown = owner.Kit.Stats(Carriers.Spell(PlayerKit.MorphSpellSlot)).Get(StatIds.SpellCooldown, AugTag.PROJ);
            float period = Mathf.Clamp(cooldown * 1.5f, AltarMinPeriod, AltarMaxPeriod);
            _altars.Add(new AltarStatue { OwnerId = owner.Id, Position = position, Health = AltarHealth, Period = period, Timer = 0f });
            owner.PlaceAltarCooldown();
        }

        public AltarStatue AltarOf(int ownerId)
        {
            for (int i = 0; i < _altars.Count; i++) if (_altars[i].OwnerId == ownerId) return _altars[i];
            return null;
        }

        void StepAltars(float dt)
        {
            for (int i = _altars.Count - 1; i >= 0; i--)
            {
                var altar = _altars[i];
                var owner = GetPlayer(altar.OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || !owner.Kit.HasMorph(MorphKind.Altar)) { _altars.RemoveAt(i); continue; }
                // a blow that reaches the statue breaks it: the strike damage of the one who struck
                for (int t = 0; t < _players.Count; t++)
                {
                    var p = _players[t];
                    if (p == owner || p.State != PlayerLifeState.Alive || p.Action != PlayerAction.StrikeActive || p.CurrentStrikeId == altar.LastStrikeSeen) continue;
                    float reach = p.Kit.Stats(Carrier.Strike).Get(StatIds.StrikeRange, AugTag.MELEE) + 0.6f;
                    if (PlayerSimulation.Planar(altar.Position - p.Position).magnitude > reach) continue;
                    altar.LastStrikeSeen = p.CurrentStrikeId;
                    altar.Health -= Mathf.Max(10f, p.Kit.Stats(Carrier.Strike).Get(StatIds.StrikeDamage, AugTag.MELEE));
                }
                if (altar.Health <= 0f) { _altars.RemoveAt(i); continue; }
                altar.Timer += dt;
                if (altar.Timer < altar.Period) continue;
                var target = NearestEnemy(owner, altar.Position, AltarRange);
                if (target == null) { altar.Timer = altar.Period; continue; } // ready, waits for somebody
                altar.Timer = 0f;
                Vector3 aim = PlayerSimulation.Planar(target.Position - altar.Position).normalized;
                owner.CastFrom(altar.Position, aim, PlayerKit.MorphSpellSlot);
            }
        }

        PlayerSimulation NearestEnemy(PlayerSimulation owner, Vector3 from, float range)
        {
            PlayerSimulation best = null;
            float bestSqr = range * range;
            for (int t = 0; t < _players.Count; t++)
            {
                var p = _players[t];
                if (p == owner || p.State != PlayerLifeState.Alive) continue;
                float sqr = PlayerSimulation.Planar(p.Position - from).sqrMagnitude;
                if (sqr > bestSqr) continue;
                best = p; bestSqr = sqr;
            }
            return best;
        }

        // ---- Living weapon -----------------------------------------------------------------------------------------------

        public LivingBlade BladeOf(int ownerId)
        {
            for (int i = 0; i < _blades.Count; i++) if (_blades[i].OwnerId == ownerId) return _blades[i];
            return null;
        }

        void StepBlades(float dt)
        {
            for (int i = _blades.Count - 1; i >= 0; i--)
            {
                var owner = GetPlayer(_blades[i].OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || !owner.Kit.HasMorph(MorphKind.LivingWeapon)) _blades.RemoveAt(i);
            }
            for (int p = 0; p < _players.Count; p++)
            {
                var owner = _players[p];
                if (owner.State != PlayerLifeState.Alive || !owner.Kit.HasMorph(MorphKind.LivingWeapon)) continue;
                var blade = BladeOf(owner.Id);
                if (blade == null) { blade = new LivingBlade { OwnerId = owner.Id, Position = owner.Position + owner.Facing * 1.2f }; _blades.Add(blade); }
                // the stick sends it out (up to 7 m), no stick brings it back to the hand
                Vector3 goal; float speed;
                if (owner.AimActive) { goal = owner.Position + PlayerSimulation.Planar(owner.Aim).normalized * BladeReach; speed = BladeSpeed; }
                else { goal = owner.Position + PlayerSimulation.Planar(owner.Facing).normalized * 1.2f; speed = BladeReturnSpeed; }
                goal.y = blade.Position.y;
                var next = Vector3.MoveTowards(blade.Position, goal, speed * dt);
                blade.Velocity = dt > 0f ? (next - blade.Position) / dt : Vector3.zero;
                blade.Position = next;
                blade.Position = new Vector3(blade.Position.x, owner.Position.y, blade.Position.z);
                for (int k = 0; k < blade.HitCooldown.Length; k++) blade.HitCooldown[k] = Mathf.Max(0f, blade.HitCooldown[k] - dt);
                var stats = owner.Kit.Stats(Carrier.Strike);
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target == owner || target.State != PlayerLifeState.Alive || target.Id >= blade.HitCooldown.Length || blade.HitCooldown[target.Id] > 0f) continue;
                    Vector3 offset = PlayerSimulation.Planar(target.Position - blade.Position);
                    if (offset.magnitude > BladeRadius + target.HitRadius) continue;
                    blade.HitCooldown[target.Id] = BladeHitCooldown;
                    Vector3 dir = blade.Velocity.sqrMagnitude > 0.5f ? PlayerSimulation.Planar(blade.Velocity).normalized : (offset.sqrMagnitude > Epsilon ? offset.normalized : owner.Facing);
                    float damage = Mathf.Min(MaxHit, stats.Get(StatIds.StrikeDamage, AugTag.MELEE) * BladeDamageShare);
                    int subject = NextObjectId();
                    var previous = _carrier;
                    _carrier = Carrier.Strike;
                    var hit = new HitInfo { AttackerId = owner.Id, Carrier = Carrier.Strike, Tags = AugTag.MELEE, Generation = 0, Damage = damage, Direction = dir,
                        SubjectId = subject, Knockback = stats.Get(StatIds.StrikeKnockback, AugTag.MELEE) * stats.Get(StatIds.Knockback, AugTag.MELEE) };
                    if (ApplyHit(owner, target, hit)) DispatchCarrierImpact(owner, Carrier.Strike, AugTag.MELEE, subject, target.Id, target.Position, dir, damage);
                    _carrier = previous;
                }
            }
        }
    }
}
