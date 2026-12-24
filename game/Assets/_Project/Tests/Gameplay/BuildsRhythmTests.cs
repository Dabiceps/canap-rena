using System.Collections.Generic;
using System.Linq;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>docs/design/BUILDS.md, le rythme : deux cartes après chaque round, la première pour un sort déjà possédé, trois propositions à chaque fois.</summary>
    public sealed class BuildsRhythmTests
    {
        const float Dt = 0.02f;

        sealed class Probe : IGroundProbe
        {
            readonly ITerrain _t;
            public Probe(ITerrain t) { _t = t; }
            public bool HasGround(Vector3 p) => _t.TryGetGroundHeight(p.x, p.z, out _);
        }

        [Test]
        public void TwoCardsAfterARound_TheFirstFitsASpellTheyOwn_ThreeOffersEachTime()
        {
            const int size = 14;
            var kinds = new TerrainCellKind[size * size];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
            var terrain = new GridTerrain(size, size, kinds, new int[size * size]);
            var world = GameplayTestFactory.World(new Probe(terrain), new RecordingGameplaySink());
            var tuning = ScriptableObject.CreateInstance<RoundTuning>();
            tuning.countdownDuration = 0.5f; tuning.roundEndPause = 0.5f; tuning.roundsToWin = 9; tuning.draftEnabled = true; tuning.draftTimeout = 30f;
            for (int i = 0; i < 2; i++) world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            world.Terrain = terrain;
            var round = new RoundController(world, tuning);
            var registry = AugmentationRegistry.Discover();
            round.ConfigureDraft(registry.All, 99);
            round.ConfigurePicks(2);
            var ids = new[] { 0, 1 };
            var spawns = new[] { new Vector3(3f, 0f, 3f), new Vector3(8f, 0f, 3f) };
            foreach (var id in ids) round.SetDraftManual(id, true);
            round.StartMatch(spawns, ids);
            for (int n = 0; round.Phase != RoundPhase.Active; n++) { Assert.Less(n, 5000); world.Step(Dt); round.Step(Dt); }
            world.ApplyHit(null, world.GetPlayer(1), GameplayTestFactory.Hit(-1, 9999f, 0f, Vector3.forward));
            for (int n = 0; round.Phase != RoundPhase.Draft; n++) { Assert.Less(n, 5000); world.Step(Dt); round.Step(Dt); }

            var draft = round.GetDraft(0);
            var player = world.GetPlayer(0);
            Assert.AreEqual(2, draft.PicksLeft);
            Assert.AreEqual(3, draft.Cards.Count, "three offers");
            foreach (var c in draft.Cards)
                Assert.IsTrue(c != null && c.transformation && player.Kit.CanPlace(c, Carriers.Spell(0)), "the first pick fits the spell already owned: " + c?.id);
            var first = draft.Cards[0];
            Assert.IsTrue(round.ChooseDraftCard(0, 0));
            Assert.AreEqual(DraftStep.Carrier, draft.Step);
            Assert.IsTrue(round.ChooseCarrier(0, Carrier.Spell1));
            Assert.IsNotNull(player.Kit.Loadout(Carrier.Spell1)?.Find(first), "the card sits on the spell");
            Assert.AreEqual(DraftStep.Card, draft.Step, "the second pick opens at once");
            Assert.AreEqual(1, draft.Pick);
            Assert.AreEqual(3, draft.Cards.Count, "three offers again");
            Assert.IsFalse(draft.Finished);
            Assert.IsTrue(round.ChooseDraftCard(0, 0));
            if (draft.Step == DraftStep.Carrier) Assert.IsTrue(round.ChooseCarrier(0, player.Kit.FirstFree(draft.Chosen)));
            Assert.IsTrue(draft.Finished, "two cards, then done");
        }
    }
}
