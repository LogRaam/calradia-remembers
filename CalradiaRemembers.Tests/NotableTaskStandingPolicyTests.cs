// Code written by Gabriel Mailhot, 06/12/2026.
// NotableTaskStandingPolicy decides what a task done (or failed) for a notable changes in the game's own standing: the vanilla
// relation with the giver and the giver's power. Gabriel (06/12/2026) ruled a commoner's task pays "comme les quetes", the
// game's own notable quests. If this is wrong, a notable's task pays less than the game's own for the same deed, a lord's task
// starts moving notables' power, or a lair that hid costs the player a relation he could not have kept.

#region

using CalradiaRemembers.Logic.Quests;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class NotableTaskStandingPolicyTests
   {
      // THE RULING ("comme les quetes"): a task done for a notable moves relation and power as the game's notable quests do.
      [Test]
      public void GIVEN_a_task_done_for_a_notable_WHEN_it_is_settled_THEN_relation_and_power_rise_as_in_the_games_quests()
      {
         NotableTaskStanding s = NotableTaskStandingPolicy.For(new NotableTaskFacts {GiverIsNotable = true, Succeeded = true});

         s.RelationChange.Should().Be(5);
         s.PowerChange.Should().Be(10);
      }

      // THE RULING, the other way: the game's notable quests cost relation and power when the player fails them.
      [Test]
      public void GIVEN_a_broken_word_to_a_notable_WHEN_it_is_settled_THEN_relation_and_power_fall_as_in_the_games_quests()
      {
         NotableTaskStanding s = NotableTaskStandingPolicy.For(new NotableTaskFacts {GiverIsNotable = true, BrokenWord = true});

         s.RelationChange.Should().Be(-5);
         s.PowerChange.Should().Be(-10);
      }

      // STAKE: a bandit lair that hid until scouted is no broken word (the no-fault rule): it costs nothing here.
      [Test]
      public void GIVEN_a_lapse_that_was_no_broken_word_WHEN_it_is_settled_THEN_nothing_changes()
      {
         NotableTaskStandingPolicy.For(new NotableTaskFacts {GiverIsNotable = true}).IsNone.Should().BeTrue();
      }

      // STAKE: a lord has no notable's power to gain; his tasks keep their own reward.
      [Test]
      public void GIVEN_a_lords_task_WHEN_it_is_settled_THEN_nothing_changes_here()
      {
         NotableTaskStandingPolicy.For(new NotableTaskFacts {Succeeded = true}).IsNone.Should().BeTrue();
         NotableTaskStandingPolicy.For(new NotableTaskFacts {BrokenWord = true}).IsNone.Should().BeTrue();
         NotableTaskStandingPolicy.For(null).IsNone.Should().BeTrue();
      }
   }
}
