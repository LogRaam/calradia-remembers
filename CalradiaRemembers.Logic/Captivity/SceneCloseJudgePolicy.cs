// Code written by Gabriel Mailhot, 01/12/2026.
// WHY: Gabriel 01/12/2026, reading the collective captive bench: a scene "aurait du se terminer au beat 8 [...] le
// meilleur moment pour fermer la scene", and he asked for a mechanism that DETECTS the best moment to close. Today
// the director drains its queue blindly: every present man takes his act before the scene concludes, so a scene can
// overrun the natural close. This policy is the pure half of a "scene-close judge": after an act's climax, a cheap
// model reads the scene and says CONCLUDE or who should act NEXT; this policy VALIDATES that free-text answer against
// what is actually possible (the hard-act cap, the captors still unserved) so the model can never conclude a capped
// scene by accident, invent an actor, or (on a garbage reply) gut the collective scene. The LLM call lives in the
// caller (the bench prototype, later the director); only this decision is pure and unit-tested.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>What the caller knows when it asks the judge whether to close a captive scene after a climax.</summary>
   public sealed class SceneCloseFacts
   {
      /// <summary>The opt-in switch is on. False: the judge is not consulted and the scene proceeds as today.</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>Acts fully finished so far (each ends on a climax). The lead's opening act done is 1.</summary>
      public int CompletedActs { get; init; }

      /// <summary>The director's hard cap on acts. At or past it the scene MUST conclude, whatever the judge says.</summary>
      public int MaxActs { get; init; }

      /// <summary>The captors present who have NOT yet had their act, by name; the only ones the judge may pick next.</summary>
      public IReadOnlyList<string> UnservedCaptors { get; init; }

      /// <summary>The judge model's raw reply (expected "CONCLUDE" or "NEXT: &lt;name&gt;").</summary>
      public string JudgeReply { get; init; }
   }

   /// <summary>Whether the scene closes now, or continues with another captor.</summary>
   public enum SceneCloseAction
   {
      /// <summary>Continue the scene (bring in <see cref="SceneCloseDecision.NextCaptor" /> if named, else the director's own next).</summary>
      Continue,

      /// <summary>Wind the scene down now: this climax was a good close, skip any still-queued acts.</summary>
      Conclude
   }

   /// <summary>The resolved close decision.</summary>
   public sealed class SceneCloseDecision
   {
      /// <summary>Conclude now, or continue.</summary>
      public SceneCloseAction Action { get; init; }

      /// <summary>On Continue, the captor the judge chose to act next (one of the unserved), or "" for the director's own order.</summary>
      public string NextCaptor { get; init; } = "";

      /// <summary>On Continue, true when the judge chose the remaining captors to take the prisoner ALL AT ONCE (a group hand-off) rather than one next.</summary>
      public bool Together { get; init; }
   }

   /// <summary>Facts for the binary conclude-or-continue close of a scene with no act/captor structure.</summary>
   public sealed class SceneCloseBinaryFacts
   {
      /// <summary>The opt-in switch is on. False: never conclude on the judge's account (the scene runs as today).</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>How many beats have played so far.</summary>
      public int BeatsSoFar { get; init; }

      /// <summary>The hard beat cap: at or past it the scene concludes whatever the judge says (backstop, no infinite scene).</summary>
      public int MaxBeats { get; init; }

      /// <summary>The judge model's raw reply (expected "CONCLUDE" or "CONTINUE").</summary>
      public string JudgeReply { get; init; }
   }

   /// <summary>Validates a scene-close judge's answer against what is actually possible (see the file header for WHY).</summary>
   public static class SceneCloseJudgePolicy
   {
      private static readonly string[] ConcludeWords = {"conclude", "end", "stop", "done", "enough", "close", "finish"};

      // A group hand-off: the remaining captors take the prisoner all at once. Checked before a single name, so "both"
      // or "together" wins over any one captor's name that also appears in the reply.
      private static readonly string[] TogetherWords = {"together", "at once", "both", "the rest", "all of", "all at", "group"};

      /// <summary>
      ///   Resolves the judge's free-text answer. The hard cap and an empty roster force Conclude; a named, unserved
      ///   captor is honoured; an explicit conclude word concludes; anything else (garbage, empty, an error) leaves
      ///   the scene to CONTINUE as it would today, so a bad judge reply never cuts a scene short by accident.
      /// </summary>
      public static SceneCloseDecision Resolve(SceneCloseFacts facts)
      {
         if (facts == null || !facts.FeatureEnabled) return Continue("");

         if (facts.CompletedActs >= facts.MaxActs) return Conclude();

         List<string> unserved = (facts.UnservedCaptors ?? new List<string>())
                                 .Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
         if (unserved.Count == 0) return Conclude();

         string reply = (facts.JudgeReply ?? "").Trim();
         string lower = reply.ToLowerInvariant();

         // A GROUP hand-off: the remaining captors take the prisoner all at once. Only meaningful with 2+ unserved, and
         // checked before a single name so "both"/"together" wins over any one captor's name that also appears.
         if (unserved.Count >= 2 && TogetherWords.Any(w => lower.Contains(w))) return ContinueTogether();

         // A named, still-unserved captor the judge chose: honour it (the judge may continue with another NPC).
         string chosen = unserved.FirstOrDefault(n => lower.Contains(n.ToLowerInvariant()));
         if (chosen != null) return Continue(chosen);

         // No captor named: an explicit conclude word closes; anything else leaves the scene to proceed as today.
         if (ConcludeWords.Any(w => lower.Contains(w))) return Conclude();

         return Continue("");
      }

      /// <summary>
      ///   The simple CONCLUDE-or-continue decision for a scene with no act/captor structure (the companion-victim and
      ///   open captive scenes, which are prompt-arc-driven, not director-driven): the judge reads the scene and says
      ///   conclude, a hard beat cap is the backstop, and anything else continues. True = conclude now.
      /// </summary>
      public static bool ShouldConclude(SceneCloseBinaryFacts facts)
      {
         if (facts == null || !facts.FeatureEnabled) return false;
         if (facts.BeatsSoFar >= facts.MaxBeats) return true;

         string lower = (facts.JudgeReply ?? "").ToLowerInvariant();

         return ConcludeWords.Any(w => lower.Contains(w));
      }

      private static SceneCloseDecision Conclude() => new() {Action = SceneCloseAction.Conclude};
      private static SceneCloseDecision Continue(string next) => new() {Action = SceneCloseAction.Continue, NextCaptor = next};
      private static SceneCloseDecision ContinueTogether() => new() {Action = SceneCloseAction.Continue, Together = true};
   }
}
