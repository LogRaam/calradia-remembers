// Code written by Gabriel Mailhot, 07/12/2026.
// The judge of the captive-agency pillar: it names the KIND of lever a captive player reached for, from a closed catalogue,
// so the dice (CaptiveEscapeAttemptPolicy) have something honest to weigh. What breaks if it is wrong: a real leverage
// threat read as empty words (the player is denied agency they earned), or empty begging read as a lever (a free pass on a
// chatty reply). These pin that each label maps to its lever, that a chatty or lower-case answer still lands, and that
// anything unrecognised falls to None -- the fail-safe that cannot hand the player a win on a garbled judge reply. The
// prompt is pinned to carry the attempt, the whole catalogue, and the order NOT to decide the outcome (that is the dice's job).

#region

using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Captivity
{
   [TestFixture]
   public sealed class CaptiveAttemptJudgePolicyTests
   {
      // STAKE: the core mapping. Each label the judge can answer with must resolve to the lever it names, or the dice weigh
      // the wrong attempt (a ransom threat scored as a plea, say).
      [TestCase("PERSUASION", CaptiveEscapeLever.Persuasion)]
      [TestCase("LEVERAGE", CaptiveEscapeLever.RealLeverage)]
      [TestCase("DISCORD", CaptiveEscapeLever.SowDiscord)]
      [TestCase("ESCAPE", CaptiveEscapeLever.PhysicalEscape)]
      [TestCase("NONE", CaptiveEscapeLever.None)]
      public void GIVEN_a_clean_label_WHEN_classifying_THEN_it_maps_to_its_lever(string reply, CaptiveEscapeLever expected)
      {
         CaptiveAttemptJudgePolicy.Classify(reply).Should().Be(expected);
      }

      // STAKE: cheap judge models are chatty and do not always upper-case. A real leverage threat must still be read even
      // when the label is buried in a sentence, or the player loses the agency they earned on a formatting quirk.
      [Test]
      public void GIVEN_a_chatty_or_lowercase_reply_WHEN_classifying_THEN_the_label_is_still_found()
      {
         CaptiveAttemptJudgePolicy.Classify("The kind here is leverage, since he names a ransom.")
                                  .Should().Be(CaptiveEscapeLever.RealLeverage);
      }

      // STAKE: the fail-safe. A garbled, empty, or null judge reply must NEVER resolve to a lever that could win; it falls
      // to None, the empty-plea case the dice cannot turn. If this leaked, a broken judge call could free the player.
      [TestCase("")]
      [TestCase("   ")]
      [TestCase("I'm not sure what you mean")]
      [TestCase(null)]
      public void GIVEN_an_unreadable_reply_WHEN_classifying_THEN_it_falls_to_none(string reply)
      {
         CaptiveAttemptJudgePolicy.Classify(reply).Should().Be(CaptiveEscapeLever.None);
      }

      // STAKE: the judge must see the player's actual words and the whole closed catalogue, and must be told NOT to decide
      // the outcome (that is the dice's job, not the model's). If the prompt dropped the attempt or a label, the judge would
      // guess blind or could never name that lever.
      [Test]
      public void GIVEN_an_attempt_WHEN_building_the_prompt_THEN_it_carries_the_attempt_the_catalogue_and_the_no_outcome_rule()
      {
         string p = CaptiveAttemptJudgePolicy.JudgePrompt("I can pay triple their ransom");

         p.Should().Contain("I can pay triple their ransom");
         p.Should().Contain(CaptiveAttemptJudgePolicy.PersuasionLabel);
         p.Should().Contain(CaptiveAttemptJudgePolicy.LeverageLabel);
         p.Should().Contain(CaptiveAttemptJudgePolicy.DiscordLabel);
         p.Should().Contain(CaptiveAttemptJudgePolicy.EscapeLabel);
         p.Should().Contain(CaptiveAttemptJudgePolicy.NoneLabel);
         p.Should().Contain("Do NOT decide whether it works");
      }

      // STAKE: an empty attempt must not crash or send a blank to the judge; it stands in a neutral placeholder so the judge
      // can still answer NONE rather than hallucinate a lever from nothing.
      [Test]
      public void GIVEN_no_attempt_text_WHEN_building_the_prompt_THEN_it_uses_a_neutral_placeholder()
      {
         CaptiveAttemptJudgePolicy.JudgePrompt("   ").Should().Contain("said nothing of weight");
      }
   }
}
