// Code written by Gabriel Mailhot, 01/07/2026.

#region

using System;
using System.Collections.Generic;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>
   ///   The "director" of a captive scene: a small state machine that owns the dramatic structure
   ///   so the model never has to (and never loops a beat). The lead captor opens with a named
   ///   <see cref="SceneArc" /> drawn by <see cref="CaptiveSceneArcPolicy" /> (SlowBurn / Classic /
   ///   Sudden) so the same captor does not run the identical pacing every time. After ANY act's
   ///   Climax the director decides the next act:
   ///   <list type="bullet">
   ///     <item>
   ///       a queued collective aggressor (another single member, or the whole remaining band at
   ///       once) takes their turn, OR
   ///     </item>
   ///     /model
   ///     <item>
   ///       with a decreasing chance the current aggressor runs ANOTHER act (a new position),
   ///       OR
   ///     </item>
   ///     <item>the scene moves to its Aftermath (a single come-down beat) and then concludes.</item>
   ///   </list>
   ///   A hard cap on total acts guarantees termination. Randomness is injected via
   ///   <see cref="IRandomSource" /> so every branch can be arranged deterministically in tests.
   /// </summary>
   public sealed class CaptiveSceneDirector
   {
      private const int MaxActs = 3; // lead + up to two more — bounds total length
      private readonly Queue<CaptiveAggressorKind> _pendingOthers = new();

      private readonly IRandomSource _rng;
      private CaptiveSceneStage[] _actStages;
      private int _completedActs;
      private int _stageIndex;

      /// <param name="setup">
      ///   The scene's staging. A coercion staging where the forced act is the whole scene (see
      ///   <see cref="CaptiveCoercionPolicy.BandActs" />) queues no other captor and never repeats the lead's act: one act,
      ///   the coerced one, then the come-down. None (the default) keeps every other scene as it was.
      /// </param>
      public CaptiveSceneDirector(bool collective, int extraAggressors, IRandomSource rng, bool captorIsBandit, CaptiveSceneIntent intent,
                                  CaptiveSceneSetup setup = CaptiveSceneSetup.None)
      {
         _rng = rng ?? throw new ArgumentNullException(nameof(rng));
         CoercedActor = CaptiveCoercionPolicy.CoercedActor(setup);
         BandActs = CaptiveCoercionPolicy.BandActs(setup);

         // The lead's opening act (the only one that carries an Intro). Its shape is the named arc
         // the policy draws for this context; only the lead's OPENING act varies, subsequent
         // collective/repeat acts stay compressed exactly as before.
         SceneArc arc = CaptiveSceneArcPolicy.Select(captorIsBandit, intent, _rng.Next);
         _actStages = ArcStages(arc);
         CurrentAggressor = CaptiveAggressorKind.Lead;

         if (collective && extraAggressors >= 1 && BandActs)
            QueueOthers(extraAggressors);

         Sync();
      }

      /// <summary>Who acts this turn.</summary>
      public CaptiveAggressorKind CurrentAggressor { get; private set; } = CaptiveAggressorKind.Lead;

      /// <summary>The beat to perform this turn.</summary>
      public CaptiveSceneStage CurrentStage { get; private set; } = CaptiveSceneStage.Intro;

      /// <summary>True once the structure is exhausted and the scene should close.</summary>
      public bool IsConcluding => CurrentStage == CaptiveSceneStage.Conclude;

      /// <summary>
      ///   How many acts have fully finished (each ends on a Climax). Zero through the lead's opening act, 1 once
      ///   it has climaxed and a second act begins, and so on. A beat with <see cref="CompletedActs" /> &gt;= 1 is a
      ///   repeat act: an earlier act already stripped and climaxed, so the scene must continue from there rather
      ///   than restart the approach (see <see cref="CalradiaRemembers.Logic.Captivity.CaptiveSceneContinuityPolicy" />).
      /// </summary>
      public int CompletedActs => _completedActs;

      /// <summary>Who the captors force to act in this staging (None outside a coercion staging).</summary>
      public CaptiveCoercedActor CoercedActor { get; }

      /// <summary>
      ///   False when the coerced act is the whole scene: no other captor takes a turn, and a host should not draw a
      ///   shared beat (the band acting at once) either.
      /// </summary>
      public bool BandActs { get; }

      /// <summary>True when the captor should react to a just-made player intervention this beat.</summary>
      public bool ReactToIntervention { get; private set; }

      /// <summary>
      ///   "Continue" — the player lets the story move on. Advance to the next beat of the structure.
      /// </summary>
      public void AdvanceStory()
      {
         ReactToIntervention = false;

         if (CurrentStage == CaptiveSceneStage.Conclude) return;

         // Aftermath is a single terminal beat, walked outside the act-stage machinery: the NEXT
         // Continue after it always lands on Conclude, the true terminal.
         if (CurrentStage == CaptiveSceneStage.Aftermath)
         {
            CurrentStage = CaptiveSceneStage.Conclude;
            CurrentAggressor = CaptiveAggressorKind.Lead;

            return;
         }

         Advance();
      }

      /// <summary>
      ///   "Try something else" — the player typed an action to reorient or deepen the roleplay at
      ///   THIS stage. The structure does NOT advance; the captor reacts to the intervention in place.
      ///   The player alone decides when the story moves on (via Continue), so this never auto-advances.
      /// </summary>
      public void DevelopInPlace()
      {
         if (CurrentStage == CaptiveSceneStage.Conclude) return;
         ReactToIntervention = true;
      }

      /// <summary>
      ///   The scene-close judge decided this climax is a good place to end: wind the scene DOWN now, skipping any
      ///   acts still queued (the remaining men do not act). The scene moves to its single Aftermath come-down beat;
      ///   the next <see cref="AdvanceStory" /> then reaches Conclude, exactly as a natural wind-down would. A no-op
      ///   once already winding down. This is the lever that lets a judge close at the best moment instead of the
      ///   director draining its queue blindly (<see cref="SceneCloseJudgePolicy" />).
      /// </summary>
      public void ConcludeAfterClimax()
      {
         if (CurrentStage == CaptiveSceneStage.Aftermath || CurrentStage == CaptiveSceneStage.Conclude) return;

         SetConclude();
      }

      /// <summary>
      ///   The scene-close judge decided the remaining captors take the prisoner ALL AT ONCE after this climax (the
      ///   "thrown to the others, together" hand-off). The still-queued sequential turns are folded into a single
      ///   GroupTogether sub-act (Initiate/Intensify/Climax), so the men act at once instead of one after another.
      ///   Only meaningful right after a climax; a no-op once winding down. Pairs with <see cref="ConcludeAfterClimax" />
      ///   as the other lever a judge uses in place of the director draining its queue (<see cref="SceneCloseJudgePolicy" />).
      /// </summary>
      public void ContinueTogether()
      {
         if (CurrentStage == CaptiveSceneStage.Aftermath || CurrentStage == CaptiveSceneStage.Conclude) return;

         // No band hand-off where the coerced act is the whole scene: winding down is the only "after".
         if (!BandActs)
         {
            SetConclude();

            return;
         }

         _completedActs++; // this act just finished; the group hand-off is the next one (mirrors DecideNextAct)

         if (_completedActs >= MaxActs)
         {
            SetConclude();

            return;
         }

         _pendingOthers.Clear(); // the remaining men are folded into one group act, not taken one by one
         CurrentAggressor = CaptiveAggressorKind.GroupTogether;
         _actStages = new[] {CaptiveSceneStage.Initiate, CaptiveSceneStage.Intensify, CaptiveSceneStage.Climax};
         _stageIndex = 0;
         Sync();
      }

      #region private

      // The lead's opening act only (the sole act that carries an Intro, and, for SlowBurn, a
      // RisingTension build-up before the act begins). Subsequent acts always use the compressed
      // shapes in DecideNextAct, never one of these.
      private static CaptiveSceneStage[] ArcStages(SceneArc arc)
      {
         switch (arc)
         {
            case SceneArc.SlowBurn:
               return new[] {
                  CaptiveSceneStage.Intro, CaptiveSceneStage.RisingTension, CaptiveSceneStage.Initiate,
                  CaptiveSceneStage.Intensify, CaptiveSceneStage.Climax
               };
            case SceneArc.Sudden:
               return new[] {CaptiveSceneStage.Intro, CaptiveSceneStage.Initiate, CaptiveSceneStage.Climax};
            default: // Classic
               return new[] {
                  CaptiveSceneStage.Intro, CaptiveSceneStage.Initiate, CaptiveSceneStage.Intensify, CaptiveSceneStage.Climax
               };
         }
      }

      // Decreasing odds of "another round" so most scenes are 1–2 acts, rarely the capped 3.
      private static int ContinueChance(int completedActs)
         => completedActs == 1 ? 55
            : completedActs == 2 ? 35
            : 0;

      private void Advance()
      {
         _stageIndex++;
         if (_stageIndex < _actStages.Length)
         {
            Sync();

            return;
         }

         DecideNextAct(); // the current act just finished (we passed its Climax)
      }

      private void DecideNextAct()
      {
         _completedActs++;

         if (_completedActs >= MaxActs)
         {
            SetConclude();

            return;
         }

         // A queued collective aggressor always gets their turn next.
         if (_pendingOthers.Count > 0)
         {
            CurrentAggressor = _pendingOthers.Dequeue();
            _actStages = CurrentAggressor == CaptiveAggressorKind.GroupTogether
               ? new[] {CaptiveSceneStage.Initiate, CaptiveSceneStage.Intensify, CaptiveSceneStage.Climax}
               : new[] {CaptiveSceneStage.Initiate, CaptiveSceneStage.Climax};
            _stageIndex = 0;
            Sync();

            return;
         }

         // No queued others: roll whether the lead goes again (a NEW act/position) or stops here. Never in a coercion
         // where the forced act is the whole scene: the lead's "another round" is her taking the prisoner herself.
         if (BandActs && _rng.Next(100) < ContinueChance(_completedActs))
         {
            CurrentAggressor = CaptiveAggressorKind.Lead;
            _actStages = new[] {CaptiveSceneStage.Initiate, CaptiveSceneStage.Intensify, CaptiveSceneStage.Climax};
            _stageIndex = 0;
            Sync();

            return;
         }

         SetConclude();
      }

      private void QueueOthers(int extraAggressors)
      {
         int others = Math.Min(extraAggressors, 2); // party-size already caps witnesses at 2

         // TOGETHER: the remaining men take her at once in one fuller sub-act (lead solo, then a
         // collective scene) — only with 2+ others. SEQUENTIAL: each takes a compressed turn, and
         // may decline ("or not").
         if (others >= 2 && _rng.Next(100) < 50)
         {
            _pendingOthers.Enqueue(CaptiveAggressorKind.GroupTogether);

            return;
         }

         for (var i = 0; i < others; i++)
            if (_rng.Next(100) < 70)
               _pendingOthers.Enqueue(CaptiveAggressorKind.AnotherSingle);
      }

      // Not the true terminal: a single Aftermath come-down beat runs first (walked directly by
      // AdvanceStory, outside the act-stage machinery), and only the FOLLOWING Continue reaches
      // Conclude. Idempotent: DecideNextAct never fires again once Aftermath is reached, since
      // AdvanceStory intercepts it before Advance() is called.
      private void SetConclude()
      {
         CurrentStage = CaptiveSceneStage.Aftermath;
         CurrentAggressor = CaptiveAggressorKind.Lead;
      }

      private void Sync() => CurrentStage = _actStages[_stageIndex];

      #endregion
   }
}