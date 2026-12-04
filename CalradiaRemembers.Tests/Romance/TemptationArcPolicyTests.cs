// Code written by Gabriel Mailhot, 03/12/2026.
// TemptationArcPolicy decides the arc facts around the Temptation intent (ROADMAP, ratified by Gabriel 03/12/2026): only
// one NPC pursues the married player at a time, a refusal keeps her from pressing for a while, and a pursuit that goes
// nowhere ends on its own. Its answers feed TemptationIntentPolicy (AnotherTemptationActive, RefusalCooldownActive) when a
// conversation opens. If it is wrong, two women court the player at once (the caricature the guards forbid), a refusal
// is ignored the very next day (the player's choice is not real), or one pursuer locks the feature forever.

#region

using CalradiaRemembers.Logic.Romance;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Romance
{
   [TestFixture]
   public sealed class TemptationArcPolicyTests
   {
      private const int Season = 21;
      private const int Year = 84;

      // STAKE: increment 3c, a refusal she accepted is remembered, so she does not greet the player next time as if it
      // never happened.
      [Test]
      public void GIVEN_a_plain_refusal_she_accepted_WHEN_she_remembers_it_THEN_the_memory_names_the_player_and_her_letting_go()
         => TemptationArcPolicy.RefusalMemoryLine("Gabriel").Should().Contain("Gabriel turned me away plainly").And.Contain("let them be");

      // STAKE: one at a time (ROADMAP guard). While Brenna pursues the player, Eirlys waits her turn.
      [Test]
      public void GIVEN_another_npc_pursuing_WHEN_a_second_is_judged_THEN_she_waits()
         => TemptationArcPolicy.AnotherIsPursuing(Arc(npc: "eirlys", pursuer: "brenna", since: 100, today: 110)).Should().BeTrue();

      // STAKE: the pursuer herself is not blocked by her own pursuit, or the arc would end the moment it began.
      [Test]
      public void GIVEN_she_is_the_pursuer_WHEN_judged_THEN_her_own_pursuit_does_not_stop_her()
         => TemptationArcPolicy.AnotherIsPursuing(Arc(npc: "brenna", pursuer: "brenna", since: 100, today: 110)).Should().BeFalse();

      // STAKE: nobody pursuing leaves the way open.
      [Test]
      public void GIVEN_nobody_pursuing_WHEN_judged_THEN_the_way_is_open()
         => TemptationArcPolicy.AnotherIsPursuing(Arc(npc: "eirlys", pursuer: null, since: 0, today: 110)).Should().BeFalse();

      // STAKE: a pursuit gone stale must not lock the feature for the rest of the campaign: once it has run its year,
      // another may begin.
      [Test]
      public void GIVEN_a_pursuit_that_has_run_its_year_WHEN_another_is_judged_THEN_it_no_longer_blocks_her()
         => TemptationArcPolicy.AnotherIsPursuing(Arc(npc: "eirlys", pursuer: "brenna", since: 100, today: 100 + Year)).Should().BeFalse();

      // STAKE: the guards' "a pursuit must end": a woman the player never answers does not steer every conversation for
      // the rest of the campaign. After a year the pursuit ends on its own.
      [Test]
      public void GIVEN_a_pursuit_of_a_full_year_WHEN_judged_THEN_it_has_run_its_course()
         => TemptationArcPolicy.PursuitHasRunItsCourse(Arc(npc: "brenna", pursuer: "brenna", since: 100, today: 100 + Year)).Should().BeTrue();

      // STAKE: a pursuit is not cut short a day early: it holds until the full length.
      [Test]
      public void GIVEN_a_pursuit_one_day_short_of_a_year_WHEN_judged_THEN_it_still_stands()
         => TemptationArcPolicy.PursuitHasRunItsCourse(Arc(npc: "brenna", pursuer: "brenna", since: 100, today: 100 + Year - 1)).Should().BeFalse();

      // STAKE: the player's choice is real (ROADMAP guard): refused today, she does not press again inside the season.
      [Test]
      public void GIVEN_a_refusal_within_the_season_WHEN_judged_THEN_she_does_not_press_again()
         => TemptationArcPolicy.RefusalIsFresh(Arc(npc: "brenna", ended: 200, today: 200 + Season - 1)).Should().BeTrue();

      // STAKE: rare, not never: once the season has passed she may try once more, as the guards allow ("returns once
      // weeks later").
      [Test]
      public void GIVEN_a_season_since_the_refusal_WHEN_judged_THEN_she_may_try_again()
         => TemptationArcPolicy.RefusalIsFresh(Arc(npc: "brenna", ended: 200, today: 200 + Season)).Should().BeFalse();

      // STAKE: a woman never refused carries no cooldown.
      [Test]
      public void GIVEN_never_refused_WHEN_judged_THEN_no_cooldown_holds_her()
         => TemptationArcPolicy.RefusalIsFresh(Arc(npc: "brenna", ended: null, today: 500)).Should().BeFalse();

      // STAKE: no arc read at all must mean "no obstacle", never a crash in the caller.
      [Test]
      public void GIVEN_no_arc_facts_WHEN_judged_THEN_nothing_blocks_and_nothing_crashes()
      {
         TemptationArcPolicy.AnotherIsPursuing(null).Should().BeFalse();
         TemptationArcPolicy.RefusalIsFresh(null).Should().BeFalse();
         TemptationArcPolicy.PursuitHasRunItsCourse(null).Should().BeFalse();
      }

      private static TemptationArcFacts Arc(string npc, string pursuer = null, int since = 0, int? ended = null, int today = 0)
         => new() {
            NpcId = npc, ActivePursuerId = pursuer, ActiveSinceDay = since, EndedOnDay = ended, Today = today,
            CooldownDays = Season, PursuitLastsDays = Year
         };
   }
}
