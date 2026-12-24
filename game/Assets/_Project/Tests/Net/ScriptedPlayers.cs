using System.Collections.Generic;
using CanapRena.AI;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Net.Play;
using UnityEngine;

namespace CanapRena.Tests.Net
{
    /// <summary>
    /// Four "humans" for the network tests: they walk and fight like bots, press anything at random on top, hold buttons, choose, reroll, vote.
    /// They read a match but never change it: their inputs are recorded and given to the other matches.
    /// </summary>
    public sealed class ScriptedPlayers
    {
        readonly BotBrain[] _brains;
        readonly int[] _holds;
        DraftRandom _rng;

        public ScriptedPlayers(int players, int seed)
        {
            _brains = new BotBrain[players];
            _holds = new int[players];
            for (int i = 0; i < players; i++) _brains[i] = new BotBrain(seed + 31 * i);
            _rng = new DraftRandom(DraftRandom.Derive(seed, 77, 0));
        }

        bool OneIn(int n) => _rng.NextInt(n) == 0;

        public void Play(MatchSimulation match, MatchInput[] into)
        {
            for (int i = 0; i < _brains.Length; i++)
            {
                var command = _brains[i].Think(match.World, match.Round, match.World.GetPlayer(i), match.StepSeconds);
                if (OneIn(60)) command.Spell = true;
                if (OneIn(60)) command.Spell2 = true;
                if (OneIn(60)) command.Spell3 = true;
                if (OneIn(80)) command.Parry = true;
                if (OneIn(90)) command.Strike = true;
                if (OneIn(50)) _holds[i] = _rng.NextInt(16);
                command.SpellsHeld |= _holds[i] & 7;
                command.StrikeHeld |= (_holds[i] & 8) != 0;
                into[i] = new MatchInput { Command = command, Choice = Choose(match.Round, i) };
            }
        }

        ChoiceCommand Choose(RoundController round, int id)
        {
            if (round.Phase == RoundPhase.Vote && OneIn(30)) return new ChoiceCommand(ChoiceKind.Vote, _rng.NextInt(4));
            if (round.Phase != RoundPhase.Draft || !OneIn(25)) return default;
            var draft = round.GetDraft(id);
            if (draft == null) return default;
            if (draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot)
                return OneIn(8) ? new ChoiceCommand(ChoiceKind.Cancel) : new ChoiceCommand(ChoiceKind.Carrier, 1 + _rng.NextInt(Carriers.Count - 1));
            return OneIn(4) ? new ChoiceCommand(ChoiceKind.Reroll) : new ChoiceCommand(ChoiceKind.Offer, _rng.NextInt(4));
        }
    }

    /// <summary>What a set of matches really went through, so that a green test cannot hide a spell nobody cast.</summary>
    public sealed class Coverage : IGameplayEventSink, IRoundEventSink
    {
        public GameplayWorld World;
        public readonly SortedSet<string> Weapons = new SortedSet<string>(), Spells = new SortedSet<string>(), Cards = new SortedSet<string>(), Moments = new SortedSet<string>();

        public void OnGameplayEvent(in GameplayEvent e)
        {
            if (e.Kind == GameplayEventKind.Strike) Weapons.Add(World.GetPlayer(e.PlayerId).Kit.Weapon != null ? World.GetPlayer(e.PlayerId).Kit.Weapon.id : "none");
            else if (e.Kind == GameplayEventKind.Cast) { var s = World.GetPlayer(e.PlayerId).Kit.Spell((int)e.Amount); if (s != null) Spells.Add(s.id); }
            else if (e.Kind == GameplayEventKind.ArenaEventStarted) Moments.Add("Event " + (ArenaEventKind)e.SubjectId);
            else if (e.Kind == GameplayEventKind.TerrainChanged) Moments.Add("Terrain " + e.SubjectId);
            else Moments.Add(e.Kind.ToString());
        }

        public void OnRoundEvent(in RoundEvent e)
        {
            Moments.Add("Round " + e.Kind);
            if (e.Kind == RoundEventKind.DraftCardChosen) Cards.Add(e.AugmentationId);
        }
    }

    /// <summary>Matches rigged so that every weapon, spell, arena event and card gets its turn. The rigging is part of the script: every copy gets it at the same step.</summary>
    public sealed class RiggedMatch
    {
        public const float Dt = 0.02f;
        public readonly MatchSimulation Match;
        readonly MatchRecipe _recipe;
        readonly WeaponDefinition[] _weapons = KitCatalog.Weapons();
        readonly SpellDefinition[] _spells = KitCatalog.DraftSpells();
        readonly IReadOnlyList<AugmentationDefinition> _cards = AugmentationRegistry.Discover().All;
        int _riggedRound;

        /// <param name="suddenDeath">Seconds of fight before the ground collapses; 0 = the real rule.</param>
        public RiggedMatch(MatchRecipe recipe, Coverage coverage = null, float suddenDeath = 0f)
        {
            _recipe = recipe;
            var tuning = Data<RoundTuning>("ROUND_TUNING_DEFAULT");
            if (suddenDeath > 0f) { tuning = Object.Instantiate(tuning); tuning.suddenDeathStart = suddenDeath; tuning.crownWinsMulti = tuning.crownMinRound = 1; }
            Match = MatchFactory.Create(recipe, Data<PlayerTuning>("PLAYER_TUNING_DEFAULT"), tuning, Dt, coverage, coverage);
            if (coverage != null) coverage.World = Match.World;
        }

        public static T Data<T>(string name) where T : Object
            => UnityEditor.AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Data/Gameplay/" + name + ".asset");

        /// <summary>After a state was received: the script is at the same round too.</summary>
        public void CatchUp(RiggedMatch other) => _riggedRound = other._riggedRound;

        public void Step(MatchInput[] inputs)
        {
            if (Match.Round.Phase == RoundPhase.Countdown && Match.Round.RoundNumber != _riggedRound) Rig(_riggedRound = Match.Round.RoundNumber);
            Match.Step(inputs);
        }

        void Rig(int round)
        {
            int turn = _recipe.Seed * 5 + round;
            for (int i = 0; i < Match.PlayerCount; i++)
            {
                var player = Match.World.GetPlayer(i);
                player.Kit.SetWeapon(_weapons[(turn + i * 2) % _weapons.Length]);
                for (int s = 0; s < 3; s++) player.Kit.SetSpell(s, _spells[(turn * 3 + i * 3 + s) % _spells.Length]);
                for (int c = 0; c < 6; c++)
                {
                    var card = _cards[(turn * 24 + i * 6 + c) % _cards.Count];
                    if (card.transformation) { var at = player.Kit.FirstFree(card); if (at != Carrier.None) player.Kit.Place(card, at); }
                    else if (string.IsNullOrEmpty(card.grantsWeaponId)) player.Loadout.Acquire(card);
                }
            }
            if (_recipe.Events) Match.World.Arena.Force((ArenaEventKind)(1 + turn % 6), 4f);
        }
    }
}
