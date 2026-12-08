// Code written by Gabriel Mailhot, 08/12/2026.
// The director voice's prompt (Wendy, Discord 08/12/2026). It is the omniscient story voice, free of the player's senses,
// but its one hard rule is honesty: answer what IS, never invent. What breaks if the prompt is wrong: either the director
// stays uselessly bound to what the player can see (the whole point was to speak of the off-screen), or it invents schemes
// and whereabouts (turning an investigation into a wish granted, and NPCs into liars). These pin the question carried in,
// the omniscient framing, the never-invent wall, the out-of-character framing, the report-not-grant guard, and that an
// empty grounding tells the director to say so rather than make something up.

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

      // STAKE: the honesty wall. The director must be told, in the strongest terms, never to invent a fact, and to report
      // rather than grant. Without this the channel becomes a way to author schemes and advantages, and NPCs stop being truthful.
      [Test]
      public void GIVEN_any_question_WHEN_building_THEN_it_forbids_inventing_and_granting()
      {
         string p = DirectorPrompt.System(new DirectorFacts {Question = "where did he go?"});

         p.Should().Contain("NEVER invent");
         p.Should().Contain("never GRANT");
      }

      // STAKE: with no grounding handed in, the director must say a thing is not known rather than fabricate one. This is the
      // fail-safe that holds even before the real game facts are wired in.
      [Test]
      public void GIVEN_no_grounding_WHEN_building_THEN_it_tells_the_director_to_admit_it_does_not_know()
      {
         string p = DirectorPrompt.System(new DirectorFacts {Question = "what passed while I slept?"});

         p.Should().Contain("Nothing of this is known to you");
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
         p.Should().NotContain("Nothing of this is known to you");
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
