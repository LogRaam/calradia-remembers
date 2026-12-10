// Code written by Gabriel Mailhot, 10/12/2026.
// What SpouseLongingPolicy decides: when a spouse or consort away from the player writes that she misses them. Once a
// half-year, near its end (Gabriel 10/12/2026). If it is wrong, a wife writes the same letter again and again (Kamen,
// Discord 10/12/2026: "My wife literally wrote me 3 letters bcs i didnt reply"), or writes at the start of an absence.

#region

using CalradiaRemembers.Logic.Letters;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class SpouseLongingPolicyTests
   {
      private static int Half => SpouseLongingPolicy.HalfYearDays;

      // STAKE: Gabriel 10/12/2026: "une seule fois au 6 mois". The same half-year as the awaiting-reply wait.
      [Test]
      public void GIVEN_the_game_calendar_WHEN_reading_the_period_THEN_it_is_the_awaiting_reply_half_year()
      {
         SpouseLongingPolicy.HalfYearDays.Should().Be(AwaitingReplyPolicy.SilenceDays);
         SpouseLongingPolicy.AbsenceBeforeWriting.Should().Be(Half - SpouseLongingPolicy.LateWindowDays);
      }

      // STAKE: Gabriel 10/12/2026: "vers la fin des 6 mois et non au debut". Five days apart is not missing someone.
      [Test]
      public void GIVEN_a_short_absence_WHEN_judging_THEN_she_does_not_write_yet()
      {
         SpouseLongingPolicy.MayWrite(new SpouseLongingFacts {Today = 105, LastContactDay = 100}).Should().BeFalse();
         SpouseLongingPolicy.MayWrite(new SpouseLongingFacts {Today = 100 + SpouseLongingPolicy.AbsenceBeforeWriting - 1, LastContactDay = 100}).Should().BeFalse();
      }

      // STAKE: near the end of the half-year apart, she writes, so a long absence is not silent.
      [Test]
      public void GIVEN_an_absence_near_the_end_of_the_half_year_WHEN_judging_THEN_she_may_write()
      {
         SpouseLongingPolicy.MayWrite(new SpouseLongingFacts {Today = 100 + SpouseLongingPolicy.AbsenceBeforeWriting, LastContactDay = 100}).Should().BeTrue();
      }

      // STAKE: Kamen's report: her own letter must not start a new short wait; the next comes a half-year later, not a week.
      [Test]
      public void GIVEN_she_wrote_less_than_a_half_year_ago_WHEN_the_absence_goes_on_THEN_she_does_not_write_again()
      {
         SpouseLongingPolicy.MayWrite(new SpouseLongingFacts {Today = 100 + Half + 10, LastContactDay = 100, LastLongingLetterDay = 100 + Half - 7}).Should().BeFalse();
      }

      // STAKE: a long absence keeps its rhythm: one letter each half-year, not one ever.
      [Test]
      public void GIVEN_a_half_year_since_her_last_letter_and_still_apart_WHEN_judging_THEN_she_may_write_again()
      {
         SpouseLongingPolicy.MayWrite(new SpouseLongingFacts {Today = 200 + Half, LastContactDay = 100, LastLongingLetterDay = 200}).Should().BeTrue();
      }

      // STAKE: the player who talked with her or wrote to her lately is not missed yet, whenever her last letter was.
      [Test]
      public void GIVEN_recent_contact_WHEN_her_last_letter_is_old_THEN_she_does_not_write()
      {
         SpouseLongingPolicy.MayWrite(new SpouseLongingFacts {Today = 300, LastContactDay = 290, LastLongingLetterDay = 10}).Should().BeFalse();
      }

      // STAKE: a vanilla marriage with no talk ever recorded still lets her write, once a half-year.
      [Test]
      public void GIVEN_no_contact_ever_recorded_WHEN_judging_THEN_only_the_half_year_since_her_letter_counts()
      {
         SpouseLongingPolicy.MayWrite(new SpouseLongingFacts {Today = 50}).Should().BeTrue();
         SpouseLongingPolicy.MayWrite(new SpouseLongingFacts {Today = 50, LastLongingLetterDay = 40}).Should().BeFalse();
      }
   }
}
