// Code written by Gabriel Mailhot, 01/12/2026.
// Collective captive scenes, "plusieurs NPC en meme temps": voicing one aggressor per beat made the scene strictly
// turn-based and lost the simultaneity the lead's narration used to give. This policy is the per-beat weighted draw
// (Gabriel 01/12/2026: "un RND pour distribuer entre beat partage et acteur focal") deciding FOCAL (one leads) or
// SHARED (all present captors act at once). Its answer feeds the captive turn composition, which then tells the SDK
// to narrate a melee. Focal is the default and majority; shared is rarer but reachable; and it is opt-in behind the
// switch and only when someone else is present to join in. If this is wrong, either the scene stays one-at-a-time
// forever (the regression), or it fires a shared beat with no one else present (a melee of one).

#region

using System;
using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class CaptiveSharedBeatPolicyTests
   {
      // The safety guarantee: with the switch off the scene plays exactly as before (one actor per beat), so no
      // draw ever turns a beat shared.
      [Test]
      public void GIVEN_the_switch_off_WHEN_drawing_THEN_the_beat_is_never_shared()
      {
         CaptiveSharedBeatPolicy.IsSharedBeat(Facts(enabled: false, others: 2), _ => 99).Should().BeFalse();
      }

      // A shared beat needs someone else to pile on; with only the lead present, a "shared" beat would be a melee of
      // one. Pins that no other present means always focal, whatever the draw says.
      [Test]
      public void GIVEN_no_other_captor_present_WHEN_drawing_THEN_the_beat_is_never_shared()
      {
         CaptiveSharedBeatPolicy.IsSharedBeat(Facts(enabled: true, others: 0), _ => 99).Should().BeFalse();
      }

      // The low band is focal (the default): a roll inside [0, FocalWeight) keeps the beat one-at-a-time.
      [Test]
      public void GIVEN_the_switch_on_with_others_WHEN_the_roll_is_low_THEN_the_beat_is_focal()
      {
         CaptiveSharedBeatPolicy.IsSharedBeat(Facts(enabled: true, others: 2), _ => 0).Should().BeFalse();
      }

      // The high band is shared: a roll at or above FocalWeight makes the present captors act at once. This is the
      // simultaneity Gabriel asked to bring back.
      [Test]
      public void GIVEN_the_switch_on_with_others_WHEN_the_roll_is_high_THEN_the_beat_is_shared()
      {
         CaptiveSharedBeatPolicy.IsSharedBeat(Facts(enabled: true, others: 1), _ => 99).Should().BeTrue();
      }

      // Focal is the default and must stay the majority of beats (the scene is not a constant melee), but shared has
      // to be genuinely reachable, not a dead branch. Scans the whole roll range.
      [Test]
      public void GIVEN_the_switch_on_with_others_WHEN_scanning_every_roll_THEN_focal_is_the_majority_and_shared_is_reachable()
      {
         int total = Total();
         var focal = 0;
         var shared = 0;
         for (var roll = 0; roll < total; roll++)
            if (CaptiveSharedBeatPolicy.IsSharedBeat(Facts(enabled: true, others: 2), _ => roll)) shared++;
            else focal++;

         focal.Should().BeGreaterThan(shared, "focal is the default");
         shared.Should().BeGreaterThan(0, "a shared beat must still be reachable");
      }

      // The draw must be pure: the same roll and facts give the same answer, so the deterministic seam tests and the
      // save-safe scene rely on holds.
      [Test]
      public void GIVEN_the_same_roll_and_facts_WHEN_drawing_twice_THEN_the_result_is_deterministic()
      {
         bool first = CaptiveSharedBeatPolicy.IsSharedBeat(Facts(enabled: true, others: 2), _ => 70);
         bool second = CaptiveSharedBeatPolicy.IsSharedBeat(Facts(enabled: true, others: 2), _ => 70);
         second.Should().Be(first);
      }

      #region private

      private static CaptiveSharedBeatFacts Facts(bool enabled, int others)
         => new() {FeatureEnabled = enabled, OtherAggressorsPresentCount = others};

      /// <summary>The total weight the policy rolls against, recovered through the roll seam.</summary>
      private static int Total()
      {
         var total = 0;
         CaptiveSharedBeatPolicy.IsSharedBeat(Facts(enabled: true, others: 2), max =>
         {
            total = max;

            return 0;
         });

         return total;
      }

      #endregion
   }
}
