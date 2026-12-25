using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Réacteur: one caster in flight. The jet starts at its body and goes toward Jet, over Length, HalfWidth on each side.</summary>
    public sealed class JetState : LotObject
    {
        /// <summary>Where the flames go, unit, flat. The caster flies the other way.</summary>
        public Vector3 Jet;
        public float Length, HalfWidth, Speed, Elapsed, Remaining;
        /// <summary>It coughs: the flight stops within Remaining seconds.</summary>
        public bool Ending;
        internal float Tick, Warning, Shortest;
        internal int MaxTicks;
        internal override float Size { get => HalfWidth; set { Length *= value / Mathf.Max(0.01f, HalfWidth); HalfWidth = value; } }
        internal readonly Dictionary<int, Vector2> Burnt = new Dictionary<int, Vector2>(4); // x = burns taken, y = time of the next one
    }

    public sealed partial class GameplayWorld
    {
        readonly List<JetState> _jets = new List<JetState>(4);
        public IReadOnlyList<JetState> Jets => _jets;

        readonly List<JetState> _smallJets = new List<JetState>(4);
        /// <summary>The copies of the cards: small jets that fly with nobody on them and land on their own.</summary>
        public IReadOnlyList<JetState> SmallJets => _smallJets;
        const float SmallJetSeconds = 0.35f;

        /// <summary>The flight of this player, null on the ground.</summary>
        public JetState JetOf(int playerId)
        {
            for (int i = 0; i < _jets.Count; i++) if (_jets[i].OwnerId == playerId) return _jets[i];
            return null;
        }

        internal void StartJet(PlayerSimulation caster, Carrier carrier, AugTag tags, JetShape shape)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            Vector3 back = PlayerSimulation.Planar(caster.Aim);
            back = back.sqrMagnitude > Epsilon ? back.normalized : -caster.Facing;
            StopJet(caster.Id);
            var jet = new JetState
            {
                Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = caster.Position, Direction = -back, Jet = back,
                Length = stats.Get(StatIds.SpellRange, tags), HalfWidth = stats.Get(StatIds.SpellRadius, tags), Speed = stats.Get(StatIds.SpellSpeed, tags),
                Damage = Mathf.Min(stats.Get(StatIds.SpellDamage, tags) * _castFactor, caster.Tuning.maxHitDamage),
                Remaining = spell != null ? spell.duration : 1.2f, Tick = shape.tick, Warning = shape.warning, Shortest = shape.shortest, MaxTicks = shape.maxTicks,
            };
            jet.Launch = jet.Id;
            _jets.Add(jet);
            EndSpell(caster, carrier, tags, back, jet.Damage, jet.Id);
        }

        /// <summary>Speed of the flight of this player this step. The aim steers it, backwards; a stick left alone keeps the course.</summary>
        internal bool TryFly(PlayerSimulation player, Vector3 move, float dt, out Vector3 velocity)
        {
            var jet = JetOf(player.Id);
            velocity = Vector3.zero;
            if (jet == null) return false;
            Vector3 aim = PlayerSimulation.Planar(player.Aim);
            if (player.AimActive && aim.sqrMagnitude > Epsilon) jet.Jet = Vector3.RotateTowards(jet.Jet, aim.normalized, 12f * dt, 0f).normalized;
            if (LeashHeld(player, jet)) // Laisse: the flame follows the aim, the flight follows the stick
            {
                if (move.sqrMagnitude > Epsilon) jet.Direction = Vector3.RotateTowards(jet.Direction, move.normalized, 12f * dt, 0f).normalized;
            }
            else jet.Direction = -jet.Jet;
            velocity = jet.Direction * jet.Speed;
            return true;
        }

        /// <summary>The child of the flight: a small jet leaves alone along the way, burns what is behind it, and lands with its own strong moment.</summary>
        internal bool CopyJet(PlayerSimulation owner, in SpawnRequest r, JetShape shape)
        {
            Vector3 dir = Flat(r.Direction, owner.Facing);
            var stats = owner.Kit.Stats(r.Carrier);
            var jet = StandingChild(owner, in r, StandingPlace(r.Position, ChildPlace(in r, 0.7f, 0.4f)), dir, new JetState());
            jet.Jet = -dir;
            jet.Length = Mathf.Max(0.8f, stats.GetBase(StatIds.SpellRange) * jet.Scale);
            jet.HalfWidth = Mathf.Max(0.2f, stats.GetBase(StatIds.SpellRadius) * jet.Scale);
            jet.Speed = stats.Get(StatIds.SpellSpeed, jet.Tags) * 0.8f;
            jet.Remaining = SmallJetSeconds; jet.Tick = shape.tick * 0.5f; jet.Warning = 0.08f; jet.MaxTicks = 2;
            _smallJets.Add(jet);
            return true;
        }

        void StepSmallJets(float dt)
        {
            for (int i = 0; i < _smallJets.Count; i++)
            {
                var jet = _smallJets[i];
                if (LotOwnerGone(jet)) { _smallJets.RemoveAt(i--); continue; }
                var owner = GetPlayer(jet.OwnerId);
                jet.Age += dt; jet.Elapsed += dt; jet.Remaining -= dt;
                jet.Ending = jet.Remaining <= jet.Warning;
                jet.Direction = Quaternion.AngleAxis(LotTurn(owner, jet, dt), Vector3.up) * jet.Direction;
                jet.Jet = -jet.Direction;
                float travel = jet.Speed * dt;
                Vector3 next = jet.Position + jet.Direction * travel;
                bool stop = LineBlocked(next + jet.Direction * 0.3f);
                if (!stop) { jet.Position = OnGround(next); LotSow(owner, jet, travel); LotGrow(owner, jet, travel, 2f); }
                BurnBehind(owner, jet);
                if (!stop && jet.Remaining > Epsilon) continue;
                _smallJets.Remove(jet); i--;
                if (OverGround(jet.Position)) LotMoment(jet, -1, jet.Position, jet.Direction, jet.Damage);
            }
        }

        /// <summary>Out of the air at once, without a landing: struck, frozen, dead or dashing.</summary>
        internal void StopJet(int playerId) { _jets.RemoveAll(j => j.OwnerId == playerId); StopHolds(playerId); }

        void StepJets(float dt)
        {
            for (int i = _jets.Count - 1; i >= 0; i--)
            {
                if (i >= _jets.Count) continue;
                var jet = _jets[i];
                var owner = GetPlayer(jet.OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || owner.Statuses.IsLocked || owner.Action == PlayerAction.Dash) { _jets.RemoveAt(i); continue; }
                float travel = PlayerSimulation.Planar(owner.Position - jet.Position).magnitude;
                jet.Position = owner.Position;
                jet.Age += dt;
                LotSow(owner, jet, travel);
                LotGrow(owner, jet, travel, 2f);
                jet.Elapsed += dt;
                jet.Remaining -= dt;
                jet.Ending = jet.Remaining <= jet.Warning;
                BurnBehind(owner, jet);
                bool held = (owner.SpellsHeld & 1 << Carriers.SpellSlot(jet.Carrier)) != 0;
                if (jet.Remaining > Epsilon && (held || jet.Elapsed < jet.Shortest - Epsilon)) continue;
                if (!_jets.Remove(jet)) continue;
                if (OverGround(owner.Position)) LotMoment(jet, -1, owner.Position, jet.Direction, jet.Damage); // the landing; over the void, it falls
            }
        }

        bool OverGround(Vector3 at) => Terrain != null ? Terrain.TryGetGroundHeight(at.x, at.z, out _) : Ground == null || Ground.HasGround(at);

        void BurnBehind(PlayerSimulation owner, JetState jet)
        {
            BreakShadowsAlong(owner.Id, jet.Position, jet.Position + jet.Jet * jet.Length, jet.HalfWidth);
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == owner || target.State != PlayerLifeState.Alive) continue;
                jet.Burnt.TryGetValue(target.Id, out var taken);
                if (taken.x >= jet.MaxTicks || jet.Elapsed < taken.y - Epsilon) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - jet.Position);
                float along = Vector3.Dot(offset, jet.Jet), side = (offset - jet.Jet * along).magnitude;
                if (along < 0f || along > jet.Length + target.HitRadius || side > jet.HalfWidth + target.HitRadius) continue;
                if (!HasLineOfSight(jet.Position, target.Position, owner.Tuning)) continue;
                jet.Burnt[target.Id] = new Vector2(taken.x + 1f, jet.Elapsed + jet.Tick);
                if (target.IsParrying && !target.IsInvulnerable) { target.ParrySucceeded(owner, jet.Tags, jet.Id); continue; }
                ApplyHit(owner, target, new HitInfo { AttackerId = owner.Id, SubjectId = jet.Id, Carrier = jet.Carrier, Tags = jet.Tags, Generation = jet.Generation, LaunchId = jet.Launch, Damage = jet.Damage, Direction = jet.Jet });
            }
        }
    }
}
