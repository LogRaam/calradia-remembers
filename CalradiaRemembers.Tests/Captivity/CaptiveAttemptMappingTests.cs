// Code written by Gabriel Mailhot, 07/12/2026.
// The pure maps the captive-agency wiring feeds into the adjudication: a captor's appetite into how hard they are to move,
// and a staging into whether a physical break is even possible. What breaks if these are wrong: a sadist as persuadable as
// a voyeur (the captor's nature stops mattering), or a prisoner lashed to a table sprinting free (the staging ignored).
// These pin the ordering that matters (the cruel appetites resist, the detached ones can be reached) and the exact set of
// stagings that forbid a body-break.

#region

using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Captivity
{
   [TestFixture]
   public sealed class CaptiveAttemptMappingTests
   {
      // STAKE: the captor's nature must decide how reachable they are. A sadist savours it and barely bends; a voyeur or a
      // follower is far more persuadable. If this ordering broke, talking your way out would not depend on who holds you.
      [Test]
      public void GIVEN_appetites_WHEN_mapping_resistance_THEN_the_cruel_resist_and_the_detached_can_be_reached()
      {
         int sadist = CaptiveAttemptMapping.ResistanceForAppetite(CaptorAppetite.Sadist);
         int handsOn = CaptiveAttemptMapping.ResistanceForAppetite(CaptorAppetite.HandsOn);
         int voyeur = CaptiveAttemptMapping.ResistanceForAppetite(CaptorAppetite.Voyeur);
         int follower = CaptiveAttemptMapping.ResistanceForAppetite(CaptorAppetite.Follower);

         sadist.Should().BeGreaterThan(handsOn);
         handsOn.Should().BeGreaterThan(voyeur);
         follower.Should().BeLessThan(handsOn);
         sadist.Should().BeInRange(0, 100);
         voyeur.Should().BeInRange(0, 100);
      }

      // STAKE: an unknown or unset appetite must not read as either extreme (no accidental "always resists" or "always bends");
      // it sits middling.
      [Test]
      public void GIVEN_an_unset_appetite_WHEN_mapping_resistance_THEN_it_is_middling()
      {
         CaptiveAttemptMapping.ResistanceForAppetite(CaptorAppetite.Unset).Should().Be(55);
      }

      // STAKE: Modslave-style realism. A prisoner bound to a table, suspended, blindfolded or in a pitch-dark cell cannot
      // break free by the body; the physical-escape lever must be dead there (persuasion and leverage still open). If a
      // staging that pins the body were missed, a hog-tied prisoner could run.
      [TestCase(CaptiveSceneSetup.BoundToTable)]
      [TestCase(CaptiveSceneSetup.Suspended)]
      [TestCase(CaptiveSceneSetup.Blindfolded)]
      [TestCase(CaptiveSceneSetup.DarkCell)]
      public void GIVEN_a_body_pinning_staging_WHEN_asked_THEN_a_physical_escape_is_blocked(CaptiveSceneSetup setup)
      {
         CaptiveAttemptMapping.SetupBlocksPhysicalEscape(setup).Should().BeTrue();
      }

      // STAKE: an ordinary staging must NOT block a physical break, or the player would never get the slim chance to run from
      // a public circle or a cold open.
      [TestCase(CaptiveSceneSetup.None)]
      [TestCase(CaptiveSceneSetup.PublicCircle)]
      [TestCase(CaptiveSceneSetup.ChiefsLesson)]
      [TestCase(CaptiveSceneSetup.ColdOpen)]
      public void GIVEN_an_ordinary_staging_WHEN_asked_THEN_a_physical_escape_is_not_blocked(CaptiveSceneSetup setup)
      {
         CaptiveAttemptMapping.SetupBlocksPhysicalEscape(setup).Should().BeFalse();
      }
   }
}
