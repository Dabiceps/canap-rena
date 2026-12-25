using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.UI;

namespace CanapRena.Match
{
    /// <summary>Tells the choice screen the rank of the round and the cards a meta card gave or erased (coordination/sessions/raretes.md).</summary>
    public sealed partial class MatchHost
    {
        int _roundRank;

        void TellRarity(RoundEvent e)
        {
            switch (e.Kind)
            {
                case RoundEventKind.RarityRolled:
                    _roundRank = e.AugmentationId == "RAR_PRISMATIC" ? 3 : e.AugmentationId == "RAR_GOLD" ? 2 : e.AugmentationId == "RAR_SILVER" ? 1 : 0;
                    break;
                case RoundEventKind.DraftOpened:
                    if (_round.RoundRarityId == null) _roundRank = 0; // the first choice has no rank
                    RarityFeed.RoundRank = () => _roundRank;
                    RarityFeed.Clear();
                    break;
                case RoundEventKind.CardChanged:
                    var carrier = (Carrier)e.CardIndex;
                    bool gained = e.Amount > 0f;
                    string spell = Carriers.IsSpell(carrier) ? GameplayWorldHost.Instance?.World?.GetPlayer(e.PlayerId)?.Kit.Spell(Carriers.SpellSlot(carrier))?.id : null;
                    RarityFeed.Report(new MetaChange(e.PlayerId, e.AugmentationId, RankOfChange(e, gained), gained, spell, carrier));
                    break;
            }
        }

        int RankOfChange(RoundEvent e, bool gained)
        {
            var changes = _round.GetDraft(e.PlayerId)?.Changes;
            for (int i = 0; changes != null && i < changes.Count; i++)
                if (changes[i].Gained == gained && changes[i].Card != null && changes[i].Card.id == e.AugmentationId) return RarityStyle.RankOf(changes[i].Card.rarity);
            return 0;
        }
    }
}
