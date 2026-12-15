// Code written by Gabriel Mailhot, 10/07/2026.
// Player report (2026-07-10): after marrying the mother of his child, a player kept getting child-support
// demand letters from her while she rode in his own party, escalating all the way to a divorce for "unpaid
// support". Two rulings fixed here: the player's own spouse never duns him for their shared child (kept in the
// household, not a courier debt), and nobody riding beside the player writes ANY birth letter at all (the game
// already shows the birth in person). LetterTriggerEvaluator gates both the announcement and the support
// request on these two booleans; get either wrong and the divorce-for-unpaid-support spiral returns.

#region

using System.Collections.Generic;
using CalradiaRemembers.Logic;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class BirthLetterPolicyTests
    {
        // A courier letter announcing a birth the player just watched happen beside him (or the game's own
        // birth notice already covers) would be absurd; presence alone must suppress the letter.
        [Test]
        public void GIVEN_the_mother_rides_with_the_player_WHEN_a_child_is_born_THEN_no_announcement_letter_is_sent()
        {
            BirthLetterPolicy.ShouldSendAnnouncement(true).Should().BeFalse();
        }

        // The mirror case: a genuinely absent mother must still get her fond note out ("you have a son"), or the
        // presence guard above would over-fire and silently swallow every birth announcement, present or not.
        [Test]
        public void GIVEN_the_mother_is_far_from_the_player_WHEN_a_child_is_born_THEN_a_fond_announcement_is_sent()
        {
            BirthLetterPolicy.ShouldSendAnnouncement(false).Should().BeTrue();
        }

        // The exact bug from the player report: the player's own wife, mother of a shared legitimate child,
        // must never send a support demand even while she is away from him, or the divorce-for-unpaid-support
        // spiral this ruling closed reopens.
        [Test]
        public void GIVEN_the_players_own_spouse_gives_birth_apart_WHEN_deciding_support_THEN_she_never_dun_him()
        {
            BirthLetterPolicy.ShouldRequestChildSupport(new BirthLetterFacts {IsLegitimate = true}).Should().BeFalse();
        }

        // Pins the opposite side of the legitimacy boundary: an actual out-of-wedlock mother apart from the
        // player is the one real case this request exists for, so the fix above must not have swallowed her too.
        [Test]
        public void GIVEN_a_child_born_outside_marriage_and_the_mother_apart_WHEN_deciding_support_THEN_she_may_ask()
        {
            BirthLetterPolicy.ShouldRequestChildSupport(new BirthLetterFacts()).Should().BeTrue();
        }

        // No mother sends a courier to someone travelling beside her (production doc): presence must suppress
        // the support demand regardless of legitimacy, so this is checked independently of the marital-status
        // gate proven by the two tests above.
        [Test]
        public void GIVEN_the_mother_rides_with_the_player_WHEN_deciding_support_THEN_she_never_writes_for_it()
        {
            // Beside him, whether the child is legitimate or not, no support demand goes out by courier.
            BirthLetterPolicy.ShouldRequestChildSupport(new BirthLetterFacts {MotherIsWithPlayer = true}).Should().BeFalse();
            BirthLetterPolicy.ShouldRequestChildSupport(new BirthLetterFacts {MotherIsWithPlayer = true, IsLegitimate = true}).Should().BeFalse();
        }

        // whiskeypatt (Discord, 12/12/2026): "Theres a high regard and max attraction between us. Out of the blue she sends a
        // letter 'our son thrives, pay 750 for upkeep'". STAKE: a lover bills the man she loves like a debt collector.
        [Test]
        public void GIVEN_a_mother_in_a_romance_with_the_player_WHEN_deciding_support_THEN_she_sends_no_bill()
        {
            BirthLetterPolicy.ShouldRequestChildSupport(new BirthLetterFacts {InRomanceWithPlayer = true}).Should().BeFalse();
        }

        // Gabriel (14/12/2026): the bond decides the tone, and a warm regard is a bond even without a courtship.
        // STAKE: a close friend who bore his child sends the same cold demand as a stranger.
        [Test]
        public void GIVEN_a_mother_whose_regard_is_warm_WHEN_deciding_support_THEN_she_sends_no_bill()
        {
            BirthLetterPolicy.ShouldRequestChildSupport(new BirthLetterFacts {MotherRegardForPlayer = BirthLetterPolicy.DearRegard}).Should().BeFalse();
        }

        // The other side of the warm boundary: below it, the mother of a child he did not stay for may still ask.
        // STAKE: the bond rule swallowing every bill, so a cool or wronged mother never asks for the child's keep.
        [Test]
        public void GIVEN_a_mother_whose_regard_is_just_below_warm_WHEN_deciding_support_THEN_she_may_ask()
        {
            BirthLetterPolicy.ShouldRequestChildSupport(new BirthLetterFacts {MotherRegardForPlayer = BirthLetterPolicy.DearRegard - 1}).Should().BeTrue();
        }

        // Every mother here shares a child with the player, so sharing it cannot count as holding him dear.
        // STAKE: reading the child itself as the bond would cancel every bill.
        [Test]
        public void GIVEN_no_romance_and_a_neutral_regard_WHEN_asked_whether_she_holds_him_dear_THEN_she_does_not()
        {
            BirthLetterPolicy.HoldsThePlayerDear(new BirthLetterFacts()).Should().BeFalse();
        }

        // Gabriel (14/12/2026): "annonce d'abord". STAKE: the bill reaches the player before he knows the child exists.
        [Test]
        public void GIVEN_her_announcement_is_still_scheduled_WHEN_the_bill_is_due_THEN_the_bill_waits()
        {
            BirthLetterPolicy.WaitsForTheAnnouncement(LetterReason.ChildSupportRequest,
                new List<LetterReason> {LetterReason.BirthAnnouncement, LetterReason.ChildSupportRequest}).Should().BeTrue();
        }

        // A bill queued before this rule has no announcement scheduled beside it. STAKE: it would wait forever.
        [Test]
        public void GIVEN_no_announcement_is_scheduled_WHEN_the_bill_is_due_THEN_it_goes()
        {
            BirthLetterPolicy.WaitsForTheAnnouncement(LetterReason.ChildSupportRequest,
                new List<LetterReason> {LetterReason.ChildSupportRequest}).Should().BeFalse();
        }

        // Only the bill waits on the announcement. STAKE: the announcement waiting on itself and never going out.
        [Test]
        public void GIVEN_the_announcement_itself_WHEN_due_THEN_it_never_waits_for_an_announcement()
        {
            BirthLetterPolicy.WaitsForTheAnnouncement(LetterReason.BirthAnnouncement,
                new List<LetterReason> {LetterReason.BirthAnnouncement}).Should().BeFalse();
        }

        // Gabriel (14/12/2026): "un montant d'argent m'aiderait beaucoup a assurer sa protection". STAKE: the mother who holds him
        // dear goes silent instead of asking, or sends the 750 demand after all.
        [Test]
        public void GIVEN_a_mother_who_holds_him_dear_apart_from_him_WHEN_the_child_is_born_THEN_she_asks_for_help_and_sends_no_demand()
        {
            var dear = new BirthLetterFacts {InRomanceWithPlayer = true};
            BirthLetterPolicy.ShouldAskForHelp(dear).Should().BeTrue();
            BirthLetterPolicy.ShouldRequestChildSupport(dear).Should().BeFalse();
        }

        // STAKE: a cool mother's demand turned soft, or his own wife writing to ask for help with their shared child.
        [Test]
        public void GIVEN_a_cool_mother_or_his_wife_WHEN_the_child_is_born_THEN_neither_asks_for_help()
        {
            BirthLetterPolicy.ShouldAskForHelp(new BirthLetterFacts()).Should().BeFalse();
            BirthLetterPolicy.ShouldAskForHelp(new BirthLetterFacts {IsLegitimate = true, InRomanceWithPlayer = true}).Should().BeFalse();
        }

        // Gabriel (14/12/2026): no letter about money before the child is told. STAKE: the loving ask arrives before the birth news.
        [Test]
        public void GIVEN_her_announcement_is_still_scheduled_WHEN_the_help_request_is_due_THEN_it_waits()
        {
            BirthLetterPolicy.WaitsForTheAnnouncement(LetterReason.ChildHelpRequest,
                new List<LetterReason> {LetterReason.BirthAnnouncement}).Should().BeTrue();
        }

        private static PregnancyLetterFacts Pregnant(bool dear = true, bool told = false, bool withHim = false, bool wife = false, int elapsed = 10)
            => new() {
                Mother = new BirthLetterFacts {InRomanceWithPlayer = dear, MotherIsWithPlayer = withHim, IsLegitimate = wife},
                FatherIsPlayer = true, ElapsedDays = elapsed, TotalDurationDays = 36, AlreadyToldOfThisPregnancy = told
            };

        // whiskeypatt (12/12/2026): "she didnt mention anything about being pregnant". STAKE: a lover carries his child in silence.
        [Test]
        public void GIVEN_a_mother_who_holds_him_dear_and_knows_she_carries_his_child_WHEN_deciding_THEN_she_writes_to_tell_him()
        {
            BirthLetterPolicy.ShouldAnnouncePregnancy(Pregnant()).Should().BeTrue();
        }

        // STAKE: the same pregnancy told every day until the birth.
        [Test]
        public void GIVEN_she_already_told_him_of_this_pregnancy_WHEN_deciding_THEN_she_writes_no_second_letter()
        {
            BirthLetterPolicy.ShouldAnnouncePregnancy(Pregnant(told: true)).Should().BeFalse();
        }

        // Gabriel (14/12/2026): only the mothers who hold him dear. STAKE: a cool or wronged mother breaks her own silence.
        [Test]
        public void GIVEN_a_mother_who_does_not_hold_him_dear_WHEN_deciding_THEN_she_keeps_it_to_herself()
        {
            BirthLetterPolicy.ShouldAnnouncePregnancy(Pregnant(dear: false)).Should().BeFalse();
        }

        // STAKE: a letter to a man riding beside her, his own wife writing what he can see, or a letter before she knows.
        [Test]
        public void GIVEN_she_is_with_him_or_his_wife_or_does_not_know_yet_WHEN_deciding_THEN_no_letter_goes()
        {
            BirthLetterPolicy.ShouldAnnouncePregnancy(Pregnant(withHim: true)).Should().BeFalse();
            BirthLetterPolicy.ShouldAnnouncePregnancy(Pregnant(wife: true)).Should().BeFalse();
            BirthLetterPolicy.ShouldAnnouncePregnancy(Pregnant(elapsed: 2)).Should().BeFalse();
        }
    }
}
