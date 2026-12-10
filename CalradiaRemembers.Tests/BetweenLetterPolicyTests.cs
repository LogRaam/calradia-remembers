// Code written by Gabriel Mailhot, 09/12/2026.
// A letter between two characters, neither of them the player (CrLetters.SendBetween). tashmetu (Discord, 08/12/2026): "One
// of our mods would like lords to write to each other, not only to the player, and those letters to be something that can be
// caught on the road." Gabriel: "go". If these rules are wrong, a mod's letter goes to the player by the wrong door, a rider
// stuck on a coast holds a letter forever, the save fills with old letters, or a lord remembers a letter he never received.

#region

using CalradiaRemembers.Logic.Letters;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class BetweenLetterPolicyTests
   {
      private static BetweenLetterRequest Fine() => new() {
         HasCampaign = true, HasBoth = true, BodyLength = 120, SenderMayWrite = true, RecipientMayReceive = true
      };

      // STAKE: the ordinary case tashmetu asked for, one lord writing to another, is sent.
      [Test]
      public void GIVEN_two_lords_who_may_write_and_receive_WHEN_a_letter_is_asked_THEN_it_is_sent()
      {
         BetweenLetterPolicy.RefusalOf(Fine()).Should().BeNull();
      }

      // STAKE: a letter to or from the player has its own door (Deliver, the player's own letters); sent here it would
      // ride to no one and never open in the player's letter window.
      [Test]
      public void GIVEN_the_player_as_one_of_the_two_WHEN_a_letter_is_asked_THEN_it_is_refused()
      {
         BetweenLetterPolicy.RefusalOf(new BetweenLetterRequest {
            HasCampaign = true, HasBoth = true, PlayerIsOne = true, BodyLength = 120, SenderMayWrite = true, RecipientMayReceive = true
         }).Should().Contain("player");
      }

      // STAKE: a dead or captive recipient cannot be ridden to; the mod hears no at once instead of a letter that hangs.
      [Test]
      public void GIVEN_a_recipient_who_cannot_receive_WHEN_a_letter_is_asked_THEN_it_is_refused()
      {
         BetweenLetterPolicy.RefusalOf(new BetweenLetterRequest {
            HasCampaign = true, HasBoth = true, BodyLength = 120, SenderMayWrite = true, RecipientMayReceive = false
         }).Should().Contain("recipient");
      }

      // STAKE: the same bound as Deliver: a letter, not a book, since the save keeps every one.
      [Test]
      public void GIVEN_a_body_over_the_bound_WHEN_a_letter_is_asked_THEN_it_is_refused()
      {
         BetweenLetterPolicy.RefusalOf(new BetweenLetterRequest {
            HasCampaign = true, HasBoth = true, BodyLength = BetweenLetterPolicy.MaxBodyLength + 1, SenderMayWrite = true, RecipientMayReceive = true
         }).Should().NotBeNull();
      }

      // STAKE: a rider stuck on a coast must not hold the letter forever; past the grace it is handed over anyway.
      [Test]
      public void GIVEN_a_courier_still_on_the_road_WHEN_its_day_and_the_grace_pass_THEN_the_letter_is_due()
      {
         BetweenLetterPolicy.DueByDate(new BetweenLetterTiming {Today = 14, DeliveryDay = 10, RidesOnMap = true}).Should().BeTrue();
         BetweenLetterPolicy.DueByDate(new BetweenLetterTiming {Today = 13, DeliveryDay = 10, RidesOnMap = true}).Should().BeFalse();
      }

      // STAKE: tashmetu's lighter version, a delay the mod chooses with its own rider: the letter arrives on that day.
      [Test]
      public void GIVEN_a_letter_with_no_rider_WHEN_its_day_comes_THEN_it_is_due()
      {
         BetweenLetterPolicy.DueByDate(new BetweenLetterTiming {Today = 10, DeliveryDay = 10, RidesOnMap = false}).Should().BeTrue();
      }

      // STAKE: a mod cannot set a letter a year out by mistake, nor in the past.
      [Test]
      public void GIVEN_a_delay_out_of_bounds_WHEN_clamped_THEN_it_stays_between_today_and_the_bound()
      {
         BetweenLetterPolicy.ClampDays(-3).Should().Be(0);
         BetweenLetterPolicy.ClampDays(500).Should().Be(BetweenLetterPolicy.MaxDays);
      }

      // STAKE: lords writing each other would fill the save; a finished letter is let go, one on the road never.
      [Test]
      public void GIVEN_letters_finished_long_ago_or_still_on_the_road_WHEN_the_store_is_pruned_THEN_only_the_old_finished_go()
      {
         BetweenLetterPolicy.MayForget(200, 200 - BetweenLetterPolicy.KeepDays).Should().BeTrue();
         BetweenLetterPolicy.MayForget(200, 199).Should().BeFalse();
         BetweenLetterPolicy.MayForget(200, null).Should().BeFalse();
      }

      // STAKE: a character remembers what the letter said, enough to speak of it, without the save carrying the whole body
      // in every memory.
      [Test]
      public void GIVEN_a_long_body_WHEN_remembered_THEN_it_is_cut_at_a_word_and_kept_on_one_line()
      {
         string body = "My lord,\n\n" + string.Join(" ", System.Linq.Enumerable.Repeat("the grain of Sargot", 40));

         string excerpt = BetweenLetterPolicy.Excerpt(body);

         excerpt.Length.Should().BeLessThanOrEqualTo(BetweenLetterPolicy.ExcerptLength + 3);
         excerpt.Should().StartWith("My lord, the grain").And.EndWith("...").And.NotContain("\n");
      }

      // STAKE (tashmetu): the recipient remembers receiving it, the sender writing it, and whoever caught it reading it;
      // the three are told apart, so no one remembers a letter they never had.
      [Test]
      public void GIVEN_a_letter_WHEN_each_one_remembers_it_THEN_the_sender_wrote_the_recipient_received_and_the_reader_took_it()
      {
         BetweenLetterPolicy.SenderMemory("Count Aldric", "Come to Sargot.").Should().Be("Wrote a letter to Count Aldric: \"Come to Sargot.\"");
         BetweenLetterPolicy.RecipientMemory("Lady Ira", "Come to Sargot.").Should().Be("Received a letter from Lady Ira: \"Come to Sargot.\"");
         BetweenLetterPolicy.ReaderMemory(new BetweenLetterNames {Sender = "Lady Ira", Recipient = "Count Aldric"}, "Come to Sargot.").Should().Contain("Lady Ira had written to Count Aldric").And.Contain("Come to Sargot.");
      }
   }
}
