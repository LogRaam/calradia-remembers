// Code written by Gabriel Mailhot, 15/12/2026.
// JealousSuspicionPolicy decides whether the one jealous of a romantic act KNOWS of it or only SUSPECTS it. Coffee
// (Discord, 15/12/2026): a spouse turned on the player over a meeting held in complete secrecy, as if they had seen it.
// Gabriel (15/12/2026): with no witness, they only suspect, more rarely and more lightly. If this is wrong, either the
// spouse is told what nobody saw (the report), or a public betrayal is shrugged off as a rumour.

#region

using CalradiaRemembers.Logic.Romance;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class JealousSuspicionPolicyTests
   {
      // STAKE (Coffee): a meeting nobody saw must not reach the spouse as a fact.
      [Test]
      public void GIVEN_an_intimate_act_no_one_saw_WHEN_it_reaches_the_jealous_party_THEN_it_is_only_suspected()
      {
         JealousSuspicionPolicy.IsSuspicion(new JealousSuspicionFacts {HadWitnesses = false, Tier = RomanticActTier.Intimacy}).Should().BeTrue();
         JealousSuspicionPolicy.IsSuspicion(new JealousSuspicionFacts {HadWitnesses = false, Tier = RomanticActTier.Flirt}).Should().BeTrue();
      }

      // STAKE: witnesses carry the tale; an act others saw stays a certainty, as before.
      [Test]
      public void GIVEN_an_act_others_saw_WHEN_it_reaches_the_jealous_party_THEN_it_is_known()
      {
         JealousSuspicionPolicy.IsSuspicion(new JealousSuspicionFacts {HadWitnesses = true, Tier = RomanticActTier.Intimacy}).Should().BeFalse();
      }

      // STAKE: a marriage is never a secret (romance audit M-J2); a spouse does not merely suspect their partner wed another.
      [Test]
      public void GIVEN_a_marriage_with_no_witness_WHEN_it_reaches_the_jealous_party_THEN_it_is_known()
      {
         JealousSuspicionPolicy.IsSuspicion(new JealousSuspicionFacts {HadWitnesses = false, Tier = RomanticActTier.Marriage}).Should().BeFalse();
      }

      // STAKE: rarer than the old coin toss (0.5), and the spouse's own nature weighs: a calculating mind notices more,
      // a trusting one hardly ever, but never quite never.
      [Test]
      public void GIVEN_the_jealous_party_s_nature_WHEN_the_chance_of_a_suspicion_is_drawn_THEN_it_rises_with_calculation_and_stays_below_the_old_coin_toss()
      {
         JealousSuspicionPolicy.Chance(new JealousSuspicionFacts {Calculating = 0}).Should().BeApproximately(0.25f, 0.001f);
         JealousSuspicionPolicy.Chance(new JealousSuspicionFacts {Calculating = 2}).Should().BeApproximately(0.45f, 0.001f);
         JealousSuspicionPolicy.Chance(new JealousSuspicionFacts {Calculating = -2}).Should().BeApproximately(0.05f, 0.001f);
         JealousSuspicionPolicy.Chance(new JealousSuspicionFacts {Calculating = 5}).Should().BeApproximately(0.45f, 0.001f);
      }

      // STAKE: a doubt costs warmth, less than a proven betrayal, but never nothing.
      [Test]
      public void GIVEN_the_regard_a_certainty_would_cost_WHEN_it_is_only_a_suspicion_THEN_half_is_lost_and_never_nothing()
      {
         JealousSuspicionPolicy.Severity(40).Should().Be(20);
         JealousSuspicionPolicy.Severity(5).Should().Be(2);
         JealousSuspicionPolicy.Severity(1).Should().Be(1);
         JealousSuspicionPolicy.Severity(0).Should().Be(0);
      }

      // STAKE: the memory the model reads must say the spouse heard a whisper and saw nothing, or the model plays a
      // certainty again (the report: "they somehow magically know it").
      [Test]
      public void GIVEN_each_stake_WHEN_the_whisper_is_written_THEN_it_names_the_courted_and_admits_it_is_unproven()
      {
         foreach (JealousStake stake in System.Enum.GetValues(typeof(JealousStake)))
         {
            string whisper = JealousSuspicionPolicy.Whisper(stake, "Ira");
            whisper.Should().Contain("Ira");
            whisper.Should().MatchRegex("whisper|talk");
         }

         JealousSuspicionPolicy.Whisper(JealousStake.SpouseOfCourted, "Ira").Should().Contain("no proof");
      }
   }
}
