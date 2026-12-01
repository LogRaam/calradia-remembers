// Code written by Gabriel Mailhot, 01/12/2026.
// CaptorAppetitePolicy draws, for the whole cast of a captive scene at once, an appetite per captor that the prompt
// then enacts (Gabriel 01/12/2026: "enrichir chaque NPC aleatoirement pour leur donner un caractere propre qui
// influencera leurs actions dans la scene"). What matters to a player is that the draw is always COHERENT: a scene
// must never stall because nobody acts, two rival voyeurs must not both claim to only watch, and the chief must
// stay the chief. These tests pin those guarantees; if one breaks, a real scene can open with every captor standing
// back, or with a "subordinate" who leads. The free-draw mapping and the kink lean are pinned too, because they are
// what make "she takes first" and "she only watches" happen at the rates intended.

#region

using System;
using System.Collections.Generic;
using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public class CaptorAppetitePolicyTests
   {
      // Stake: with the opt-in switch off the scene must behave exactly as it does today, so every captor is Unset
      // and the prompt renders no appetite line at all.
      [Test]
      public void GIVEN_the_switch_is_off_WHEN_drawing_THEN_every_captor_is_unset()
      {
         CaptorAppetiteCast cast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {FeatureEnabled = false, OtherCaptorCount = 2}, Rolls(0, 0, 0));

         cast.Lead.Should().Be(CaptorAppetite.Unset);
         cast.Others.Should().OnlyContain(a => a == CaptorAppetite.Unset);
         cast.Others.Should().HaveCount(2);
      }

      // Stake: a real hero's own character must steer the scene (Gabriel's "les traits [...] devraient influencer").
      // When the lead has a lean, it is used verbatim, not re-drawn.
      [Test]
      public void GIVEN_the_lead_has_a_lean_WHEN_drawing_THEN_the_lean_is_used()
      {
         CaptorAppetiteCast cast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {FeatureEnabled = true, OtherCaptorCount = 1, LeadLean = CaptorAppetite.Voyeur},
            _ => 0);

         cast.Lead.Should().Be(CaptorAppetite.Voyeur);
      }

      // Stake: the lead leads. A submissive lean (from a Submission kink) would otherwise make the chief a Follower,
      // leaving a scene with nobody in charge; it is remapped to an active appetite.
      [Test]
      public void GIVEN_a_follower_lean_on_the_lead_WHEN_drawing_THEN_the_lead_is_made_active()
      {
         CaptorAppetiteCast cast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {FeatureEnabled = true, OtherCaptorCount = 1, LeadLean = CaptorAppetite.Follower},
            _ => 0);

         cast.Lead.Should().NotBe(CaptorAppetite.Follower);
      }

      // Stake: a Voyeur needs someone to watch. A lone captor who would only watch means a beat where nobody touches
      // the prisoner at all; with no men present the lead is made hands-on instead.
      [Test]
      public void GIVEN_a_lone_voyeur_lead_WHEN_drawing_THEN_it_becomes_hands_on()
      {
         CaptorAppetiteCast cast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {FeatureEnabled = true, OtherCaptorCount = 0, LeadLean = CaptorAppetite.Voyeur},
            _ => 0);

         cast.Lead.Should().Be(CaptorAppetite.HandsOn);
         cast.Others.Should().BeEmpty();
      }

      // Stake: two captors who each "only watch and direct" contradict each other and leave the beat without hands.
      // At most one Voyeur stands; a second would-be watcher takes an active turn.
      [Test]
      public void GIVEN_the_lead_watches_and_a_man_would_also_watch_WHEN_drawing_THEN_only_one_voyeur_stands()
      {
         CaptorAppetiteCast cast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {
               FeatureEnabled = true, OtherCaptorCount = 1, LeadLean = CaptorAppetite.Voyeur,
               OtherLeans = new[] {CaptorAppetite.Voyeur}
            }, _ => 0);

         cast.Lead.Should().Be(CaptorAppetite.Voyeur);
         cast.Others[0].Should().NotBe(CaptorAppetite.Voyeur);
      }

      // Stake: Gabriel's "elle regarde ses soldats prendre le joueur sans qu'elle en profite" must still have someone
      // doing the taking. When the lead only watches and every man would hang back, one man is forced to act.
      [Test]
      public void GIVEN_a_watching_lead_and_only_followers_WHEN_drawing_THEN_one_man_is_forced_active()
      {
         CaptorAppetiteCast cast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {
               FeatureEnabled = true, OtherCaptorCount = 2, LeadLean = CaptorAppetite.Voyeur,
               OtherLeans = new[] {CaptorAppetite.Follower, CaptorAppetite.Follower}
            }, _ => 0);

         cast.Lead.Should().Be(CaptorAppetite.Voyeur);
         (cast.Others[0] != CaptorAppetite.Follower && cast.Others[0] != CaptorAppetite.Voyeur).Should().BeTrue();
      }

      // Stake: the kink lean is how a real hero's character reaches the scene. Each mapping below is what a player
      // who set that kink would expect to see colour the captor's actions.
      [TestCase(Kink.Voyeurism, CaptorAppetite.Voyeur)]
      [TestCase(Kink.Sadism, CaptorAppetite.Sadist)]
      [TestCase(Kink.FearPlay, CaptorAppetite.Sadist)]
      [TestCase(Kink.Possessiveness, CaptorAppetite.Possessive)]
      [TestCase(Kink.Degradation, CaptorAppetite.Degrader)]
      [TestCase(Kink.Dominance, CaptorAppetite.HandsOn)]
      [TestCase(Kink.FreeUse, CaptorAppetite.HandsOn)]
      [TestCase(Kink.Submission, CaptorAppetite.Follower)]
      public void GIVEN_a_kink_WHEN_leaning_THEN_it_maps_to_the_matching_appetite(Kink kink, CaptorAppetite expected)
         => CaptorAppetitePolicy.LeanFromKinks(new[] {kink}).Should().Be(expected);

      // Stake: a hero with no scene-shaping kink must be drawn free, not forced into a default character.
      [Test]
      public void GIVEN_no_scene_shaping_kink_WHEN_leaning_THEN_it_is_unset()
      {
         CaptorAppetitePolicy.LeanFromKinks(new[] {Kink.PublicAffection, Kink.Praise}).Should().Be(CaptorAppetite.Unset);
         CaptorAppetitePolicy.LeanFromKinks(new Kink[0]).Should().Be(CaptorAppetite.Unset);
         CaptorAppetitePolicy.LeanFromKinks(null).Should().Be(CaptorAppetite.Unset);
      }

      // Stake: when a hero has several kinks, the most scene-shaping one wins, so a dominant sadist reads as a Sadist
      // (the sharper flavour) rather than a plain hands-on captor.
      [Test]
      public void GIVEN_several_kinks_WHEN_leaning_THEN_the_most_specific_wins()
         => CaptorAppetitePolicy.LeanFromKinks(new[] {Kink.Dominance, Kink.Sadism}).Should().Be(CaptorAppetite.Sadist);

      // Stake: the free draw must span the table, so scenes vary. A roll at the start of the table is hands-on, one
      // in the Voyeur band watches (kept, because a man is present to watch), and one at the end hangs back.
      [Test]
      public void GIVEN_free_draws_WHEN_rolling_across_the_table_THEN_the_bands_map_as_weighted()
      {
         // Lead rolls first, then each man. Lead 0 -> HandsOn; one man roll 30 -> Voyeur (kept, lead not a voyeur);
         // one man roll 95 -> Follower.
         CaptorAppetiteCast cast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {FeatureEnabled = true, OtherCaptorCount = 2}, Rolls(0, 30, 95));

         cast.Lead.Should().Be(CaptorAppetite.HandsOn);
         cast.Others[0].Should().Be(CaptorAppetite.Voyeur);
         cast.Others[1].Should().Be(CaptorAppetite.Follower);
      }

      // Stake: the same rolls must always give the same cast, so a captured scene can be replayed and a test is stable.
      [Test]
      public void GIVEN_the_same_rolls_WHEN_drawing_twice_THEN_the_cast_is_identical()
      {
         CaptorAppetiteCastFacts facts = new() {FeatureEnabled = true, OtherCaptorCount = 3};

         CaptorAppetiteCast a = CaptorAppetitePolicy.DrawCast(facts, Rolls(10, 45, 60, 88));
         CaptorAppetiteCast b = CaptorAppetitePolicy.DrawCast(facts, Rolls(10, 45, 60, 88));

         a.Lead.Should().Be(b.Lead);
         a.Others.Should().Equal(b.Others);
      }

      // Stake: the roster phrase is what lets the LEAD narrate each man distinctly on a shared beat. Every active
      // appetite must carry a phrase; Unset must be empty so the feature-off scene adds nothing to the roster.
      [Test]
      public void GIVEN_each_appetite_WHEN_phrased_for_the_roster_THEN_actives_have_text_and_unset_is_empty()
      {
         CaptorAppetitePolicy.RosterPhrase(CaptorAppetite.Unset).Should().BeEmpty();
         foreach (CaptorAppetite a in new[] {
                     CaptorAppetite.HandsOn, CaptorAppetite.Voyeur, CaptorAppetite.Brute, CaptorAppetite.Sadist,
                     CaptorAppetite.Possessive, CaptorAppetite.Degrader, CaptorAppetite.Follower
                  })
            CaptorAppetitePolicy.RosterPhrase(a).Should().NotBeNullOrEmpty();
      }

      private static Func<int, int> Rolls(params int[] values)
      {
         var i = 0;

         return _ => values[i++];
      }
   }
}
