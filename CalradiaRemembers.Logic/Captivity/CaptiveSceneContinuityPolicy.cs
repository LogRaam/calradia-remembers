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

         // States only what is always true of a repeat act (an earlier act happened, the scene is under way); it does
         // NOT assert a specific physical fact such as "already stripped" or "a release has passed", which an act the
         // model played as menace may not have reached -- asserting it would make the beat state something false
         // (the mod's never-lie rule). Gabriel/Finding 2, 01/12/2026.
         return "EARLIER THIS SCENE (true): an earlier act has already taken place and the scene is well under way. "
                + "Do NOT reintroduce yourself, re-establish who you are, or restart the approach from the beginning, "
                + "and do NOT act as though nothing has happened yet. Continue from where the scene now stands, taking "
                + "into account what has already been done, and carry it further.";
      }
   }
}
