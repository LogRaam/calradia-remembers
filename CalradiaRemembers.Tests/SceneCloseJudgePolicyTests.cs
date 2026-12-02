// Code written by Gabriel Mailhot, 01/12/2026.
// SceneCloseJudgePolicy validates a scene-close judge's free-text answer (Gabriel 01/12/2026: a collective captive
// scene should close at the narratively-best moment, not drain its queue blindly). What matters to a player: the
// judge can CONTINUE with another captor OR CONCLUDE at the peak, but it must never conclude a scene the hard cap has
// not reached by mistake, never invent an absent actor, and never let a garbage reply gut the collective scene by
// force-closing it. These tests pin each of those, because every one is a way a real scene would feel wrong.

#region

using System.Collections.Generic;
using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public class SceneCloseJudgePolicyTests
   {
      // Stake: the companion / open captive scene has no act structure (prompt-arc driven), so its close is a simple
      // CONCLUDE-or-continue read. It must close when the judge says so OR at the hard cap (no scene cut mid-act, no
      // infinite scene), and otherwise continue; with the switch off it never closes on the judge's account.
      [Test]
      public void GIVEN_the_binary_close_WHEN_the_judge_says_conclude_THEN_it_concludes()
         => SceneCloseJudgePolicy.ShouldConclude(new SceneCloseBinaryFacts {FeatureEnabled = true, BeatsSoFar = 5, MaxBeats = 14, JudgeReply = "CONCLUDE"}).Should().BeTrue();

      [Test]
      public void GIVEN_the_binary_close_WHEN_the_judge_says_continue_THEN_it_continues()
         => SceneCloseJudgePolicy.ShouldConclude(new SceneCloseBinaryFacts {FeatureEnabled = true, BeatsSoFar = 5, MaxBeats = 14, JudgeReply = "CONTINUE"}).Should().BeFalse();

      [Test]
      public void GIVEN_the_binary_close_WHEN_the_cap_is_reached_THEN_it_concludes_despite_continue()
         => SceneCloseJudgePolicy.ShouldConclude(new SceneCloseBinaryFacts {FeatureEnabled = true, BeatsSoFar = 14, MaxBeats = 14, JudgeReply = "CONTINUE"}).Should().BeTrue();

      [Test]
      public void GIVEN_the_binary_close_WHEN_the_switch_is_off_THEN_it_never_concludes_on_the_judge()
         => SceneCloseJudgePolicy.ShouldConclude(new SceneCloseBinaryFacts {FeatureEnabled = false, BeatsSoFar = 5, MaxBeats = 14, JudgeReply = "CONCLUDE"}).Should().BeFalse();

      private static SceneCloseFacts Facts(string reply, IReadOnlyList<string> unserved = null, int completed = 1, int max = 3, bool on = true)
         => new() {
            FeatureEnabled = on,
            CompletedActs = completed,
            MaxActs = max,
            UnservedCaptors = unserved ?? new[] {"A woman of the band", "One of the brigands"},
            JudgeReply = reply
         };

      // Stake: the whole point. The judge reads a satisfying close and the scene ends there, skipping the men still
      // queued, instead of dragging through every one (the "ends at beat 8" Gabriel wanted).
      [Test]
      public void GIVEN_the_judge_says_conclude_WHEN_resolving_THEN_the_scene_concludes()
         => SceneCloseJudgePolicy.Resolve(Facts("CONCLUDE")).Action.Should().Be(SceneCloseAction.Conclude);

      // Stake: the judge is NOT a guillotine. When it judges the scene should go on, it can bring in a named captor
      // who has not acted yet, so the collective richness survives.
      [Test]
      public void GIVEN_the_judge_names_an_unserved_captor_WHEN_resolving_THEN_it_continues_with_that_captor()
      {
         SceneCloseDecision d = SceneCloseJudgePolicy.Resolve(Facts("NEXT: A woman of the band"));

         d.Action.Should().Be(SceneCloseAction.Continue);
         d.NextCaptor.Should().Be("A woman of the band");
      }

      // Stake: Gabriel's "jetee aux autres... ensemble" -- the judge may throw the prisoner to all the remaining men
      // AT ONCE, not only one at a time. "Together"/"both" is read as a group hand-off, ahead of any single name.
      [Test]
      public void GIVEN_the_judge_says_together_WHEN_resolving_THEN_it_continues_as_a_group()
      {
         SceneCloseDecision d = SceneCloseJudgePolicy.Resolve(Facts("TOGETHER: throw him to both of them at once"));

         d.Action.Should().Be(SceneCloseAction.Continue);
         d.Together.Should().BeTrue();
      }

      // Stake: a group hand-off needs at least two captors left; with only one unserved, "together" is meaningless and
      // falls through to that one captor, so the scene does not claim a group that is not there.
      [Test]
      public void GIVEN_only_one_unserved_WHEN_the_judge_says_together_THEN_it_is_not_a_group()
      {
         SceneCloseDecision d = SceneCloseJudgePolicy.Resolve(
            Facts("NEXT: A woman of the band, together now", unserved: new[] {"A woman of the band"}));

         d.Together.Should().BeFalse();
         d.Action.Should().Be(SceneCloseAction.Continue);
         d.NextCaptor.Should().Be("A woman of the band");
      }

      // Stake: the hard cap is the backstop. A judge that always says "continue" must never run the scene past the
      // director's limit, so at the cap the scene concludes whatever the judge replied.
      [Test]
      public void GIVEN_the_act_cap_is_reached_WHEN_resolving_THEN_it_concludes_despite_a_continue_reply()
         => SceneCloseJudgePolicy.Resolve(Facts("NEXT: A woman of the band", completed: 3, max: 3))
            .Action.Should().Be(SceneCloseAction.Conclude);

      // Stake: nobody left to continue with means the scene is over; the judge cannot keep it open on an empty roster.
      [Test]
      public void GIVEN_no_unserved_captor_WHEN_resolving_THEN_it_concludes()
         => SceneCloseJudgePolicy.Resolve(Facts("NEXT: someone", unserved: new string[0]))
            .Action.Should().Be(SceneCloseAction.Conclude);

      // Stake: the judge may not invent an actor. A name that is not among the present, unserved captors is ignored,
      // so a hallucinated "the executioner" cannot be cast; with no conclude word either, the scene proceeds as today.
      [Test]
      public void GIVEN_the_judge_names_an_absent_actor_WHEN_resolving_THEN_it_is_not_cast()
      {
         SceneCloseDecision d = SceneCloseJudgePolicy.Resolve(Facts("NEXT: the executioner"));

         d.Action.Should().Be(SceneCloseAction.Continue);
         d.NextCaptor.Should().BeEmpty();
      }

      // Stake: a garbage or empty judge reply (a model error) must not force-close every scene at the first climax,
      // which would gut the collective feature; the conservative default is to proceed exactly as today.
      [Test]
      public void GIVEN_a_garbage_reply_WHEN_resolving_THEN_it_continues_as_today()
      {
         SceneCloseJudgePolicy.Resolve(Facts("")).Action.Should().Be(SceneCloseAction.Continue);
         SceneCloseJudgePolicy.Resolve(Facts("¯\\_(ツ)_/¯")).Action.Should().Be(SceneCloseAction.Continue);
      }

      // Stake: with the switch off, the judge must not touch the scene at all, so a stock scene behaves as before.
      [Test]
      public void GIVEN_the_switch_is_off_WHEN_resolving_THEN_it_continues_without_judging()
         => SceneCloseJudgePolicy.Resolve(Facts("CONCLUDE", on: false)).Action.Should().Be(SceneCloseAction.Continue);
   }
}
