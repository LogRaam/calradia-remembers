// Code written by Gabriel Mailhot, 05/12/2026.
// CaptiveSetupPolicy draws how a captive scene opens (blindfolded, asleep-ambush, the public circle...), a random one of
// the offered setups, never the same as the last scene's (Gabriel 05/12/2026: "La scene devrait etre un RND, avec un
// marqueur pour ne pas qu'elle joue deux fois de suite"). Its answer feeds EncounterContext.CaptiveSetup, which the
// prompt turns into the scene's framing and, for the blindfold, a scene-long rule. If it is wrong, a player meets the
// same staging two scenes running (the repetition the marker exists to stop), or a scene opens with no staging at all.
#region
using System;
using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;
#endregion
namespace CalradiaRemembers.Tests.Captivity
{
   [TestFixture]
   public sealed class CaptiveSetupPolicyTests
   {
      private static readonly CaptiveSceneSetup[] All = {
         CaptiveSceneSetup.PublicCircle, CaptiveSceneSetup.Blindfolded, CaptiveSceneSetup.AsleepAmbush
      };

      // STAKE: the whole feature. A new scene is staged with one of the offered setups.
      [Test]
      public void GIVEN_offered_setups_WHEN_drawn_THEN_one_of_them_is_chosen()
         => All.Should().Contain(CaptiveSetupPolicy.Draw(Facts(All, CaptiveSceneSetup.None), _ => 1));

      // STAKE: the marker. The same staging must not play two scenes in a row, so the last one is excluded.
      [Test]
      public void GIVEN_a_last_setup_WHEN_drawn_THEN_it_is_never_the_same_one()
      {
         for (var r = 0; r < 10; r++)
            CaptiveSetupPolicy.Draw(Facts(All, CaptiveSceneSetup.Blindfolded), _ => r)
               .Should().NotBe(CaptiveSceneSetup.Blindfolded, "the last staging is excluded so it does not repeat");
      }

      // STAKE: the draw ranges over the fresh setups, not a fixed one: every setup other than the last is reachable.
      [Test]
      public void GIVEN_a_last_setup_WHEN_scanning_the_rolls_THEN_every_other_setup_is_reachable()
      {
         var seen = new HashSet<CaptiveSceneSetup>();
         for (var r = 0; r < 6; r++) seen.Add(CaptiveSetupPolicy.Draw(Facts(All, CaptiveSceneSetup.PublicCircle), _ => r));

         seen.Should().BeEquivalentTo(new[] {CaptiveSceneSetup.Blindfolded, CaptiveSceneSetup.AsleepAmbush});
      }

      // STAKE: a short catalogue must still work: with only the last one left to offer, it is allowed rather than nothing
      // (a dead scene would be worse than a rare repeat).
      [Test]
      public void GIVEN_only_the_last_setup_is_offered_WHEN_drawn_THEN_it_is_allowed_rather_than_nothing()
         => CaptiveSetupPolicy.Draw(Facts(new[] {CaptiveSceneSetup.Blindfolded}, CaptiveSceneSetup.Blindfolded), _ => 0)
            .Should().Be(CaptiveSceneSetup.Blindfolded);

      // STAKE: None is the "no staging" sentinel and must never be drawn as if it were a setup.
      [Test]
      public void GIVEN_none_among_the_choices_WHEN_drawn_THEN_none_is_never_chosen()
      {
         var withNone = new[] {CaptiveSceneSetup.None, CaptiveSceneSetup.Blindfolded};
         for (var r = 0; r < 6; r++)
            CaptiveSetupPolicy.Draw(Facts(withNone, CaptiveSceneSetup.None), _ => r).Should().Be(CaptiveSceneSetup.Blindfolded);
      }

      // STAKE: nothing offered means the scene opens unstaged, never a crash.
      [Test]
      public void GIVEN_no_setups_offered_WHEN_drawn_THEN_the_scene_opens_unstaged()
      {
         CaptiveSetupPolicy.Draw(Facts(new CaptiveSceneSetup[0], CaptiveSceneSetup.None), _ => 0).Should().Be(CaptiveSceneSetup.None);
         CaptiveSetupPolicy.Draw(null, _ => 0).Should().Be(CaptiveSceneSetup.None);
      }

      // STAKE: the draw is pure: the same facts and roll give the same staging, so the game and the deterministic bench agree.
      [Test]
      public void GIVEN_the_same_facts_and_roll_WHEN_drawn_twice_THEN_the_result_is_the_same()
      {
         CaptiveSceneSetup a = CaptiveSetupPolicy.Draw(Facts(All, CaptiveSceneSetup.AsleepAmbush), _ => 0);
         CaptiveSetupPolicy.Draw(Facts(All, CaptiveSceneSetup.AsleepAmbush), _ => 0).Should().Be(a);
      }

      private static CaptiveSetupFacts Facts(IReadOnlyList<CaptiveSceneSetup> choices, CaptiveSceneSetup last)
         => new() {Choices = choices, LastSetup = last};
   }
}
