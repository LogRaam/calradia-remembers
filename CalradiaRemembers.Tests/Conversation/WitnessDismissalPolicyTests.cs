// Code written by Gabriel Mailhot, 07/12/2026.
// Modslave (Discord, 07/12/2026) asked Rhagaea for a private word in her own hall and a lesser lord refused to leave and
// took over the conversation. The privacy path modelled no standing, so no rule sent him out. This policy decides which
// witnesses the main character can dismiss by authority alone: their own vassals, and anyone standing in their own hall.
// What breaks if it is wrong: a queen cannot clear her hall for a private word (a vassal defies her, as Modslave hit), or
// at the other extreme a peer or a rival is silently thrown out of a room that is not the main character's to command.
// Gabriel named exactly two grounds, liege and venue; these pin that it is those two and nothing softer.

#region

using CalradiaRemembers.Logic.Conversation;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Conversation
{
   [TestFixture]
   public sealed class WitnessDismissalPolicyTests
   {
      // STAKE: Modslave's exact case. Rhagaea is Oros's liege; when she grants the player privacy he must leave at her
      // word, not keep talking. If this returned false, a vassal could defy his queen, which is what the player reported.
      [Test]
      public void GIVEN_the_main_is_the_witness_liege_WHEN_deciding_THEN_the_witness_must_leave()
      {
         WitnessDismissalPolicy.MustLeave(new WitnessDismissalFacts {MainIsWitnessLiege = true}).Should().BeTrue();
      }

      // STAKE: a private word in the ruler's own hall. A guest of lower standing cannot insist on staying where the
      // host holds the seat, so the main character's ownership of the venue is enough to send them out.
      [Test]
      public void GIVEN_the_talk_is_in_the_mains_own_hall_WHEN_deciding_THEN_the_witness_must_leave()
      {
         WitnessDismissalPolicy.MustLeave(new WitnessDismissalFacts {MainOwnsTheVenue = true}).Should().BeTrue();
      }

      // STAKE: both grounds at once (a vassal in his liege's hall) is still a dismissal, never an accidental double-negative.
      [Test]
      public void GIVEN_both_grounds_hold_WHEN_deciding_THEN_the_witness_must_leave()
      {
         WitnessDismissalPolicy.MustLeave(new WitnessDismissalFacts {MainIsWitnessLiege = true, MainOwnsTheVenue = true}).Should().BeTrue();
      }

      // STAKE: a peer or a rival in neutral ground. The main character has no authority over them, so they are NOT thrown
      // out by this rule; they keep the floor and the ordinary ask (the character's own grant-or-refuse) decides. Throwing
      // them out here would command another lord's own person, which Gabriel's 03/10/2026 ruling forbids.
      [Test]
      public void GIVEN_neither_liege_nor_venue_WHEN_deciding_THEN_the_witness_is_not_forced_out()
      {
         WitnessDismissalPolicy.MustLeave(new WitnessDismissalFacts {MainIsWitnessLiege = false, MainOwnsTheVenue = false}).Should().BeFalse();
      }

      // STAKE: a null fact must never silently clear a room (fail safe toward keeping the witness, never toward an unasked-for ejection).
      [Test]
      public void GIVEN_no_facts_WHEN_deciding_THEN_the_witness_is_not_forced_out()
      {
         WitnessDismissalPolicy.MustLeave(null).Should().BeFalse();
      }
   }
}
