// Code written by Gabriel Mailhot, 01/12/2026.
// WHY: voicing one aggressor per beat made the collective captive scene strictly turn-based (one acts, the
// others wait), losing what the lead's narration used to do -- several captors on the prisoner AT ONCE. Gabriel
// 01/12/2026: "plusieurs NPC pouvaient agir en meme temps [...] chaque beat partage entre tous [...] on pourrait
// essayer un RND pour distribuer entre beat partage et acteur focal". This pure policy is that weighted draw: per
// beat, FOCAL (one captor leads the beat, the others watch) or SHARED (the present captors all act at once, each
// distinct, the lead leading). Focal is the default; shared is the spicier, rarer draw, but reachable. Opt-in
// behind the "Voiced captive aggressors" switch, and only when there is in fact someone else present to join in.

#region

using System;

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>The facts of a captive beat that decide whether it is a shared beat (all present captors act at once).</summary>
   public sealed class CaptiveSharedBeatFacts
   {
      /// <summary>The opt-in switch is on. False: never a shared beat (the scene is as the default rules make it).</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>
      ///   How many OTHER captors are present besides the one who would lead this beat. A shared beat needs at least
      ///   one other to pile on; with none present it is always focal, whatever the draw.
      /// </summary>
      public int OtherAggressorsPresentCount { get; init; }
   }

   /// <summary>
   ///   Draws, per beat, whether the present captors act TOGETHER (shared) or one leads alone (focal). Pure and
   ///   deterministic through the injected roll, mirroring <see cref="CaptiveSceneArcPolicy" />.
   /// </summary>
   public static class CaptiveSharedBeatPolicy
   {
      // Focal is the default and the COMMON case (Gabriel 05/12/2026: one acts and the others watch, more often than all
      // at once); shared is the rarer, spicier draw. Tunable.
      private const int FocalWeight = 75;
      private const int SharedWeight = 25;

      /// <summary>
      ///   True when this beat should be SHARED (all present captors act at once). False for a focal beat, and
      ///   always false with the switch off or no other captor present. <paramref name="rollPercent" /> is called
      ///   once with the total weight and returns 0..(total-1); a focal result is the safe default for an
      ///   out-of-contract roll, since the [0, FocalWeight) band is first.
      /// </summary>
      public static bool IsSharedBeat(CaptiveSharedBeatFacts facts, Func<int, int> rollPercent)
      {
         if (facts == null || !facts.FeatureEnabled || facts.OtherAggressorsPresentCount < 1 || rollPercent == null)
            return false;

         return rollPercent(FocalWeight + SharedWeight) >= FocalWeight;
      }
   }
}
