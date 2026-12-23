using System.Collections.Generic;
using System.IO;
using System.Text;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Every transformation on every carrier (KIT §4): either it changes what happens in a scripted exchange, or the card
    /// says it does not accept that carrier (and the kit refuses it). Writes docs/qa/COMBOS.md.
    /// </summary>
    public sealed class CombosMatrixTests
    {
        const float Dt = GameplayTestFactory.Dt;
        const int Steps = 700;

        internal struct Context
        {
            public string Name;
            public Carrier Carrier;
            public string Spell;
        }

        static readonly Context[] Contexts =
        {
            new Context { Name = "Frappe", Carrier = Carrier.Strike },
            new Context { Name = "Dash", Carrier = Carrier.Dash },
            new Context { Name = "Parade", Carrier = Carrier.Parry },
            new Context { Name = "Boule de feu", Carrier = Carrier.Spell1, Spell = "SPELL_FIREBALL" },
            new Context { Name = "Souffle", Carrier = Carrier.Spell1, Spell = "SPELL_BREATH" },
            new Context { Name = "Braises", Carrier = Carrier.Spell1, Spell = "SPELL_EMBERS" },
            new Context { Name = "Pique", Carrier = Carrier.Spell1, Spell = "SPELL_ICE_SPIKE" },
            new Context { Name = "Mur", Carrier = Carrier.Spell1, Spell = "SPELL_FROST_WALL" },
            new Context { Name = "Cercle", Carrier = Carrier.Spell1, Spell = "SPELL_COLD_CIRCLE" },
            new Context { Name = "Éclair", Carrier = Carrier.Spell1, Spell = "SPELL_LIGHTNING" },
            new Context { Name = "Orbe", Carrier = Carrier.Spell1, Spell = "SPELL_STORM_ORB" },
            new Context { Name = "Poteau", Carrier = Carrier.Spell1, Spell = "SPELL_POLE" },
            new Context { Name = "Vague", Carrier = Carrier.Spell1, Spell = "SPELL_WAVE" },
            new Context { Name = "Puits", Carrier = Carrier.Spell1, Spell = "SPELL_WELL" },
            new Context { Name = "Doublure", Carrier = Carrier.Spell1, Spell = "SPELL_DOUBLE" },
            new Context { Name = "Pic fendu", Carrier = Carrier.Spell1, Spell = "SPELL_SPLIT_SPIKE" },
            new Context { Name = "Tornade", Carrier = Carrier.Spell1, Spell = "SPELL_TORNADO" },
            new Context { Name = "Zigzag", Carrier = Carrier.Spell1, Spell = "SPELL_ZIGZAG" },
            new Context { Name = "Muraille", Carrier = Carrier.Spell1, Spell = "SPELL_WALL" },
            new Context { Name = "Vis-à-vis", Carrier = Carrier.Spell1, Spell = "SPELL_SHADOW_OPPOSITE" },
        };

        static RecordingGameplaySink LastSink;
        static bool DebugTrace;
        static string TraceLine = "";
        static AugmentationRegistry _registry;

        static AugmentationRegistry Registry => _registry = _registry ?? AugmentationRegistry.Discover();

        static T Find<T>(IEnumerable<T> all, System.Func<T, bool> match) where T : class
        {
            foreach (var x in all) if (match(x)) return x;
            return null;
        }

        /// <summary>Plays the scripted exchange and returns what happened as a signature, one part per aspect.</summary>
        internal static string[] Play(Context context, AugmentationDefinition card, bool withCard = true, bool withWeak = false, bool offAxis = false, string weaponId = "WEAPON_LIGHT")
        {
            var sink = new RecordingGameplaySink();
            LastSink = sink;
            var world = GameplayTestFactory.World(null, sink);
            // A 15 x 15 floor with a wall of blocks across the north (shots bounce, terrain cards have ground to work on).
            const int size = 25;
            var cells = new TerrainCellKind[size * size];
            var heights = new float[size * size];
            var bouncy = new bool[size * size];
            for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                {
                    bool wall = (z == 24 && x >= 8 && x <= 15) || x == 15;
                    bool gap = (z >= 20 && z <= 23) && x >= 8 && x <= 15; // a strip of void across the way (ice bridge)
                    cells[z * size + x] = wall ? TerrainCellKind.Block : gap ? TerrainCellKind.Void : TerrainCellKind.Floor;
                    heights[z * size + x] = wall ? 3f : 0f;
                    bouncy[z * size + x] = wall;
                }
            world.Terrain = new GridTerrain(size, size, cells, new int[size * size], heights, bouncy);
            var origin = new Vector3(12.5f, 0f, 10.5f);
            var heroTuning = GameplayTestFactory.Tuning();
            heroTuning.maxHealth = 1000f;
            var hero = world.AddPlayer(heroTuning, origin);
            hero.Kit.SetWeapon(Find(KitCatalog.Weapons(), w => w.id == weaponId));
            hero.Kit.SetSpell(0, Find(KitCatalog.Spells(), s => s.id == (context.Spell ?? "SPELL_FIREBALL")));
            var tough = GameplayTestFactory.Tuning();
            tough.maxHealth = 1000f;
            var enemy = world.AddPlayer(tough, origin + new Vector3(0f, 0f, 1.2f));      // in front, hits back
            var far = world.AddPlayer(tough, origin + new Vector3(context.Carrier == Carrier.Dash ? 1.3f : 0f, 0f, 4f));          // further in line
            var side = world.AddPlayer(tough, origin + new Vector3(-1.16f, 0f, -0.55f));   // 75 degrees to the side, 1.2 m
            var behind = world.AddPlayer(tough, origin + new Vector3(1.2f, 0f, -2f));
            world.AddPlayer(tough, origin + new Vector3(-8f, 0f, 1f));                  // far out: a well that grows reaches it
            var diagonal = world.AddPlayer(tough, origin + new Vector3(-3.2f, 0f, 5f));  // off the line of fire
            if (withWeak)
            {
                var weak = GameplayTestFactory.Tuning();
                weak.maxHealth = 5f;
                world.AddPlayer(weak, origin + (context.Spell == "SPELL_WALL" || context.Spell == "SPELL_SHADOW_OPPOSITE" ? new Vector3(-0.5f, 0f, 3.8f) : new Vector3(-0.1f, 0f, 0.9f)));         // dies from any hit: kills happen
            }
            if (card != null)
            {
                // A card that reacts to another effect (an explosion, a bounce) gets that effect beside it, on the same carrier.
                // Aimant à sorts eats the volley it comes with: Multi gives it something to merge (a lone shot has nothing to pull).
                if (card.id == "AUG_SPELL_MAGNET" && Registry.TryGet("AUG_PROJ_MULTI", out var volley)) hero.Kit.Place(volley, context.Carrier);
                foreach (var binding in card.effects)
                {
                    string partner = binding.trigger == TriggerKind.OnExplosion ? "AUG_PROJ_EXPLODE" : binding.trigger == TriggerKind.OnBounce ? "AUG_PROJ_BOUNCE" : null;
                    if (partner != null && partner != card.id && Registry.TryGet(partner, out var other)) { hero.Kit.Place(other, context.Carrier); break; }
                }
                if (withCard && !string.IsNullOrEmpty(card.weaponId) && string.IsNullOrEmpty(card.grantsWeaponId)) hero.Loadout.Acquire(card); // a weapon variant takes no place
                else if (withCard) Assert.IsTrue(hero.Kit.Place(card, context.Carrier), card.id + " on " + context.Name);
            }

            bool ranged = context.Carrier == Carrier.Strike && hero.Kit.Weapon != null && hero.Kit.Weapon.kind != WeaponKind.Melee; // a bow, a crossbow or a disc is also aimed off the line
            for (int t = 0; t < Steps; t++)
            {
                float time = t * Dt;
                var c = new PlayerCommand { Aim = context.Carrier >= Carrier.Spell1 || ranged ? (at(1.8f) ? new Vector2(1f, 0f) : at(2.6f) ? new Vector2(-0.35f, 1f).normalized : at(6.1f) ? (context.Spell == "SPELL_ZIGZAG" || context.Spell == "SPELL_SPLIT_SPIKE" ? new Vector2(1f, 0f) : new Vector2(0f, -1f)) : at(0.05f) && offAxis ? new Vector2(0.55f, 1f).normalized : new Vector2(0f, 1f)) : new Vector2(0f, 1f) };
                bool at(float s) => t == Mathf.RoundToInt(s / Dt);
                switch (context.Carrier)
                {
                    case Carrier.Strike: c.Strike = at(0.05f) || at(0.45f) || at(0.85f) || at(1.25f) || (ranged && (at(1.8f) || at(2.6f))); break;
                    case Carrier.Dash: c.Dash = at(0.05f) || at(0.25f) || at(2.0f) || at(2.2f) || at(4.1f) || at(4.3f) || at(6.1f);
                        c.Move = c.Dash ? new Vector2(0f, 1f) : Vector2.zero; break;
                    case Carrier.Parry: c.Parry = at(0.1f) || at(0.95f); break;
                    default: c.Spell = at(0.05f) || at(1.0f) || at(1.8f) || at(2.6f) || at(6.1f);
                        if (context.Spell == "SPELL_ZIGZAG" && at(5f)) { c.Spell = true; c.Aim = offAxis ? new Vector2(0f, -1f) : new Vector2(1f, 0f); } // to the wall, or to the end of its 14 m before the exchange ends
                        if (context.Spell == "SPELL_SHADOW_OPPOSITE") c.Strike = at(0.4f) || at(0.8f) || at(2.1f) || at(3.0f); // this spell acts when the weapon does
                        break;
                }
                world.SetCommand(hero.Id, c);
                world.SetCommand(enemy.Id, new PlayerCommand { Strike = context.Carrier == Carrier.Parry ? at(0.15f) || at(1.0f) : context.Carrier == Carrier.Dash && (at(0.9f) || at(2.3f) || at(4.3f)), Spell = at(0.83f), Aim = new Vector2(0f, -1f) });
                // The world hurts the hero twice: first to give lifesteal something to heal, later to meet a shield.
                bool hurt = context.Carrier == Carrier.Dash ? t % 25 == 2
                    : context.Carrier >= Carrier.Spell1 ? at(0.02f) || at(1.4f) || at(2.2f) : at(0.02f) || at(0.6f) || at(1.0f);
                if (hurt) world.ApplyHit(behind, hero, new HitInfo { AttackerId = behind.Id, Damage = 15f, Direction = Vector3.forward });
                // Averse shows on the pushes that follow: somebody pushes the one in front.
                if (card != null && card.passive == AugTag.WATER && at(1.7f)) world.ApplyHit(side, far, new HitInfo { AttackerId = side.Id, Damage = 1f, Knockback = 5f, Direction = Vector3.right });
                world.Step(Dt);
                if (DebugTrace && t % 20 == 0) TraceLine += (hero.Position.z - origin.z).ToString("0.0") + (hero.State == PlayerLifeState.Alive ? " " : "x ");
            }

            var sb = new StringBuilder();
            foreach (var p in world.Players) sb.Append(Mathf.Round(p.Health * 10f)).Append(',');
            string health = sb.ToString();
            sb.Clear();
            foreach (var p in world.Players) sb.Append(Mathf.Round(p.Position.x * 20f)).Append(':').Append(Mathf.Round(p.Position.z * 20f)).Append(',');
            string position = sb.ToString();
            sb.Clear();
            foreach (var p in world.Players)
            {
                sb.Append(p.Statuses.All.Count).Append(p.Statuses.IsLocked ? "L" : "").Append(Mathf.Round(p.Statuses.SpeedMultiplier * 100f)).Append(',');
            }
            string status = sb.ToString();
            sb.Clear();
            var kinds = new SortedDictionary<int, int>();
            float parryWindows = 0f;
            foreach (var e in sink.Events)
            {
                kinds.TryGetValue((int)e.Kind, out int n);
                kinds[(int)e.Kind] = n + 1;
                if (e.Kind == GameplayEventKind.ParryStarted) parryWindows += e.Amount;
            }
            foreach (var kv in kinds) sb.Append(kv.Key).Append('x').Append(kv.Value).Append(',');
            sb.Append('w').Append(Mathf.Round(parryWindows * 100f));
            return new[] { health, position, status, sb.ToString(), world.Projectiles.Count.ToString() };
        }

[Test]
        public void EveryTransformation_OnEveryCarrier_DoesSomethingOrIsRefused()
        {
            var cards = new List<AugmentationDefinition>();
            foreach (var d in Registry.All) if (d.transformation) cards.Add(d);
            cards.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            Assert.Greater(cards.Count, 20);


            var md = new StringBuilder();
            md.AppendLine("# Matrice des combos");
            md.AppendLine();
            md.AppendLine("Écrit par `CombosMatrixTests` (ne pas modifier à la main). Chaque transformation est posée seule sur chaque porteur, puis on joue le même échange de 7 s contre 5 cibles (devant, loin, de côté, derrière, en diagonale) sur une arène avec murs qui rebondissent, un vide à traverser et un ennemi qui frappe en retour, et on compare avec le même échange sans carte. Sur un sort, la carte dit aussi quelles formes de sort elle accepte (`spellForms` : projectile, zone, mur, puits, doublure, projectile perforant).");
            md.AppendLine();
            md.AppendLine("- **✔** : la carte change l'échange (la lettre dit ce qui change : H = les PV de quelqu'un, P = les positions, S = les états comme brûlure ou gel, E = les événements du jeu, dont la durée de la fenêtre de parade, O = le nombre de projectiles encore en vol à la fin de l'échange).");
            md.AppendLine("- **✖** : la carte déclare qu'elle n'accepte pas ce porteur (`accepts`), le kit refuse de la poser.");
            md.AppendLine("- **⚠** : acceptée mais sans effet mesurable : c'est un défaut, le test échoue.");
            md.AppendLine();
            md.Append("| Carte |");
            foreach (var c in Contexts) md.Append(' ').Append(c.Name).Append(" |");
            md.AppendLine();
            md.Append("|---|");
            foreach (var c in Contexts) md.Append("---|");
            md.AppendLine();

            var nothing = new List<string>();
            int shown = 0, refused = 0, generalShown = 0, generalCells = 0;
            var noNote = new List<string>();
            var notes = new StringBuilder();
            foreach (var card in cards)
            {
                bool identity = card.accepts == CarrierMask.Strike || card.accepts == CarrierMask.Dash; // a weapon card, a dash card: its carrier is its identity
                bool anyRefusal = false;
                md.Append("| ").Append(card.id.Replace("AUG_", "")).Append(" |");
                for (int i = 0; i < Contexts.Length; i++)
                {
                    var context = Contexts[i];
                    bool accepts = (card.accepts & Carriers.MaskOf(context.Carrier)) != 0;
                    SpellDefinition spellHere = context.Spell != null ? Find(KitCatalog.Spells(), x => x.id == context.Spell) : null;
                    if (accepts && spellHere != null && !card.AcceptsForm((int)spellHere.form)) accepts = false;
                    if (!accepts)
                    {
                        var world = GameplayTestFactory.World();
                        var p = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
                        if (spellHere != null) p.Kit.SetSpell(0, spellHere);
                        Assert.IsFalse(p.Kit.Place(card, context.Carrier), card.id + " must be refused on " + context.Name);
                        md.Append(" ✖ |");
                        refused++;
                        anyRefusal = true;
                        if (!identity) generalCells++;
                        continue;
                    }
                    var what = new StringBuilder();
                    string[] letters = { "H", "P", "S", "E", "O" };
                    foreach (int variant in new[] { 0, 1, 2 }) // 0: the exchange, 1: with a one-blow target (kills), 2: the first cast aimed off the line
                    {
                        var played = Play(context, card, true, variant == 1, variant == 2);
                        var baseline = Play(context, card, false, variant == 1, variant == 2);
                        for (int k = 0; k < played.Length; k++) if (played[k] != baseline[k] && what.ToString().IndexOf(letters[k]) < 0) what.Append(letters[k]);
                    }
                    if (what.Length == 0)
                    {
                        nothing.Add(card.id + " on " + context.Name);
                        md.Append(" ⚠ |");
                    }
                    else
                    {
                        md.Append(" ✔ ").Append(what).Append(" |");
                        shown++;
                        if (!identity) { generalShown++; generalCells++; }
                    }
                }
                md.AppendLine();
                if (anyRefusal)
                {
                    if (string.IsNullOrWhiteSpace(card.refusalNote)) noNote.Add(card.id);
                    else notes.AppendLine("- **" + card.id.Replace("AUG_", "") + "** : " + card.refusalNote);
                }
            }
            md.AppendLine();
            md.AppendLine($"{cards.Count} transformations, {Contexts.Length} contextes : {shown} combinaisons lisibles, {refused} refusées par la carte, {nothing.Count} sans effet.");
            md.AppendLine();
            md.AppendLine($"Cartes générales (hors cartes d'arme et de dash, qui restent propres à leur porteur) : {generalShown} lisibles sur {generalCells + 0} cases, soit {(generalCells > 0 ? 100 * generalShown / generalCells : 0)} %.");
            md.AppendLine();
            md.AppendLine("## Pourquoi un ✖");
            md.AppendLine();
            md.Append(notes);
            md.AppendLine();
            md.AppendLine("Les cartes globales (survie, stats, règles) ne sont pas dans la matrice : elles s'appliquent au joueur, sans porteur.");
            if (nothing.Count > 0)
            {
                md.AppendLine();
                md.AppendLine("## Sans effet (à corriger)");
                foreach (var n in nothing) md.AppendLine("- " + n);
            }

            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "qa", "COMBOS.md"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, md.ToString().Replace("\r\n", "\n"), new UTF8Encoding(false));
            Assert.IsEmpty(noNote, "a card that refuses a carrier must say why (refusalNote): " + string.Join(", ", noNote));
            Assert.GreaterOrEqual(generalShown * 100, generalCells * 75, "at least 75 % of the cells of the general cards must do something");
            Assert.IsEmpty(nothing, "accepted combinations that change nothing:\n" + string.Join("\n", nothing));
        }
    }
}
