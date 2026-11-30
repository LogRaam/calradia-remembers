// Code written by Gabriel Mailhot, 30/11/2026.
// EntryOfferTimingPolicy decides when an audience offered on entering a settlement may be raised. Juddon (Nexus,
// 13/11/2026): docking at Omor in the War Sails story, the offer opened behind the story's loading screen and the game
// waited forever for an answer nobody could see. If this is wrong, the popup hides behind a loading screen or a scene again,
// or the offer never comes on an ordinary visit.

#region

using CalradiaRemembers.Logic.Initiative;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class EntryOfferTimingPolicyTests
   {
      private static EntryOfferFrame Clean(int inARow, int waited = 0)
         => new() {OnTheMap = true, StillThere = true, CleanFramesInARow = inARow, FramesWaited = waited};

      // STAKE (Juddon): while a loading screen is up, or another screen is in front, the offer waits; it is never raised there.
      [Test]
      public void GIVEN_a_loading_screen_or_another_screen_WHEN_the_offer_waits_THEN_it_keeps_waiting_and_starts_its_count_over()
      {
         var loading = new EntryOfferFrame {OnTheMap = true, Loading = true, StillThere = true, CleanFramesInARow = 15};
         EntryOfferTimingPolicy.Next(loading).Should().Be(EntryOfferStep.Wait);
         EntryOfferTimingPolicy.CleanFramesAfter(loading).Should().Be(0);
         EntryOfferTimingPolicy.Next(new EntryOfferFrame {OnTheMap = false, StillThere = true}).Should().Be(EntryOfferStep.Wait);
      }

      // STAKE: an ordinary visit still gets its offer, once the map has stood still a moment.
      [Test]
      public void GIVEN_the_map_settled_WHEN_enough_clean_frames_passed_THEN_the_offer_is_raised()
      {
         EntryOfferTimingPolicy.Next(Clean(0)).Should().Be(EntryOfferStep.Wait);
         EntryOfferTimingPolicy.Next(Clean(EntryOfferTimingPolicy.StableFrames - 1)).Should().Be(EntryOfferStep.Offer);
      }

      // STAKE (Juddon): a story scene or a conversation that starts first, or leaving, or waiting too long, drops the offer.
      [Test]
      public void GIVEN_a_scene_a_departure_or_a_long_wait_WHEN_judged_THEN_the_offer_is_dropped()
      {
         EntryOfferTimingPolicy.Next(new EntryOfferFrame {OnTheMap = true, StillThere = true, SceneOrConversation = true}).Should().Be(EntryOfferStep.GiveUp);
         EntryOfferTimingPolicy.Next(new EntryOfferFrame {OnTheMap = true, StillThere = false}).Should().Be(EntryOfferStep.GiveUp);
         EntryOfferTimingPolicy.Next(Clean(5, EntryOfferTimingPolicy.MaxFrames)).Should().Be(EntryOfferStep.GiveUp);
      }
   }
}
