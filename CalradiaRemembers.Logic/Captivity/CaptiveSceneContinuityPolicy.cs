// Code written by Gabriel Mailhot, 30/11/2026.
// WHY: a captive scene's beat directive is stateless -- it names the beat to perform and nothing of what already
// happened. So when the director opens a SECOND act (a new aggressor, or the lead again), the model performs its
// Initiate ("undress, approach") from scratch, re-stripping an already-naked prisoner and saying "I haven't even
// begun" moments after a climax (seen in the 2026-08-14 rp_bench scene 4, directorConcluded=no). This pure policy
// turns the director's act count into a short continuity note the prompt carries, so a repeat act continues from
// where the scene stands instead of restarting. Opt-in behind the same switch as the voiced aggressors
// (ModSettings.VoicedCaptiveAggressors), so with it off the prompt is byte-for-byte as before.

#region

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>The facts of a captive beat that decide whether the prompt carries a scene-continuity note.</summary>
   public sealed class CaptiveSceneContinuityFacts
   {
      /// <summary>The opt-in switch is on. False: no note is ever produced and the prompt is unchanged.</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>
      ///   How many acts have fully finished this scene (<see cref="CaptiveSceneDirector.CompletedActs" />). The note
      ///   fires from the first repeat act (>= 1): an earlier act has already stripped and climaxed, so the current
      ///   beat must not restart. Zero through the opening act, where undressing and the first approach are correct.
      /// </summary>
      public int CompletedActs { get; init; }
   }

   /// <summary>
   ///   Builds the scene-continuity note the captive prompt carries so a repeat act does not restart the approach.
   ///   Pure: the engine reads the director's act count, this decides what (if anything) the beat should be told.
   /// </summary>
   public static class CaptiveSceneContinuityPolicy
   {
      /// <summary>
      ///   The note for this beat, or null when none is needed (the switch is off, or this is still the opening act
      ///   where undressing and the first approach belong). Phrased as true scene fact, never a pacing instruction
      ///   that would fight the beat directive: it says what already happened and forbids only restarting it.
      /// </summary>
      public static string NoteFor(CaptiveSceneContinuityFacts facts)
      {
         if (facts == null || !facts.FeatureEnabled || facts.CompletedActs < 1) return null;

         return "EARLIER THIS SCENE (true): a full act has already taken place. The prisoner is already stripped "
                + "and at least one release has already passed. Do NOT undress them again, do NOT reintroduce "
                + "yourself or restart the approach, and do NOT act as though nothing has happened yet. Continue "
                + "from where the scene now stands and carry it further.";
      }
   }
}
