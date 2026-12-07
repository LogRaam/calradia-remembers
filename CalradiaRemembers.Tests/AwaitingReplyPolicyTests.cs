// Code written by Gabriel Mailhot, 03/12/2026.

#region

using CalradiaRemembers.Logic.Letters;
using FluentAssertions;
using NpcMemoryService.Core.Calendar;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class AwaitingReplyPolicyTests
   {
      // Gabriel 03/12/2026: "5 jours c'est trop court. Je dirais 6 mois." Mail in Calradia is not a text message.
      [Test]
      public void GIVEN_the_game_calendar_WHEN_reading_the_wait_THEN_it_is_half_a_year()
      {
         AwaitingReplyPolicy.SilenceDays.Should().Be(WorldCalendar.DaysPerYear / 2);
      }

      // The old wait: a love letter left five days, or a whole season, no longer draws "your silence weighs on me".
      [TestCase(5)]
      [TestCase(21)]
      public void GIVEN_a_short_silence_WHEN_judging_THEN_no_follow_up(int days)
      {
         AwaitingReplyPolicy.SilenceIsLongEnough(100 + days, 100).Should().BeFalse();
      }

      [Test]
      public void GIVEN_half_a_year_of_silence_WHEN_judging_THEN_a_follow_up_may_be_written()
      {
         AwaitingReplyPolicy.SilenceIsLongEnough(100 + AwaitingReplyPolicy.SilenceDays, 100).Should().BeTrue();
         AwaitingReplyPolicy.SilenceIsLongEnough(100 + AwaitingReplyPolicy.SilenceDays - 1, 100).Should().BeFalse();
      }

      // Gabriel 03/12/2026: one "your silence weighs on me" per silence, not one per unanswered letter.
      [Test]
      public void GIVEN_one_unanswered_letter_already_followed_up_WHEN_another_goes_unanswered_THEN_no_second_follow_up()
      {
         AwaitingReplyPolicy.FollowUpAlreadySentThisSilence(new[] {
            new LoveLetterState(10, false, true), new LoveLetterState(30, false, false)
         }).Should().BeTrue();
      }

      // Answering any letter ends the silence: a follow-up from before it does not count against the next.
      [Test]
      public void GIVEN_a_follow_up_before_the_player_answered_WHEN_a_new_silence_starts_THEN_a_follow_up_may_come_again()
      {
         AwaitingReplyPolicy.FollowUpAlreadySentThisSilence(new[] {
            new LoveLetterState(10, false, true), new LoveLetterState(20, true, false), new LoveLetterState(30, false, false)
         }).Should().BeFalse();
      }

      // STAKE: bdionysis80 (Discord, 07/12/2026): Dame Silvina wrote "near a month, no answer has come" two days after they
      // had exchanged letters about their son. A reply in another thread ends the silence of an older love letter.
      [Test]
      public void GIVEN_a_reply_to_another_of_her_letters_after_the_love_letter_WHEN_judging_THEN_the_player_has_spoken()
      {
         AwaitingReplyPolicy.PlayerSpokeSince(new PlayerContactFacts {DeliveredDay = 10, AnsweredLetterDeliveryDays = new[] {52}}).Should().BeTrue();
      }

      // STAKE: a letter the player wrote her unbidden, or a talk face to face, is an answer too.
      [Test]
      public void GIVEN_an_own_letter_or_a_talk_after_the_love_letter_WHEN_judging_THEN_the_player_has_spoken()
      {
         AwaitingReplyPolicy.PlayerSpokeSince(new PlayerContactFacts {DeliveredDay = 10, OwnLetterSentDays = new[] {30}}).Should().BeTrue();
         AwaitingReplyPolicy.PlayerSpokeSince(new PlayerContactFacts {DeliveredDay = 10, ConversationDays = new[] {10}}).Should().BeTrue();
      }

      // STAKE: a real silence must still draw its follow-up: what the player said BEFORE the love letter arrived answers nothing.
      [Test]
      public void GIVEN_only_contact_from_before_the_love_letter_WHEN_judging_THEN_the_silence_holds()
      {
         AwaitingReplyPolicy.PlayerSpokeSince(new PlayerContactFacts {
            DeliveredDay = 10, AnsweredLetterDeliveryDays = new[] {5}, OwnLetterSentDays = new[] {9}, ConversationDays = new[] {2}
         }).Should().BeFalse();
         AwaitingReplyPolicy.PlayerSpokeSince(new PlayerContactFacts {DeliveredDay = 10}).Should().BeFalse();
      }

      [Test]
      public void GIVEN_no_follow_up_yet_WHEN_judging_THEN_one_may_be_written()
      {
         AwaitingReplyPolicy.FollowUpAlreadySentThisSilence(new[] {
            new LoveLetterState(10, false, false), new LoveLetterState(30, false, false)
         }).Should().BeFalse();
      }
   }
}
