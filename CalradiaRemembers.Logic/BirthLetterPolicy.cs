// Code written by Gabriel Mailhot, 10/07/2026.
// Player report (2026-07-10): after marrying the mother of his child, a player kept receiving child-support
// demand letters from her while she rode in his own party, escalating to a divorce for "unpaid support". Two
// bugs: a legitimate mother (the player's own spouse) should never dun him for support (the child is shared and
// kept in the household, not a debt collected by courier), and a mother riding beside the player should write
// nothing at all (the game already announces the birth; a letter to someone in your tent is absurd). This is the
// pure decision; the birth event wiring and the save-heal for already-queued letters are mod-side.
// whiskeypatt (Discord, 12/12/2026): "a NPC gave birth to our kid, she didnt mention anything about being pregnant.
// Theres a high regard and max attraction between us. Out of the blue she sends a letter 'our son thrives, pay 750
// for upkeep' ... the hell?" Gabriel (14/12/2026), both rulings: the announcement comes first (it was a mailbox
// candidate that could go stale while the bill was guaranteed), and a mother who holds the player dear (a romance, or
// a warm regard) sends no bill at all; her announcement is the news.

#region

using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Standing;

#endregion

namespace CalradiaRemembers.Logic
{
    /// <summary>What a birth of the player's child is read from, to decide its letters.</summary>
    public sealed class BirthLetterFacts
    {
        /// <summary>The mother rides with the player (beside him, no letter at all).</summary>
        public bool MotherIsWithPlayer { get; init; }

        /// <summary>The mother is the player's own spouse.</summary>
        public bool IsLegitimate { get; init; }

        /// <summary>A romance between the mother and the player is under way (courting or deeper).</summary>
        public bool InRomanceWithPlayer { get; init; }

        /// <summary>The mother's regard for the player, on the mod's own ledger (NpcProfile.ReputationWithPlayer).</summary>
        public int MotherRegardForPlayer { get; init; }
    }

    /// <summary>What a pregnancy is read from, to decide whether the mother writes the player of it.</summary>
    public sealed class PregnancyLetterFacts
    {
        /// <summary>The mother's place, marriage and bond, as for a birth (IsLegitimate: she is the player's own wife).</summary>
        public BirthLetterFacts Mother { get; init; } = new();

        /// <summary>The player is the father of the child she carries.</summary>
        public bool FatherIsPlayer { get; init; }

        /// <summary>Days of the term already run.</summary>
        public int ElapsedDays { get; init; }

        /// <summary>The full term in days; at or below zero, unknown.</summary>
        public int TotalDurationDays { get; init; }

        /// <summary>She already wrote (or has a letter waiting) about this pregnancy, sent on or after its conception day.</summary>
        public bool AlreadyToldOfThisPregnancy { get; init; }
    }

    /// <summary>Pure rules for which letters a birth to the player's child should trigger.</summary>
    public static class BirthLetterPolicy
    {
        /// <summary>The regard at which a mother holds the player dear enough never to bill him: the warm tier.</summary>
        public const int DearRegard = Regard.WarmTier;

        /// <summary>
        ///   A birth announcement letter is sent only when the mother is apart from the player: it is a fond note
        ///   from afar ("you have a son"). When she rides in his own party the game already shows the birth, so a
        ///   letter would be redundant and out of place.
        /// </summary>
        public static bool ShouldSendAnnouncement(bool motherIsWithPlayer)
            => !motherIsWithPlayer;

        /// <summary>
        ///   True when the mother holds the player dear: a romance is under way, or her regard reaches
        ///   <see cref="DearRegard" />. Sharing the child is not enough on its own (every mother here shares one).
        /// </summary>
        public static bool HoldsThePlayerDear(BirthLetterFacts facts)
            => facts != null && (facts.InRomanceWithPlayer || facts.MotherRegardForPlayer >= DearRegard);

        /// <summary>
        ///   A child-support request is sent only for a child born OUTSIDE the player's marriage, only when the
        ///   mother is apart from him, and only when she does not hold him dear. The player's own spouse never demands
        ///   support for their shared child, no mother sends a courier to someone travelling beside her, and a lover
        ///   does not bill the man she loves (whiskeypatt, 12/12/2026).
        /// </summary>
        public static bool ShouldRequestChildSupport(BirthLetterFacts facts)
            => facts != null && !facts.MotherIsWithPlayer && !facts.IsLegitimate && !HoldsThePlayerDear(facts);

        /// <summary>
        ///   A mother who holds the player dear, apart from him and not his wife, asks for help with their child with no fixed
        ///   sum and no quest (Gabriel, 14/12/2026: "je vais m'occuper d'elever notre fils.. un montant d'argent m'aiderait
        ///   beaucoup a assurer sa protection"), where any other such mother sends the 750-denar demand.
        /// </summary>
        public static bool ShouldAskForHelp(BirthLetterFacts facts)
            => facts != null && !facts.MotherIsWithPlayer && !facts.IsLegitimate && HoldsThePlayerDear(facts);

        /// <summary>
        ///   A letter about the child's keep (the demand, or a loving mother's ask) waits while the same mother's birth
        ///   announcement is still to be written: the player learns of the child before he is asked to help with it. Only an
        ///   announcement still scheduled holds it, so one queued before this rule (an old save) never waits forever.
        /// </summary>
        public static bool WaitsForTheAnnouncement(LetterReason reason, IEnumerable<LetterReason> stillScheduled)
            => (reason == LetterReason.ChildSupportRequest || reason == LetterReason.ChildHelpRequest)
               && stillScheduled != null && stillScheduled.Contains(LetterReason.BirthAnnouncement);

        /// <summary>
        ///   She writes to tell the player she carries his child (Gabriel, 14/12/2026: a letter about money breaks the secret,
        ///   so she tells him first; only a mother who holds him dear): the player is the father, she is not his own wife, she is
        ///   apart from him, she knows it by now, and she has not yet told him of THIS pregnancy.
        /// </summary>
        public static bool ShouldAnnouncePregnancy(PregnancyLetterFacts facts)
            => facts != null && facts.FatherIsPlayer && !facts.Mother.IsLegitimate && !facts.Mother.MotherIsWithPlayer
               && HoldsThePlayerDear(facts.Mother) && PregnancyNotePolicy.IsAware(facts.ElapsedDays, facts.TotalDurationDays)
               && !facts.AlreadyToldOfThisPregnancy;
    }
}
