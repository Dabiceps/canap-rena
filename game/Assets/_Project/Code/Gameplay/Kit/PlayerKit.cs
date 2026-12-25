using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// What a player carries: one weapon, four spell slots, and for each carrier (strike, dash, parry, spells) its own
    /// transformations and stat sheet, laid over the player's. A transformation only sees the triggers of its carrier.
    /// </summary>
    public sealed partial class PlayerKit
    {
        readonly PlayerSimulation _player;
        readonly IEffectWorld _world;
        readonly IAugmentationEventSink _events;
        readonly StatSheet[] _sheets = new StatSheet[Carriers.Count];
        readonly AugmentationLoadout[] _loadouts = new AugmentationLoadout[Carriers.Count];
        readonly SpellDefinition[] _spells = new SpellDefinition[Carriers.SpellSlots];

        internal PlayerKit(PlayerSimulation player, IEffectWorld world, IAugmentationEventSink events)
        {
            _player = player;
            _world = world;
            _events = events;
        }

        /// <summary>Null = the light sword of PlayerTuning.</summary>
        public WeaponDefinition Weapon { get; private set; }

        /// <summary>Null on slot 0 = the base projectile; null elsewhere = empty slot.</summary>
        public SpellDefinition Spell(int slot) => slot >= 0 && slot < _spells.Length ? _spells[slot] : null;

        /// <summary>Slot 0 always casts something (the base projectile until a spell is chosen).</summary>
        public bool HasSpell(int slot) => slot == 0 || Spell(slot) != null;

        /// <summary>First slot without a chosen spell, -1 when the four are taken.</summary>
        public int FreeSpellSlot()
        {
            for (int i = 0; i < _spells.Length; i++) if (_spells[i] == null) return i;
            return -1;
        }

        public bool Knows(SpellDefinition spell)
        {
            for (int i = 0; i < _spells.Length; i++) if (_spells[i] == spell) return true;
            return false;
        }

        /// <summary>The stats of a carrier: the player's, then the weapon's or spell's values, then the carrier's cards.</summary>
        public StatSheet Stats(Carrier carrier) => carrier == Carrier.None ? _player.Stats : _sheets[(int)carrier] ?? _player.Stats;

        /// <summary>Cards posed on a carrier; null when there is none yet (None = the player's global loadout).</summary>
        public AugmentationLoadout Loadout(Carrier carrier) => carrier == Carrier.None ? _player.Loadout : _loadouts[(int)carrier];

        StatSheet Sheet(Carrier carrier)
        {
            int i = (int)carrier;
            if (_sheets[i] == null)
            {
                _sheets[i] = new StatSheet(_player.Stats);
                _loadouts[i] = new AugmentationLoadout(_player.Id, _sheets[i], _world, _events, tracksLineage: true);
            }
            return _sheets[i];
        }

        public void SetWeapon(WeaponDefinition weapon)
        {
            Weapon = weapon;
            if (weapon == null) return;
            var s = Sheet(Carrier.Strike);
            s.SetBase(StatIds.StrikeDamage, weapon.damage);
            s.SetBase(StatIds.StrikeArc, weapon.arc);
            s.SetBase(StatIds.StrikeRange, weapon.range);
            s.SetBase(StatIds.StrikeKnockback, weapon.knockback);
        }

        /// <summary>
        /// A weapon card (ARMES §7): the weapon changes, the posed transformations and the weapon variant stay, and the new weapon
        /// brings a silver transformation (or levels up a posed one when the 3 places are taken).
        /// </summary>
        public void SwapWeapon(WeaponDefinition weapon, AugmentationDefinition bonus, IReadOnlyList<AugmentationDefinition> all)
        {
            if (weapon == null) return;
            SetWeapon(weapon); // the variant stays: it takes the shape of the new weapon (client rule: every card works with every weapon)
            if (bonus == null) return;
            if (Place(bonus, Carrier.Strike)) return;
            var strike = _loadouts[(int)Carrier.Strike];
            if (strike == null) return;
            for (int i = 0; i < strike.Instances.Count; i++)
                if (!strike.Instances[i].IsMaxLevel) { strike.Acquire(strike.Instances[i].Definition); return; }
        }

        /// <summary>
        /// Chaos: every posed transformation changes carrier at random (a place that takes it, none = it stays where it was). Levels are kept.
        /// Deterministic: the order only depends on the seed.
        /// </summary>
        public void Reshuffle(ulong seed)
        {
            var cards = new List<AugmentationInstance>();
            var origin = new List<Carrier>();
            for (int c = 1; c < Carriers.Count; c++)
            {
                var l = _loadouts[c];
                if (l == null) continue;
                foreach (var i in l.Instances) { cards.Add(i); origin.Add((Carrier)c); }
            }
            var levels = new List<int>();
            foreach (var i in cards) levels.Add(i.Level);
            for (int n = 0; n < cards.Count; n++) _loadouts[(int)origin[n]].Remove(cards[n].Definition);
            ulong state = seed | 1UL;
            int Next(int max) { state ^= state << 13; state ^= state >> 7; state ^= state << 17; return (int)(state % (ulong)max); }
            var order = new List<int>();
            for (int n = 0; n < cards.Count; n++) order.Add(n);
            for (int n = order.Count - 1; n > 0; n--) { int k = Next(n + 1); (order[n], order[k]) = (order[k], order[n]); }
            var carriers = new List<Carrier>();
            foreach (int n in order)
            {
                var card = cards[n].Definition;
                carriers.Clear();
                for (int c = 1; c < Carriers.Count; c++) if (CanPlace(card, (Carrier)c)) carriers.Add((Carrier)c);
                var target = carriers.Count > 0 ? carriers[Next(carriers.Count)] : origin[n];
                for (int lv = 0; lv < levels[n]; lv++) Place(card, target);
            }
        }

        /// <summary>True when a draft may offer this card now: a weapon card never for the weapon in hand, a weapon variant only for it.</summary>
        public bool IsOfferable(AugmentationDefinition card, int round)
        {
            if (card == null) return false;
            if (!string.IsNullOrEmpty(card.grantsWeaponId)) return round >= 2 && (Weapon == null || Weapon.id != card.grantsWeaponId);
            if (!string.IsNullOrEmpty(card.weaponId)) return round >= 4 && Weapon != null && card.WorksWithWeapon(Weapon.id); // a variant is offered with every weapon it has been adapted to
            return true;
        }

        /// <summary>Puts a spell in a slot. The cards already posed on that slot stay (replacing keeps the build).</summary>
        public void SetSpell(int slot, SpellDefinition spell)
        {
            if (slot < 0 || slot >= _spells.Length || spell == null) return;
            _spells[slot] = spell;
            var s = Sheet(Carriers.Spell(slot));
            s.SetBase(StatIds.SpellCooldown, spell.cooldown);
            s.SetBase(StatIds.SpellDamage, spell.damage);
            s.SetBase(StatIds.SpellSpeed, spell.speed);
            s.SetBase(StatIds.SpellRange, spell.range);
            s.SetBase(StatIds.SpellRadius, spell.radius);
            s.SetBase(StatIds.SpellKnockback, spell.knockback);
            if (spell.pierce > 0) s.SetBase(StatIds.Pierce, spell.pierce);
        }

        /// <summary>Places taken on a carrier (a level up takes none).</summary>
        /// <summary>True when a card of this carrier needs to touch (element, lifesteal, kill): see AugmentationDefinition.contact.</summary>
        public bool HasContact(Carrier carrier)
        {
            var instances = Loadout(carrier)?.Instances;
            if (instances == null) return false;
            for (int i = 0; i < instances.Count; i++) if (instances[i].Definition != null && instances[i].Definition.contact) return true;
            return false;
        }

        /// <summary>Takes every card off a carrier (try mode, tests). The spell stays.</summary>
        public void ClearCards(Carrier carrier)
        {
            var loadout = Loadout(carrier);
            if (loadout == null || carrier == Carrier.None) return;
            var all = new List<AugmentationInstance>(loadout.Instances);
            for (int i = 0; i < all.Count; i++) loadout.Remove(all[i].Definition);
        }

        public int PlacesUsed(Carrier carrier) => carrier == Carrier.None ? 0 : _loadouts[(int)carrier]?.Instances.Count ?? 0;

        /// <summary>True when the card can go there: right kind of carrier, spell present, a free place or a level to gain.</summary>
        public bool CanPlace(AugmentationDefinition card, Carrier carrier)
        {
            if (card == null || !card.transformation || (card.accepts & Carriers.MaskOf(carrier)) == 0) return false;
            if (Carriers.IsSpell(carrier))
            {
                int slot = Carriers.SpellSlot(carrier);
                if (!HasSpell(slot)) return false;
                var spell = Spell(slot);
                var form = spell != null ? spell.form : SpellForm.Projectile; // the base projectile before a spell is chosen
                if (!(spell != null ? spell.Takes(card) : card.AcceptsForm((int)form)) || (spell?.shape != null && spell.shape.Refuses(card.id))) return false;
            }
            var owned = _loadouts[(int)carrier]?.Find(card);
            if (owned != null) return !owned.IsMaxLevel;
            return PlacesUsed(carrier) < Carriers.Places(carrier);
        }

        public bool Place(AugmentationDefinition card, Carrier carrier)
        {
            if (!CanPlace(card, carrier)) return false;
            Sheet(carrier);
            _loadouts[(int)carrier].Acquire(card);
            return true;
        }

        /// <summary>First carrier (strike, dash, parry, spells 1-4) that can take the card; None = no place.</summary>
        public Carrier FirstFree(AugmentationDefinition card)
        {
            // A card already posed somewhere is levelled up there first; else the first free place that takes it.
            for (int c = 1; c < Carriers.Count; c++) if (_loadouts[c]?.Find(card) != null && CanPlace(card, (Carrier)c)) return (Carrier)c;
            for (int c = 1; c < Carriers.Count; c++) if (CanPlace(card, (Carrier)c)) return (Carrier)c;
            return Carrier.None;
        }

        /// <summary>Copies of a card across every carrier and the player (draft: offer it while some place can still take it).</summary>
        internal void Tick(float dt, TriggerArgs args)
        {
            for (int c = 1; c < Carriers.Count; c++)
            {
                if (_loadouts[c] == null) continue;
                args.Carrier = (Carrier)c;
                _loadouts[c].Tick(dt, in args);
            }
        }
    }
}
