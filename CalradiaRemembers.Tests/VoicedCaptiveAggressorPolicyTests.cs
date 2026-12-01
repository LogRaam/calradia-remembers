// Code written by Gabriel Mailhot, 30/11/2026.
// Collective captive scenes, "a soldier takes the lead": this policy decides whether a stepped-up secondary
// aggressor (a brigand, a soldier) PERFORMS his beat in his own voice, instead of today's behaviour where the
// lead captor merely narrates a faceless "another of the band" (Gabriel, 30/11/2026: "un soldat pourrait
// prendre le lead de la scene, etc."). Its answer feeds the captive turn composition in ChatViewModel; when it
// says yes the engine swaps the speaker to that aggressor for the beat. The whole feature is opt-in behind an
// MCM switch so the current scenes are untouched when it is off (Gabriel, 30/11/2026: "un toggle pour ne pas
// briser le systeme actuel au cas ou ca ne fonctionnerait pas"), and it nests strictly inside the existing
// captive stage-directive gate. If this gate is wrong, either turning the switch off still changes captive scenes (the safety
// guarantee gone), a secondary aggressor acts at an adult level where the lead himself would not, or a group
// sub-act / a real-hero lord gets voiced as a single faceless man when it should fall back to narration.

#region

using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class VoicedCaptiveAggressorPolicyTests
   {
      // The whole point of the feature: with the switch on, at Hardcore, on a single stepped-up aggressor who
      // has a voiceable (heroless) witness behind him, that man performs the beat himself. If this fails, the
      // scene stays single-voiced and the lead keeps narrating him -- the dynamism this increment exists for
      // never appears.
      [Test]
      public void GIVEN_the_switch_on_at_hardcore_WHEN_a_voiceable_aggressor_steps_up_THEN_he_voices_the_beat()
      {
         VoicedCaptiveAggressorPolicy.ShouldVoiceAggressor(Facts()).Should().BeTrue();
      }

      // The safety guarantee Gabriel asked for by name: the whole thing lives behind a toggle so a scene plays
      // exactly as today when it is off. If this fails, players who never enabled the feature would see their
      // captive scenes change behaviour, which is precisely the breakage the toggle is there to prevent.
      [Test]
      public void GIVEN_the_switch_off_WHEN_a_voiceable_aggressor_steps_up_THEN_the_beat_is_not_voiced()
      {
         VoicedCaptiveAggressorPolicy.ShouldVoiceAggressor(Facts(featureEnabled: false)).Should().BeFalse();
      }

      // The feature nests strictly inside the existing captive stage-directive gate: that directive fires only at
      // Hardcore or above, with no companion victim, and for a sexual intent (ShouldAppendCaptiveStageDirective).
      // When it does not fire, the lead's own beat carries no "beat to perform", so a stepped-up aggressor would
      // have nothing to act -- and voicing him anyway (a companion-victim scene, or a non-sexual interrogation)
      // would widen where captive content appears beyond where the lead captor himself may go.
      [Test]
      public void GIVEN_the_stage_directive_does_not_fire_WHEN_a_voiceable_aggressor_steps_up_THEN_the_beat_is_not_voiced()
      {
         VoicedCaptiveAggressorPolicy.ShouldVoiceAggressor(Facts(captiveStageDirectiveFires: false)).Should().BeFalse();
      }

      // The lead captor already owns and speaks his own beats; this feature only ever lends a voice to a
      // SECONDARY aggressor who steps up. If a Lead beat were voiced through this path it would duplicate the
      // speaker the scene already has and route the lead's own turn through the heroless-aggressor plumbing.
      [Test]
      public void GIVEN_the_lead_captor_acts_WHEN_deciding_THEN_the_beat_is_not_voiced()
      {
         VoicedCaptiveAggressorPolicy.ShouldVoiceAggressor(Facts(aggressor: CaptiveAggressorKind.Lead)).Should().BeFalse();
      }

      // GroupTogether is "the remaining men take her at once" -- a collective sub-act with no single man to
      // speak for it. Voicing it would misrepresent a whole group as one named aggressor; this increment leaves
      // it as narration and only lends a voice to a single stepped-up aggressor.
      [Test]
      public void GIVEN_the_group_acts_together_WHEN_deciding_THEN_the_beat_is_not_voiced()
      {
         VoicedCaptiveAggressorPolicy.ShouldVoiceAggressor(Facts(aggressor: CaptiveAggressorKind.GroupTogether)).Should().BeFalse();
      }

      // Only a synthetic (heroless) aggressor is voiced in this increment. A real-hero lord standing with the
      // captor, or an act with no witness mapped to it (bounds), must fall back to the lead narrating -- voicing
      // a real hero here is deferred, and voicing nothing would speak for a man who is not there.
      [Test]
      public void GIVEN_no_voiceable_witness_maps_to_the_act_WHEN_deciding_THEN_the_beat_is_not_voiced()
      {
         VoicedCaptiveAggressorPolicy.ShouldVoiceAggressor(Facts(aggressorWitnessIsVoiceable: false)).Should().BeFalse();
      }

      #region private

      /// <summary>
      ///   A fully voiceable beat by default (every condition met), so each test names ONLY the one fact it
      ///   flips and says nothing about the others.
      /// </summary>
      private static VoicedCaptiveAggressorFacts Facts(
         bool featureEnabled = true,
         bool captiveStageDirectiveFires = true,
         CaptiveAggressorKind aggressor = CaptiveAggressorKind.AnotherSingle,
         bool aggressorWitnessIsVoiceable = true)
         => new() {
            FeatureEnabled = featureEnabled,
            CaptiveStageDirectiveFires = captiveStageDirectiveFires,
            CurrentAggressor = aggressor,
            AggressorWitnessIsVoiceable = aggressorWitnessIsVoiceable
         };

      #endregion
   }
}
