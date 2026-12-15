// Code written by Gabriel Mailhot, 09/08/2026.
// Pins the captivity clause appended to a kinsman in an NPC's RELATIONSHIPS block. Born from a player
// report: a parent called the player a liar for claiming to hold their child, because the relationships
// prompt named the captured child with no captivity marker at all. These tests fix the exact wording that
// closes that denial, and guard the free-kin default so ordinary family lines are never decorated.

#region

using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class CaptiveKinDescriberTests
    {
        // The whole point of the fix: when the player holds the kin, the clause must name the listener as the
        // captor, so the NPC cannot truthfully deny it. This is the exact line that stops the "you are a liar"
        // reply the player reported.
        [Test]
        public void GIVEN_a_kinsman_the_player_holds_WHEN_marking_THEN_the_listener_is_named_the_captor()
        {
            CaptiveKinDescriber.Marker(isPrisoner: true, heldByPlayer: true)
                .Should().Be(" (whom you currently hold prisoner)");
        }

        // A kin captured by someone OTHER than the player is still captive, and the NPC should know it (word of
        // a taken child travels), but the clause must NOT accuse the listener, who did not take them.
        [Test]
        public void GIVEN_a_kinsman_held_by_someone_else_WHEN_marking_THEN_it_reads_a_plain_captivity()
        {
            CaptiveKinDescriber.Marker(isPrisoner: true, heldByPlayer: false)
                .Should().Be(" (currently held prisoner)");
        }

        // The overwhelmingly common case: a free relative must produce NO clause, so ordinary family lines are
        // byte-for-byte what they were before this feature. A stray marker here would clutter every prompt.
        [Test]
        public void GIVEN_a_free_kinsman_WHEN_marking_THEN_no_clause_is_added()
        {
            CaptiveKinDescriber.Marker(isPrisoner: false, heldByPlayer: false).Should().BeEmpty();
        }

        // A defensive edge: the captor flag is meaningless when the kin is not a prisoner at all (a caller could
        // pass a stale heldByPlayer). Not-a-prisoner must win, so a freed hero never reads as still held.
        [Test]
        public void GIVEN_a_free_kinsman_with_a_stale_captor_flag_WHEN_marking_THEN_still_no_clause()
        {
            CaptiveKinDescriber.Marker(isPrisoner: false, heldByPlayer: true).Should().BeEmpty();
        }

        // whiskeypatt (Discord, 15/12/2026): a son put his father "a year in a lord's cell" while the father rode the
        // map, and his sister knew nothing of it. STAKE: with only "currently held prisoner" the model invents the
        // captor, the place and the time, and two children invent different ones. Named from the game, they agree.
        [Test]
        public void GIVEN_a_father_held_in_a_dungeon_WHEN_marking_THEN_the_captor_the_place_and_the_time_are_named()
        {
            CaptiveKinDescriber.Clause(new CaptiveKinFacts {IsPrisoner = true, HeldBy = "Derthert of the dey Meroc", HeldAt = "Pravend", DaysHeld = 10})
                .Should().Be(" (currently held prisoner by Derthert of the dey Meroc in the dungeon of Pravend, for some weeks now)");
        }

        // STAKE: a captive carried in a lord's party on the move has no dungeon; naming one would send the player to
        // a castle where the kinsman is not.
        [Test]
        public void GIVEN_a_kinsman_held_in_a_party_WHEN_marking_THEN_no_dungeon_is_named()
        {
            CaptiveKinDescriber.Clause(new CaptiveKinFacts {IsPrisoner = true, HeldBy = "Looters", DaysHeld = 1})
                .Should().Be(" (currently held prisoner by Looters, for a few days)");
        }

        // STAKE: the player is the captor; the parent must still know it is the listener, now also for how long.
        [Test]
        public void GIVEN_a_kinsman_the_player_has_held_for_months_WHEN_marking_THEN_the_listener_and_the_time_are_named()
        {
            CaptiveKinDescriber.Clause(new CaptiveKinFacts {IsPrisoner = true, HeldByPlayer = true, HeldBy = "ignored", DaysHeld = 40})
                .Should().Be(" (whom you currently hold prisoner, for months now)");
        }

        // STAKE: a freed father must read as free, whatever stale captor fact a caller passes.
        [Test]
        public void GIVEN_a_freed_kinsman_with_stale_captivity_facts_WHEN_marking_THEN_no_clause()
        {
            CaptiveKinDescriber.Clause(new CaptiveKinFacts {IsPrisoner = false, HeldBy = "Lord X", HeldAt = "Pravend", DaysHeld = 90}).Should().BeEmpty();
        }

        // STAKE (whiskeypatt): with no marker the model was free to make a free father a captive. The family line now
        // ends on the rule, and it must forbid inventing exactly what he saw invented.
        [Test]
        public void GIVEN_the_free_kin_rule_WHEN_read_THEN_it_says_unmarked_kin_are_free_and_forbids_inventing_a_captivity()
        {
            CaptiveKinDescriber.FreeKinRule.Should().Contain("is free today").And.Contain("Never invent a captivity");
        }

        // STAKE: one game year is 84 days; "for more than a year" before that would repeat the very claim reported.
        [TestCase(0, "for a few days")]
        [TestCase(2, "for a few days")]
        [TestCase(3, "for some weeks now")]
        [TestCase(20, "for some weeks now")]
        [TestCase(21, "for months now")]
        [TestCase(83, "for months now")]
        [TestCase(84, "for more than a year")]
        [TestCase(-1, "for a while now")]
        public void GIVEN_days_in_captivity_WHEN_phrased_THEN_the_band_is_the_game_year_s(int days, string expected)
        {
            CaptivityDuration.Phrase(days).Should().Be(expected);
        }
    }
}
