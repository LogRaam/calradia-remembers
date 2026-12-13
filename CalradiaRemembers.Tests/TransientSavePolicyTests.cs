// Code written by Gabriel Mailhot, 13/12/2026.
// Documents when one of the mod's transient parties (couriers, sergeants, bounty hunters) may be taken off the map before
// a save. Thoragoros1 (Nexus, 12/12/2026): clicking to fight the bounty hunters crashed, and a save made just before would
// not load. If this rule is wrong one way, a party still in a battle, an encounter or holding the player is disbanded
// under the game (a crash, a save that will not load); wrong the other way, parties the save should drop are written
// into it.

#region

using CalradiaRemembers.Logic;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class TransientSavePolicyTests
   {
      // STAKE: the report itself: the player saves on the "you have encountered the bounty hunters" screen; the band must
      // still be there when they click to fight, and in the save they made.
      [Test]
      public void GIVEN_the_band_the_player_just_met_WHEN_the_game_saves_THEN_it_stays()
      {
         TransientSavePolicy.IsEngaged(new TransientSaveFacts {InThePlayersEncounter = true}).Should().BeTrue();
      }

      // STAKE: a courier or a band fighting someone else (bandits on the road) is inside a battle the game is still
      // resolving; disbanding it there corrupts that battle the same way.
      [Test]
      public void GIVEN_a_party_in_any_battle_WHEN_the_game_saves_THEN_it_stays()
      {
         TransientSavePolicy.IsEngaged(new TransientSaveFacts {InABattle = true}).Should().BeTrue();
      }

      // STAKE: hunters who took the player hold them for up to an hour before the handover to the realm's sovereign;
      // disbanded then, the player is a prisoner of nobody.
      [Test]
      public void GIVEN_a_band_holding_the_player_WHEN_the_game_saves_THEN_it_stays()
      {
         TransientSavePolicy.IsEngaged(new TransientSaveFacts {HoldsThePlayer = true}).Should().BeTrue();
      }

      // STAKE: a party simply riding on the map is still taken off before the save and put back after, as since
      // 26/09/2026: transient parties stay out of the save unless they must be in it.
      [Test]
      public void GIVEN_a_party_merely_riding_WHEN_the_game_saves_THEN_it_is_taken_off_as_before()
      {
         TransientSavePolicy.IsEngaged(new TransientSaveFacts()).Should().BeFalse();
         TransientSavePolicy.IsEngaged(null).Should().BeFalse();
      }
   }
}
