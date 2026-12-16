// Code written by Gabriel Mailhot, 16/12/2026.
// When the world is back after a conversation (WorldBackPolicy), the one wait a tale's question and the house handed to
// an heir both use. Coffee (Discord, 16/12/2026): the tale's question came over a black screen as the conversation
// closed, took no answer, and Escape lost the tale. If this is wrong, what waits runs while the conversation is still
// being taken down (a question that takes no answer, a hand-over under a scene), or never runs at all.

#region

using CalradiaRemembers.Logic;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class WorldBackPolicyTests
   {
      private static WorldBackFacts Back() => new() {OnMapState = true};

      // STAKE: Coffee's black screen: the chat still open when the question is put.
      [Test]
      public void GIVEN_the_chat_still_open_WHEN_asked_whether_the_world_is_back_THEN_it_is_not()
      {
         WorldBackPolicy.IsBack(new WorldBackFacts {ChatOpen = true, OnMapState = true}).Should().BeFalse();
      }

      // STAKE: the conversation's scene or the game's own conversation still being taken down under what runs.
      [Test]
      public void GIVEN_a_scene_or_the_games_conversation_still_running_WHEN_asked_THEN_the_world_is_not_back()
      {
         WorldBackPolicy.IsBack(new WorldBackFacts {MissionRunning = true, OnMapState = true}).Should().BeFalse();
         WorldBackPolicy.IsBack(new WorldBackFacts {GameConversationInProgress = true, OnMapState = true}).Should().BeFalse();
         WorldBackPolicy.IsBack(new WorldBackFacts()).Should().BeFalse();
      }

      // STAKE: the first frame back is still the take-down's last; what waits holds some frames, then runs.
      [Test]
      public void GIVEN_the_world_back_WHEN_frames_pass_THEN_it_has_settled_only_after_the_settle_frames()
      {
         var settled = 0;
         for (var i = 0; i < WorldBackPolicy.SettleFrames - 1; i++) settled = WorldBackPolicy.NextSettledCount(Back(), settled);
         WorldBackPolicy.HasSettled(settled).Should().BeFalse();

         settled = WorldBackPolicy.NextSettledCount(Back(), settled);
         WorldBackPolicy.HasSettled(settled).Should().BeTrue();
      }

      // STAKE: a frame where a scene comes back (another chat opens) must start the wait over, or what waits lands in it.
      [Test]
      public void GIVEN_frames_counted_WHEN_the_world_leaves_again_THEN_the_count_starts_over()
      {
         WorldBackPolicy.NextSettledCount(new WorldBackFacts {ChatOpen = true}, 20).Should().Be(0);
      }

      // STAKE: the duel's square crashed the engine when opened as the chat closed (Thoragoros1, 08/10/2026); it waits
      // the same number of frames as every other road back to the map, not a copy of it that could drift.
      [Test]
      public void GIVEN_the_duel_square_WHEN_its_settling_is_read_THEN_it_is_the_one_world_back_wait()
      {
         CalradiaRemembers.Logic.Duels.DuelStagingSupport.SettleFramesBeforeTheSquare.Should().Be(WorldBackPolicy.SettleFrames);
      }
   }
}
