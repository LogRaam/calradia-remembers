// Code written by Gabriel Mailhot, 15/12/2026.
// whiskeypatt (Discord, 15/12/2026): "Was in an army under Leader marching to siege, a NPC in the same army sent a letter
// saying how the army fought a battle and won, and to find them at X location if im around. Im literally attached to the
// same army as them, and participated in the same battle." The congratulation left by courier while the two were apart and
// arrived once they marched together: nothing looked again at arrival. Gabriel (15/12/2026): "une lettre c'est pour couvrir
// de la distance. Pas de lettre si dans la même armée, les gens peuvent se parler parce qu'ils sont à proximité. [...] il
// faudrait que le joueur et le NPC soient à une certaine distance." And, on a letter already on the road when the two come
// near: "plutôt que de retenir on devrait livrer quand même. Mais on jette les lettres qui ne font que parler." One courier
// day is the distance (Gabriel: "ça me va").

#region

using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Letters
{
    /// <summary>Where a letter's sender stands from the player.</summary>
    public sealed class LetterNearnessFacts
    {
        /// <summary>The sender is beside the player: same party, same army, or the same town or castle.</summary>
        public bool Beside { get; init; }

        /// <summary>A courier's travel time from the sender to the player, in days; negative when no position could be read.</summary>
        public float TravelDays { get; init; } = -1f;
    }

    /// <summary>A letter covers distance: between people near enough to talk, a letter that only talks is not sent.</summary>
    public static class LetterNearnessPolicy
    {
        /// <summary>TUNE: closer than this many courier days, the two would ride over and talk rather than write (Gabriel, 15/12/2026).</summary>
        public const float NearWithinDays = 1f;

        /// <summary>True when the sender is near enough to the player to talk instead of writing. An unread position is not near.</summary>
        public static bool IsNear(LetterNearnessFacts facts)
        {
            if (facts == null) return false;

            return facts.Beside || (facts.TravelDays >= 0f && facts.TravelDays < NearWithinDays);
        }

        /// <summary>
        ///   True for a letter that only talks (congratulations, news, longing, a reproach, a report): nothing in the game
        ///   hangs on it, so between two people who are near it is dropped. Every other letter (an offer, a proposal, a
        ///   summons, a demand, a birth, a threat, another mod's) is delivered anyway, whatever the distance. A reply to a
        ///   letter the player wrote is never dropped: the player chose to write.
        /// </summary>
        public static bool OnlyTalks(LetterReason reason)
        {
            switch (reason)
            {
                case LetterReason.TournamentVictory:
                case LetterReason.BattleVictory:
                case LetterReason.TournamentResult:
                case LetterReason.RealmTidings:
                case LetterReason.RomanticCorrespondence:
                case LetterReason.SpouseCorrespondence:
                case LetterReason.AwaitingReply:
                case LetterReason.AbandonedReproach:
                case LetterReason.VillagesSpared:
                case LetterReason.InterceptionMissed:
                case LetterReason.PatrolReport:
                case LetterReason.StanceFavor:
                case LetterReason.StanceHostility:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True when this letter is dropped rather than sent or delivered: it only talks and its sender is near.</summary>
        public static bool DropsAsNear(LetterReason reason, LetterNearnessFacts facts) => OnlyTalks(reason) && IsNear(facts);
    }
}
