// Code written by Gabriel Mailhot, 30/11/2026.
// Captive scenes, "do not restart the scene on a second act": this policy turns the director's act count into a
// short continuity note the prompt carries, so a repeat act continues from where the scene stands instead of
// re-stripping an already-naked prisoner and saying "I haven't even begun" moments after a climax (the exact flaw
// the 2026-08-14 rp_bench scene 4 showed, directorConcluded=no). Its answer is read by the captive turn
// composition in ChatViewModel and written into the SDK stage directive. The note is opt-in behind the same switch
// as the voiced aggressors, so with it off the prompt is unchanged (Gabriel 30/11/2026: "un toggle pour ne pas
// briser le systeme actuel"). If this is wrong, either a repeat act keeps restarting the approach (the bug), or a
// note fires on the opening act and forbids the very undressing and first approach that belong there.

#region

using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class CaptiveSceneContinuityPolicyTests
   {
      // The opening act IS where undressing and the first approach belong; a continuity note there would forbid
      // them and break the scene's start. Pins that no note fires until at least one act has finished.
      [Test]
      public void GIVEN_the_opening_act_WHEN_building_the_note_THEN_there_is_none()
      {
         CaptiveSceneContinuityPolicy.NoteFor(Facts(completedActs: 0)).Should().BeNull();
      }

      // The bug itself: a second act acts as though nothing has happened and restarts the approach. Pins that from
      // the first repeat act the beat is told the scene is under way and told not to restart or reintroduce.
      [Test]
      public void GIVEN_a_repeat_act_WHEN_building_the_note_THEN_it_tells_the_beat_not_to_restart()
      {
         string note = CaptiveSceneContinuityPolicy.NoteFor(Facts(completedActs: 1));

         note.Should().NotBeNullOrEmpty();
         note.Should().ContainEquivalentOf("an earlier act has already taken place");
         note.Should().ContainEquivalentOf("restart the approach");
         note.Should().ContainEquivalentOf("continue from where the scene");
      }

      // Finding 2 (01/12/2026): the note must NOT assert a specific physical fact (a strip, a release) the scene may
      // not have reached -- an act the model played as menace has no release, and asserting one would make the beat
      // state something false (the never-lie rule). It states only that an earlier act happened.
      [Test]
      public void GIVEN_a_repeat_act_WHEN_building_the_note_THEN_it_asserts_no_specific_act_like_a_release()
      {
         string note = CaptiveSceneContinuityPolicy.NoteFor(Facts(completedActs: 1));

         note.Should().NotContainEquivalentOf("release");
         note.Should().NotContainEquivalentOf("stripped");
      }

      // A later act (third and beyond) is still a repeat: the note must keep firing, not just on the second act.
      [Test]
      public void GIVEN_a_third_act_WHEN_building_the_note_THEN_it_still_fires()
      {
         CaptiveSceneContinuityPolicy.NoteFor(Facts(completedActs: 2)).Should().NotBeNullOrEmpty();
      }

      // The safety guarantee: with the switch off, the prompt must be exactly as before, so no note is ever built
      // even deep into a scene with several finished acts.
      [Test]
      public void GIVEN_the_switch_off_WHEN_building_the_note_on_a_repeat_act_THEN_there_is_none()
      {
         CaptiveSceneContinuityPolicy.NoteFor(Facts(completedActs: 2, featureEnabled: false)).Should().BeNull();
      }

      #region private

      private static CaptiveSceneContinuityFacts Facts(int completedActs, bool featureEnabled = true)
         => new() {FeatureEnabled = featureEnabled, CompletedActs = completedActs};

      #endregion
   }
}
