// Code written by Gabriel Mailhot, 08/12/2026.
// The director voice's prompt (Wendy, Discord 08/12/2026). It is the omniscient story voice, free of the player's senses.
// Its wall splits along Gabriel's ruling (feedback_invented_personal_memories, 27/11/2026): never invent a GAME fact (the
// game can contradict it), but DO colour untracked private life (the game does not track it). What breaks if the prompt is
// wrong: either the director stays uselessly bound to the player's senses (the point was the off-screen), or it invents
// game facts (schemes, whereabouts: an investigation turned into a wish granted, NPCs into liars), or -- the opposite error
// the first draft made -- it forbids ALL invention and so refuses Wendy's own case ("what is she doing while I sleep", which
// is private life, not a game event). These pin the question carried in, the omniscient framing, the game-fact wall, the
// private-colour licence, the out-of-character framing, the report-not-grant guard, and the empty-grounding fallback.

#region

using System.Collections.Generic;
using CalradiaRemembers.Logic.Perception;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Perception
{
   [TestFixture]
   public sealed class DirectorPromptTests
   {
      // STAKE: the director must see the actual question and know it may speak of the off-screen, or it either guesses blind
      // or refuses what it is there to answer.
      [Test]
      public void GIVEN_a_question_WHEN_building_THEN_it_carries_the_question_and_the_omniscient_off_screen_framing()
      {
         string p = DirectorPrompt.System(new DirectorFacts {PlayerName = "Garreth", Question = "what is Rhagaea plotting?"});

         p.Should().Contain("what is Rhagaea plotting?");
         p.Should().Contain("DIRECTOR");
         p.Should().Contain("Garreth");
         p.Should().Contain("off-screen");
         p.Should().Contain("OUT OF CHARACTER");
      }

      // STAKE: the game-fact wall. The director must never invent a GAME fact (a war, a position, kinship), and must report
      // rather than grant. Without this the channel becomes a way to author schemes and advantages, and NPCs stop being truthful.
      [Test]
      public void GIVEN_any_question_WHEN_building_THEN_it_forbids_inventing_a_game_fact_and_granting()
      {
         string p = DirectorPrompt.System(new DirectorFacts {Question = "where did he go?"});

         p.Should().Contain("GAME FACTS").And.Contain("never invent one");
         p.Should().Contain("at war");    // the kinds of fact it names, so the model knows what the wall covers
         p.Should().Contain("kinship");
         p.Should().Contain("never GRANT");
      }

      // STAKE: the opposite error the first draft made. Gabriel's ruling: untracked private life MAY be invented (the game
      // cannot contradict it). The prompt must grant that licence, or it refuses Wendy's own case -- "what is she doing while
      // I sleep" -- which is private, not a game event.
      [Test]
      public void GIVEN_a_private_life_question_WHEN_building_THEN_it_licenses_colouring_the_private_consistently()
      {
         string p = DirectorPrompt.System(new DirectorFacts {Question = "what is she doing while I sleep?"});

         p.Should().Contain("Private life is yours to colour");
         p.Should().Contain("consistent with the talk");
         p.Should().Contain("while the player sleeps");
      }

      // STAKE: with no game facts handed in, the director must not assert a game fact, yet must still be free to colour the
      // private, not shut down. This is the fail-safe that holds even before rich grounding is wired in.
      [Test]
      public void GIVEN_no_grounding_WHEN_building_THEN_it_asserts_no_game_fact_but_still_colours_the_private()
      {
         string p = DirectorPrompt.System(new DirectorFacts {Question = "what passed while I slept?"});

         p.Should().Contain("No game facts were handed to you here");
         p.Should().Contain("colour only the private");
      }

      // STAKE: when the game DOES hand facts in, they must reach the prompt, or the director cannot answer truthfully from them.
      [Test]
      public void GIVEN_grounding_facts_WHEN_building_THEN_they_appear_under_what_is_known()
      {
         string p = DirectorPrompt.System(new DirectorFacts {
            Question = "what is he doing?",
            Known = new List<string> {"Oros rode for Pravend at dusk", "he is at war with your realm"}
         });

         p.Should().Contain("Oros rode for Pravend at dusk");
         p.Should().Contain("he is at war with your realm");
         p.Should().NotContain("No game facts were handed to you here");
      }

      // STAKE: the transcript tail is what lets the director answer "what has just passed" and stay in keeping with the scene
      // (the advisor's point: without it, "what passed while I slept" has nothing to draw on). It must reach the prompt when present.
      [Test]
      public void GIVEN_recent_talk_WHEN_building_THEN_it_carries_the_conversation_tail()
      {
         string p = DirectorPrompt.System(new DirectorFacts {
            Question = "what has just happened?",
            RecentTalk = new List<string> {"Rhagaea: You are late.", "Garreth: The road was cut."}
         });

         p.Should().Contain("THE TALK SO FAR");
         p.Should().Contain("Rhagaea: You are late.");
         p.Should().Contain("Garreth: The road was cut.");
      }

      // STAKE: the partner line grounds the moment (the player stepped aside from a real conversation); it shows only when there is one.
      [Test]
      public void GIVEN_a_conversation_partner_WHEN_building_THEN_the_aside_is_noted_only_then()
      {
         DirectorPrompt.System(new DirectorFacts {Question = "q", PartnerName = "Rhagaea"}).Should().Contain("stepped aside");
         DirectorPrompt.System(new DirectorFacts {Question = "q"}).Should().NotContain("stepped aside");
      }
   }
}
