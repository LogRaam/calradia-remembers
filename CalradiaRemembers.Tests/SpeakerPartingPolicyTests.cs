// Code written by Gabriel Mailhot, 16/12/2026.
// Who leaves when the one speaking takes their leave (SpeakerPartingPolicy). bdionysis80 (Discord, 16/12/2026): he asked
// two of those present to leave so he could talk with Vasilia alone; the one answering, Bianca, took her leave and the
// whole conversation closed: "I expected to continue with Vasilia." If this is wrong, a witness walking out ends the
// player's conversation, or the one the conversation is with can no longer end it.

#region

using CalradiaRemembers.Logic.Chat;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class SpeakerPartingPolicyTests
   {
      // THE REPORT: Bianca, a witness answering, takes her leave; the conversation with Vasilia must go on.
      [Test]
      public void GIVEN_a_witness_speaking_WHEN_she_ends_the_conversation_THEN_she_leaves_and_the_conversation_goes_on()
      {
         SpeakerPartingPolicy.Decide(new SpeakerPartingFacts {SpeakerIsMain = false, EndEmitted = true}).Should().Be(SpeakerParting.TheSpeakerLeaves);
      }

      // STAKE: a witness's farewell closed the chat the same way, through the farewell event.
      [Test]
      public void GIVEN_a_witness_speaking_WHEN_she_bids_farewell_THEN_she_leaves_and_the_conversation_goes_on()
      {
         SpeakerPartingPolicy.Decide(new SpeakerPartingFacts {SpeakerIsMain = false, Farewell = true}).Should().Be(SpeakerParting.TheSpeakerLeaves);
      }

      // STAKE: the one the conversation is with may still end it (an insult, a goodbye).
      [Test]
      public void GIVEN_the_main_character_speaking_WHEN_they_end_it_THEN_the_conversation_ends()
      {
         SpeakerPartingPolicy.Decide(new SpeakerPartingFacts {SpeakerIsMain = true, EndEmitted = true}).Should().Be(SpeakerParting.EndsTheConversation);
         SpeakerPartingPolicy.Decide(new SpeakerPartingFacts {SpeakerIsMain = true, Farewell = true}).Should().Be(SpeakerParting.EndsTheConversation);
      }

      // STAKE: a captive scene's close is the scene's own (premature ends ignored, the director concludes); not changed here.
      [Test]
      public void GIVEN_a_captive_scene_WHEN_another_voice_ends_it_THEN_the_scene_rules_decide_as_before()
      {
         SpeakerPartingPolicy.Decide(new SpeakerPartingFacts {SpeakerIsMain = false, EndEmitted = true, CaptiveScene = true}).Should().Be(SpeakerParting.EndsTheConversation);
      }

      // STAKE: an ordinary turn sends nobody away.
      [Test]
      public void GIVEN_no_parting_WHEN_judged_THEN_nobody_leaves()
      {
         SpeakerPartingPolicy.Decide(new SpeakerPartingFacts {SpeakerIsMain = false}).Should().Be(SpeakerParting.None);
      }
   }
}
