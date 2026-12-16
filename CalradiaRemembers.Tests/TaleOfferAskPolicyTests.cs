// Code written by Gabriel Mailhot, 16/12/2026.
// When the player is asked to take on a tale a character raised (TaleOfferAskPolicy). Coffee (Discord, 16/12/2026): the
// question came over a black screen as the conversation closed, took no answer, and Escape lost the tale. If this is
// wrong, the question is put while the conversation is still being taken down, or never put at all.

#region

using CalradiaRemembers.Logic.AuthoredQuests;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class TaleOfferAskPolicyTests
   {
      private static TaleOfferAskFacts Back() => new() {OnMapState = true};

      // STAKE: Coffee's black screen: the chat still open when the question is put.
      [Test]
      public void GIVEN_the_chat_still_open_WHEN_asked_whether_the_world_is_back_THEN_it_is_not()
      {
         TaleOfferAskPolicy.WorldIsBack(new TaleOfferAskFacts {ChatOpen = true, OnMapState = true}).Should().BeFalse();
      }

      // STAKE: the conversation's scene or the game's own conversation still being taken down under the question.
      [Test]
      public void GIVEN_a_scene_or_the_games_conversation_still_running_WHEN_asked_THEN_the_world_is_not_back()
      {
         TaleOfferAskPolicy.WorldIsBack(new TaleOfferAskFacts {MissionRunning = true, OnMapState = true}).Should().BeFalse();
         TaleOfferAskPolicy.WorldIsBack(new TaleOfferAskFacts {GameConversationInProgress = true, OnMapState = true}).Should().BeFalse();
         TaleOfferAskPolicy.WorldIsBack(new TaleOfferAskFacts()).Should().BeFalse();
      }

      // STAKE: the first frame back is still the take-down's last; the question waits some frames, then is put.
      [Test]
      public void GIVEN_the_world_back_WHEN_frames_pass_THEN_the_question_is_put_only_after_the_settle_frames()
      {
         var settled = 0;
         for (var i = 0; i < TaleOfferAskPolicy.SettleFrames - 1; i++) settled = TaleOfferAskPolicy.NextSettledCount(Back(), settled);
         TaleOfferAskPolicy.MayAsk(settled).Should().BeFalse();

         settled = TaleOfferAskPolicy.NextSettledCount(Back(), settled);
         TaleOfferAskPolicy.MayAsk(settled).Should().BeTrue();
      }

      // STAKE: a frame where a scene comes back (another chat opens) must start the wait over, or the question lands in it.
      [Test]
      public void GIVEN_frames_counted_WHEN_the_world_leaves_again_THEN_the_count_starts_over()
      {
         TaleOfferAskPolicy.NextSettledCount(new TaleOfferAskFacts {ChatOpen = true}, 20).Should().Be(0);
      }
   }
}
