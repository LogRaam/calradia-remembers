// Code written by Gabriel Mailhot, 05/12/2026.
// ChatGameEndPlan decides what is torn down when the game ends with a CR conversation still open (quit to the main menu).
// lpsalce (Nexus, 04/12/2026): the regard header stayed on screen after quitting to the menu, and the next CR conversation
// in any save crashed until the game was restarted. Traced to the chat's close never running on that road: the layer was
// left on its screen and the next load only forgot the references. If this plan is wrong, either the dead window stays
// drawn and the next one is built beside it (the crash he met), or the teardown touches a screen the engine has already
// destroyed (a native crash of our own making), or popping takes another mod's screen away.

#region

using System.Collections.Generic;
using CalradiaRemembers.Logic.Chat;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Chat
{
   [TestFixture]
   public sealed class ChatGameEndPlanTests
   {
      // STAKE: lpsalce's report. A window laid over a live screen is taken off it, so nothing of it (the header with the
      // regard line) is still drawn on the main menu.
      [Test]
      public void GIVEN_a_window_on_a_live_screen_WHEN_the_game_ends_THEN_its_layer_is_taken_off_and_nothing_stays_drawn()
         => Plan(recorded: true, alive: true, onScreen: true).Should().ContainInOrder(ChatGameEndStep.ReleaseMovie, ChatGameEndStep.RemoveLayer);

      // STAKE: "Reloading doesn't help": the next load must start clean, so everything the window left behind is forgotten,
      // and forgetting comes last, after the engine has been handed back what was alive.
      [Test]
      public void GIVEN_any_window_WHEN_the_game_ends_THEN_everything_it_left_is_forgotten_last()
         => Plan(recorded: true, alive: true, onScreen: true).Should().EndWith(ChatGameEndStep.ForgetEverything);

      // STAKE: a cleanup must not become a crash of its own: a screen the engine already destroyed is not touched, even if
      // it still lists the layer (a finalized screen keeps its layer list, the v2.5.6 ghost lesson).
      [Test]
      public void GIVEN_a_screen_already_torn_down_WHEN_the_game_ends_THEN_the_engine_is_not_touched_but_all_is_forgotten()
      {
         IReadOnlyList<ChatGameEndStep> plan = Plan(recorded: true, alive: false, onScreen: true);

         plan.Should().NotContain(new[] {ChatGameEndStep.ReleaseMovie, ChatGameEndStep.RemoveLayer, ChatGameEndStep.PopOwnScreen});
         plan.Should().Contain(ChatGameEndStep.ForgetEverything);
      }

      // STAKE: the replies still being written, the video and the portraits belong to the conversation that ended; left
      // running they would land in the next save's window.
      [Test]
      public void GIVEN_a_window_WHEN_the_game_ends_THEN_its_replies_video_and_portraits_are_stopped_first()
         => Plan(recorded: true, alive: false, onScreen: false).Should()
            .StartWith(new[] {ChatGameEndStep.CancelReplies, ChatGameEndStep.StopVideo, ChatGameEndStep.ReleasePortraits});

      // STAKE: the council's own screen is popped when it is on top, so the menu is not left under a dead chat screen.
      [Test]
      public void GIVEN_the_council_screen_on_top_WHEN_the_game_ends_THEN_it_is_popped()
         => Plan(recorded: true, ownScreen: true, alive: true, onScreen: true, onTop: true).Should().Contain(ChatGameEndStep.PopOwnScreen);

      // STAKE: never pop someone else's screen: when another screen is on top, the chat's own is left to the engine.
      [Test]
      public void GIVEN_the_council_screen_not_on_top_WHEN_the_game_ends_THEN_no_screen_is_popped()
         => Plan(recorded: true, ownScreen: true, alive: true, onScreen: true, onTop: false).Should().NotContain(ChatGameEndStep.PopOwnScreen);

      // STAKE: a window laid over another screen is never popped: that screen is the game's, not ours.
      [Test]
      public void GIVEN_a_window_laid_over_another_screen_WHEN_the_game_ends_THEN_that_screen_is_never_popped()
         => Plan(recorded: true, ownScreen: false, alive: true, onScreen: true, onTop: true).Should().NotContain(ChatGameEndStep.PopOwnScreen);

      // STAKE: with no window open, the game end still forgets the leftovers (queued work, flags) and touches nothing else.
      [Test]
      public void GIVEN_no_window_open_WHEN_the_game_ends_THEN_it_only_forgets()
         => Plan(recorded: false, alive: true, onScreen: true).Should().Equal(ChatGameEndStep.ForgetEverything);

      // STAKE: no facts at all must still forget, never crash the game end.
      [Test]
      public void GIVEN_no_facts_WHEN_the_game_ends_THEN_it_only_forgets()
         => ChatGameEndPlan.For(null).Should().Equal(ChatGameEndStep.ForgetEverything);

      private static IReadOnlyList<ChatGameEndStep> Plan(bool recorded, bool alive, bool onScreen, bool ownScreen = false, bool onTop = false)
         => ChatGameEndPlan.For(new ChatGameEndFacts {
            WindowRecorded = recorded, OnItsOwnScreen = ownScreen, ScreenAlive = alive, LayerOnScreen = onScreen, OwnScreenOnTop = onTop
         });
   }
}
