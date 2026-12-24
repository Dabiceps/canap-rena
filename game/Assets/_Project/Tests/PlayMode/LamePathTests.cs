using System;
using System.Collections;
using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match;
using CanapRena.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// "La lame", the whole path with four simulated pads (the first one a PlayStation pad, the others Xbox): weapon, first spell, combat,
    /// a card, "Sur quoi ?" (with a refused press), the end of the match with its podium and the crown vote. LAME_CAPTURE = folder for the pictures.
    /// </summary>
    public class LamePathTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override bool UseKit => true;

        protected override string CaptureFolder
        {
            get { string f = Environment.GetEnvironmentVariable("LAME_CAPTURE"); return string.IsNullOrEmpty(f) ? null : f; }
        }

        [TearDown]
        public void Forget()
        {
            MatchSettings.Reset();
            Time.timeScale = 1f;
        }

        IEnumerator Tap(InputControl<float> control)
        {
            Press((ButtonControl)control); yield return null;
            Release((ButtonControl)control); yield return null;
        }

        static bool AllAt(RoundController round, DraftStep step)
        {
            for (int id = 0; id < 4; id++) { var d = round.GetDraft(id); if (d == null || d.Step != step) return false; }
            return true;
        }

        static ButtonControl ButtonOf(Gamepad pad, Carrier c)
        {
            switch (c)
            {
                case Carrier.Strike: return pad.buttonWest;
                case Carrier.Dash: return pad.buttonSouth;
                case Carrier.Parry: return pad.buttonEast;
                case Carrier.Spell1: return pad.leftShoulder;
                case Carrier.Spell2: return pad.rightShoulder;
                default: return pad.rightTrigger;
            }
        }

        // Finishes the choice of a player with the round's own calls: the first card that takes a place, else any card.
        static void FinishDraft(RoundController round, GameplayWorld world, int id)
        {
            var draft = round.GetDraft(id);
            for (int pick = 0; pick < 4 && draft.Step != DraftStep.Done; pick++) // BUILDS: several cards a round
            for (int c = 0; c < draft.Cards.Count && draft.Step != DraftStep.Done; c++)
            {
                if (draft.HasChosen) break;
                if (!round.ChooseDraftCard(id, c)) continue;
                if (draft.Step == DraftStep.Carrier)
                {
                    var card = draft.Offers[draft.ChosenIndex].Card;
                    var where = world.GetPlayer(id).Kit.FirstFree(card);
                    if (where == Carrier.None || !round.ChooseCarrier(id, where)) round.CancelCarrier(id);
                }
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator FourPads_WeaponSpellCombatCardQuestion()
        {
            MatchSettings.KitEnabled = true;
            MatchSettings.TargetScore = 4;
            var pads = new Gamepad[4];
            pads[0] = InputSystem.AddDevice<UnityEngine.InputSystem.DualShock.DualShockGamepad>();
            for (int i = 1; i < 4; i++) pads[i] = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            foreach (var p in pads) yield return Tap(p.buttonSouth);
            for (int i = 0; i < 5; i++) yield return null;
            yield return Tap(pads[0].startButton);
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => host.Round != null && host.Round.Phase == RoundPhase.Draft, 40f);
            var round = host.Round;
            var hud = Object.FindFirstObjectByType<MatchHud>();
            Assert.IsNotNull(hud);
            hud.DismissLaw();
            yield return null;

            // ---- the weapon: every quarter is asked, and one player who validates does not block the others
            Assert.IsTrue(AllAt(round, DraftStep.Weapon), "every player is asked for a weapon");
            Assert.AreEqual(3, round.GetDraft(0).Offers.Count);
            yield return new WaitForSecondsRealtime(1f);
            yield return Tap(pads[0].dpad.right); // the PlayStation player aims at the second weapon
            yield return Tap(pads[1].dpad.right); yield return Tap(pads[1].dpad.right);
            yield return Tap(pads[2].buttonSouth); // player 2 validates alone
            Assert.AreEqual(DraftStep.Spell, round.GetDraft(2).Step, "player 2 took a weapon and goes on to the spell at once");
            Assert.AreEqual(DraftStep.Weapon, round.GetDraft(0).Step, "the others are not blocked: they still choose their weapon");
            Assert.AreEqual(DraftStep.Weapon, round.GetDraft(3).Step);
            yield return Shot("arme");
            yield return Tap(pads[0].buttonSouth); yield return Tap(pads[1].buttonSouth); yield return Tap(pads[3].buttonSouth);
            yield return Until(() => AllAt(round, DraftStep.Spell), 5f);
            Assert.IsTrue(AllAt(round, DraftStep.Spell), "then the first spell");

            // ---- the spell
            yield return Tap(pads[3].buttonSouth);
            Assert.AreEqual(DraftStep.Done, round.GetDraft(3).Step, "player 3 is done and waits for the others");
            Assert.AreEqual(DraftStep.Spell, round.GetDraft(0).Step);
            yield return Shot("sort");
            yield return Tap(pads[0].buttonSouth); yield return Tap(pads[1].buttonSouth); yield return Tap(pads[2].buttonSouth);
            yield return Until(() => round.Phase == RoundPhase.Active, 20f);
            Assert.AreEqual(RoundPhase.Active, round.Phase);
            var world = GameplayWorldHost.Instance.World;
            for (int id = 0; id < 4; id++)
            {
                Assert.IsNotNull(world.GetPlayer(id).Kit.Weapon, "player " + id + " holds a weapon");
                Assert.IsNotNull(world.GetPlayer(id).Kit.Spell(0) ?? world.GetPlayer(id).Kit.Spell(1), "player " + id + " has a spell");
            }
            yield return Fight(host, round, world, pads, hud);
            yield return Cards(host, round, world, pads, hud);
            yield return VoteAndPodium(host, round, world, pads, hud);
            yield return Unload();
        }

        static void KillOthers(GameplayWorld world)
        {
            for (int id = 1; id < 4; id++)
                for (int k = 0; k < 40 && world.GetPlayer(id).State == PlayerLifeState.Alive; k++) world.DealDirectDamage(0, id, 500f, AugTag.MELEE);
        }

        // The spells are drawn at random: a player in his Glaçon cannot be hurt, wait for him to come out.
        static bool AnyoneInIce(GameplayWorld world)
        {
            for (int id = 1; id < 4; id++) if (world.GetPlayer(id).IceBlock) return true;
            return false;
        }

        // The HUD of the fight: bar, notches, timer; a spell pressed during its recharge shows its icon for 0.6 s.
        IEnumerator Fight(MatchHost host, RoundController round, GameplayWorld world, Gamepad[] pads, MatchHud hud)
        {
            for (float t = Time.realtimeSinceStartup + 1.2f; Time.realtimeSinceStartup < t;) yield return null;
            var sim = world.GetPlayer(1);
            int before = sim.RefusedCount;
            var spellButton = ButtonOf(pads[1], Carrier.Spell1);
            for (int tries = 0; tries < 3 && sim.Kit.Spell(0) != null && sim.RefusedCount == before; tries++)
            {
                for (int press = 0; press < 2; press++)
                {
                    Press(spellButton); yield return new WaitForSecondsRealtime(0.12f);
                    Release(spellButton); yield return new WaitForSecondsRealtime(0.12f);
                }
            }
            if (sim.Kit.Spell(0) != null) Assert.Greater(sim.RefusedCount, before, "a spell pressed during its recharge is refused");
            yield return Shot("combat");
            yield return Until(() => !AnyoneInIce(world), 10f);
            KillOthers(world);
            yield return Until(() => round.Phase == RoundPhase.RoundEnd, 10f);
            yield return null; yield return null;
            yield return Shot("score");
            yield return Until(() => round.Phase == RoundPhase.Draft, 30f);
        }

        // Round 2 is won again: the crown comes up and the vote opens; the pads vote, then the match is won in round 3.
        IEnumerator VoteAndPodium(MatchHost host, RoundController round, GameplayWorld world, Gamepad[] pads, MatchHud hud)
        {
            // round 2 is won (plain draft), round 3 is the first where the crown can come
            KillOthers(world);
            yield return Until(() => round.Phase == RoundPhase.Draft, 20f);
            for (int id = 0; id < 4; id++) FinishDraft(round, world, id);
            yield return Until(() => round.Phase == RoundPhase.Active, 20f);
            KillOthers(world);
            yield return Until(() => round.Phase == RoundPhase.Vote || round.Phase == RoundPhase.RoundEnd, 10f);
            yield return Until(() => round.Phase == RoundPhase.Vote, 10f);
            Assert.AreEqual(RoundPhase.Vote, round.Phase, "the crown opens the vote");
            Assert.AreEqual(4, round.VoteCards.Count, "four cards at the centre");
            yield return null; yield return null;
            yield return Tap(pads[1].dpad.right); yield return Tap(pads[1].dpad.right);
            yield return Tap(pads[1].buttonSouth);
            yield return Tap(pads[2].buttonSouth);
            yield return Tap(pads[3].dpad.right);
            yield return Tap(pads[3].buttonSouth);
            Assert.AreEqual(2, round.GetVoteOf(1), "pad 1 votes for the third card");
            Assert.AreEqual(0, round.GetVoteOf(2));
            yield return Shot("vote");
            yield return Until(() => round.Phase != RoundPhase.Vote, 20f);
            yield return Until(() => round.Phase == RoundPhase.Draft, 20f);
            for (int id = 0; id < 4; id++) FinishDraft(round, world, id);
            yield return Until(() => round.Phase == RoundPhase.Active, 20f);
            KillOthers(world);
            yield return Until(() => round.Phase == RoundPhase.MatchEnd, 20f);
            Assert.AreEqual(0, round.MatchWinnerId);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("podium");
        }

        // One card per round, then "Sur quoi ?" for the PlayStation player with a refused press first.
        IEnumerator Cards(MatchHost host, RoundController round, GameplayWorld world, Gamepad[] pads, MatchHud hud)
        {
            Assert.AreEqual(RoundPhase.Draft, round.Phase, "the cards open");
            Assert.AreEqual(DraftStep.Card, round.GetDraft(0).Step);
            // find a card that goes on an action for player 0 (reroll with the Triangle until there is one)
            var draft = round.GetDraft(0);
            int pick = -1;
            for (int attempt = 0; attempt < 4 && pick < 0; attempt++)
            {
                for (int c = 0; c < draft.Cards.Count; c++)
                    if (draft.Cards[c] != null && draft.Cards[c].transformation && world.GetPlayer(0).Kit.FirstFree(draft.Cards[c]) != Carrier.None) { pick = c; break; }
                if (pick < 0) { yield return Tap(pads[0].buttonNorth); draft = round.GetDraft(0); }
            }
            yield return Shot("cartes");
            Assert.GreaterOrEqual(pick, 0, "a card that goes on a button");
            Assert.AreEqual(DraftStep.Card, draft.Step, "still at the cards after the capture (time left " + round.ChoiceTimeLeft(0) + ")");
            for (int i = 0; i < pick; i++) yield return Tap(pads[0].dpad.right);
            Assert.AreEqual(DraftStep.Card, draft.Step, "before the press, pick " + pick + ", card " + draft.Cards[pick].id);
            yield return Tap(pads[0].buttonSouth);
            Assert.AreEqual(DraftStep.Carrier, draft.Step, "the question comes up; pick " + pick + " chosen " + draft.ChosenIndex + " card " + draft.Cards[pick].id + " manual " + draft.Manual + " hasChosen " + draft.HasChosen + " cards " + draft.Cards.Count);
            yield return null; yield return null;
            yield return Shot("sur-quoi");
            var card = draft.Offers[draft.ChosenIndex].Card;
            var kit = world.GetPlayer(0).Kit;
            Carrier refused = Carrier.None;
            for (int c = 1; c < Carriers.Count && refused == Carrier.None; c++) if (!kit.CanPlace(card, (Carrier)c)) refused = (Carrier)c;
            if (refused != Carrier.None && refused != Carrier.Parry)
            {
                yield return Tap(ButtonOf(pads[0], refused));
                Assert.AreEqual(DraftStep.Carrier, draft.Step, "a refused press changes nothing");
                Assert.IsNotNull(hud.RefusalNoteOf(0), "a refused action says why");
                yield return Shot("sur-quoi-refus");
            }
            // Triangle takes the card back, then the card goes where it fits
            yield return Tap(pads[0].buttonNorth);
            Assert.AreEqual(DraftStep.Card, draft.Step, "Triangle takes the card back");
            yield return Tap(pads[0].buttonSouth);
            Assert.AreEqual(DraftStep.Carrier, draft.Step);
            var fits = kit.FirstFree(card);
            yield return Tap(ButtonOf(pads[0], fits));
            Assert.IsTrue(draft.Step == DraftStep.Done || draft.HasChosen || draft.Pick > 0, "the card is placed");
            Assert.IsNotNull(kit.Loadout(fits), "the action holds cards");
            Assert.IsTrue(System.Linq.Enumerable.Any(kit.Loadout(fits).Instances, i => i.Definition == card), "the card is on the action");
            yield return null; yield return null;
            yield return Shot("choisi"); // this quarter keeps the card and its action while the others still choose
            for (int id = 0; id < 4; id++) FinishDraft(round, world, id);
            yield return Until(() => round.Phase == RoundPhase.Active, 20f);
            Assert.AreEqual(RoundPhase.Active, round.Phase);
        }
    }
}
