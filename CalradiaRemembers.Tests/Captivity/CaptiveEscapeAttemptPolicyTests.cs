// Code written by Gabriel Mailhot, 07/12/2026.
// The captive Director used to play to a fixed loss. Gabriel wants the player to be able to TRY to get out and SOMETIMES
// succeed, decided by game dice against odds, not the model's whim. This policy is that adjudication. What breaks if it is
// wrong: either the scene becomes unwinnable again (no agency, the complaint that started this), or it becomes trivially
// winnable (type a plea, walk free, no stakes). So these pin both poles -- a real, backed lever against a persuadable
// captor can land; an empty plea, a called bluff, or a sadist never bends on words; even the best case is never a sure
// thing; and even the worst leaves a sliver -- and the hard stops (no lever, a break while bound) always fail.

#region

using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Captivity
{
   [TestFixture]
   public sealed class CaptiveEscapeAttemptPolicyTests
   {
      private static CaptiveAttemptFacts Facts(CaptiveEscapeLever lever, int resistance, int skill, bool realLever = false, bool blocksPhysical = false)
         => new() {Lever = lever, CaptorResistance = resistance, PlayerSkillPercent = skill, RealLeverPresent = realLever, SetupBlocksPhysical = blocksPhysical};

      // STAKE: the agency the whole feature exists for. A real, present lever (a secret that bites) worked by a skilled
      // player against a persuadable captor must be able to turn the scene. If this could not de-escalate, the captive
      // player would still have no way out, which is the state Gabriel set out to end.
      // chance = 12 + 80*25/100(=20) - 20 + 35(real lever) = 47; roll 46 lands, roll 47 does not.
      [Test]
      public void GIVEN_a_backed_lever_a_skilled_player_and_a_persuadable_captor_WHEN_the_roll_is_under_THEN_it_de_escalates()
      {
         CaptiveEscapeAttemptPolicy.Resolve(Facts(CaptiveEscapeLever.RealLeverage, 20, 80, realLever: true), 46)
                                   .Should().Be(CaptiveAttemptOutcome.DeEscalate);
         CaptiveEscapeAttemptPolicy.Resolve(Facts(CaptiveEscapeLever.RealLeverage, 20, 80, realLever: true), 47)
                                   .Should().Be(CaptiveAttemptOutcome.Fail);
      }

      // STAKE: a bluff must be callable. Reaching for leverage that is not actually there is WORSE than an honest plea, so a
      // mid roll fails; otherwise the player would claim a secret he does not hold and walk free on a lie.
      // chance = 12 + 20 - 20 - 20(empty) = -8 -> floored to 2; roll 5 fails.
      [Test]
      public void GIVEN_leverage_claimed_but_not_present_WHEN_resolving_THEN_the_bluff_fails()
      {
         CaptiveEscapeAttemptPolicy.Resolve(Facts(CaptiveEscapeLever.RealLeverage, 20, 80, realLever: false), 5)
                                   .Should().Be(CaptiveAttemptOutcome.Fail);
      }

      // STAKE: NPCs do not suddenly go soft. A sadist (near-max resistance) does not bend to words, however silver the
      // player's tongue; a mid roll fails. If this bent, the captor's temper would mean nothing.
      // chance = 12 + 90*25/100(=22) - 95 = -61 -> floored to 2; roll 50 fails.
      [Test]
      public void GIVEN_a_sadist_captor_WHEN_talked_at_however_skilfully_THEN_it_fails()
      {
         CaptiveEscapeAttemptPolicy.Resolve(Facts(CaptiveEscapeLever.Persuasion, 95, 90), 50)
                                   .Should().Be(CaptiveAttemptOutcome.Fail);
      }

      // STAKE: earned, never guaranteed (player experience: a real risk stays a risk). Even the ideal case is capped, so a
      // high roll still fails; a captor can always choose otherwise. If the best case were a sure thing, the scene would
      // lose its stakes the moment the player held a strong lever.
      // chance = 12 + 25 - 0 + 35 = 72 -> capped to 60; roll 59 lands, roll 60 does not.
      [Test]
      public void GIVEN_the_strongest_possible_attempt_WHEN_the_roll_is_high_THEN_it_is_still_capped_and_can_fail()
      {
         CaptiveAttemptFacts best = Facts(CaptiveEscapeLever.RealLeverage, 0, 100, realLever: true);
         CaptiveEscapeAttemptPolicy.Resolve(best, 59).Should().Be(CaptiveAttemptOutcome.DeEscalate);
         CaptiveEscapeAttemptPolicy.Resolve(best, 60).Should().Be(CaptiveAttemptOutcome.Fail);
      }

      // STAKE: even a near-hopeless attempt keeps a sliver, so trying is never pointless and a wild roll can catch a captor
      // off guard. A floor of 2 means roll 0 or 1 lands even against a wall of resistance.
      [Test]
      public void GIVEN_a_near_hopeless_attempt_WHEN_the_roll_is_the_sliver_THEN_it_can_still_land()
      {
         CaptiveAttemptFacts hopeless = Facts(CaptiveEscapeLever.Persuasion, 100, 0);
         CaptiveEscapeAttemptPolicy.Resolve(hopeless, 1).Should().Be(CaptiveAttemptOutcome.DeEscalate);
         CaptiveEscapeAttemptPolicy.Resolve(hopeless, 2).Should().Be(CaptiveAttemptOutcome.Fail);
      }

      // STAKE: empty words are not a lever. A plea with nothing behind it (None) never works, whatever the roll, or the
      // player would beg his way out every scene.
      [Test]
      public void GIVEN_no_real_lever_WHEN_resolving_THEN_it_always_fails()
      {
         CaptiveEscapeAttemptPolicy.Resolve(Facts(CaptiveEscapeLever.None, 0, 100, realLever: true), 0)
                                   .Should().Be(CaptiveAttemptOutcome.Fail);
      }

      // STAKE: the staging constrains the lever. A physical break is impossible when bound, blindfolded or suspended, so it
      // always fails there; unbound, the same attempt can land. If the setup were ignored, a hog-tied prisoner could sprint free.
      [Test]
      public void GIVEN_a_physical_escape_WHEN_the_staging_forbids_it_THEN_it_fails_but_unbound_it_can_land()
      {
         CaptiveEscapeAttemptPolicy.Resolve(Facts(CaptiveEscapeLever.PhysicalEscape, 10, 90, blocksPhysical: true), 0)
                                   .Should().Be(CaptiveAttemptOutcome.Fail);
         // Unbound: chance = 12 + 90*25/100(=22) - 10 = 24; roll 10 lands.
         CaptiveEscapeAttemptPolicy.Resolve(Facts(CaptiveEscapeLever.PhysicalEscape, 10, 90, blocksPhysical: false), 10)
                                   .Should().Be(CaptiveAttemptOutcome.DeEscalate);
      }

      // STAKE: a null fact must never resolve to a win (fail safe toward the scene continuing, never toward a free pass).
      [Test]
      public void GIVEN_no_facts_WHEN_resolving_THEN_it_fails()
      {
         CaptiveEscapeAttemptPolicy.Resolve(null, 0).Should().Be(CaptiveAttemptOutcome.Fail);
      }
   }
}
