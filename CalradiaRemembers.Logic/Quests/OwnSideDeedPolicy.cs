// Code written by Gabriel Mailhot, 16/12/2026.
// A hostile deed against the player's own side is never a task. whiskeypatt (Discord, 16/12/2026): "I spoke in council to
// relieve a village that was being raided, and instead got a mission to raid the village... my own village lol". The
// council's deeds hold no "relieve" or "defend", so the model took raid_village, and the quest bound any village it named,
// the player's own included, with the player's own realm as the enemy. Gabriel (16/12/2026): refuse it. The game itself
// will not let a party raid or besiege its own realm's places, so such a task could only hang in the journal.
// Deeds aimed at a PLACE or a SIDE only: a deed aimed at a person (attack, capture, execute a lord) may target a rival
// inside the player's own realm, and is left as it was.

#region

using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Quests
{
    /// <summary>A task offer's deed and the side it is aimed at, beside the player's own side.</summary>
    public sealed class OwnSideDeedFacts
    {
        /// <summary>The deed the task asks.</summary>
        public QuestType Deed { get; init; }

        /// <summary>The top-level side (realm, or a clan in no realm) the deed is aimed at, by id; null when unbound.</summary>
        public string TargetSideId { get; init; }

        /// <summary>The player's own top-level side (their realm, or their clan in no realm), by id; null when unknown.</summary>
        public string PlayerSideId { get; init; }
    }

    /// <summary>Whether a task offer asks the player to strike their own side. Pure.</summary>
    public static class OwnSideDeedPolicy
    {
        /// <summary>The deed is aimed at a place or a side (not a person) and that side is the player's own.</summary>
        public static bool AimsAtOwnSide(OwnSideDeedFacts facts)
            => facts != null && IsAimedAtAPlaceOrASide(facts.Deed)
               && !string.IsNullOrEmpty(facts.TargetSideId) && !string.IsNullOrEmpty(facts.PlayerSideId)
               && string.Equals(facts.TargetSideId, facts.PlayerSideId, System.StringComparison.Ordinal);

        private static bool IsAimedAtAPlaceOrASide(QuestType deed)
        {
            switch (deed)
            {
                case QuestType.RaidVillage:
                case QuestType.Siege:
                case QuestType.AttackFaction:
                case QuestType.AttackCaravan:
                case QuestType.DeclareWar:
                    return true;
                default:
                    return false;
            }
        }
    }
}
