// Code written by Gabriel Mailhot, 06/12/2026.
// ScenePlaceRules reads where the player stands into the kind of place the scene sheet is drawn for, for an ordinary
// conversation and for a captive scene alike (Gabriel 06/12/2026: the scene composer "doit fonctionner pour le chat et le
// captivity event"). If it is wrong, a prisoner in a dungeon finds a treeline to run for, a tavern talk holds a weapon
// rack, or a bandit's captive on the road is told he sits in a lord's hall.

#region

using CalradiaRemembers.Logic.Perception;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Perception
{
   [TestFixture]
   public sealed class ScenePlaceRulesTests
   {
      // STAKE: a captive in a town's dungeon must get a cell's objects, whatever room the game last placed him in.
      [Test]
      public void GIVEN_a_captive_held_by_a_settlement_WHEN_the_place_is_read_THEN_it_is_a_dungeon()
      {
         ScenePlaceRules.From(new ScenePlaceFacts {PlayerIsCaptive = true, HeldInASettlement = true, InSettlement = true, IsTown = true, RoomId = "tavern"})
                        .Should().Be(ScenePlace.Dungeon);
      }

      // STAKE: bandits keep their prisoners in their hideout; its sheet is the camp's, not a dungeon's.
      [Test]
      public void GIVEN_a_captive_in_a_bandit_hideout_WHEN_the_place_is_read_THEN_it_is_a_bandit_camp()
      {
         ScenePlaceRules.From(new ScenePlaceFacts {PlayerIsCaptive = true, HeldInASettlement = true, IsHideout = true, CaptorIsBandit = true})
                        .Should().Be(ScenePlace.BanditCamp);
      }

      // STAKE: a band on the move drags its prisoner along the road; a lord's party keeps him in its camp.
      [Test]
      public void GIVEN_a_captive_held_by_a_moving_party_WHEN_the_place_is_read_THEN_bandits_mean_the_road_and_a_lord_means_his_camp()
      {
         ScenePlaceRules.From(new ScenePlaceFacts {PlayerIsCaptive = true, CaptorIsBandit = true}).Should().Be(ScenePlace.OpenCountry);
         ScenePlaceRules.From(new ScenePlaceFacts {PlayerIsCaptive = true}).Should().Be(ScenePlace.ArmyCamp);
      }

      // STAKE: the room the game put the player in outranks the settlement (the same reading the scene type already uses).
      [Test]
      public void GIVEN_a_free_player_in_a_room_WHEN_the_place_is_read_THEN_the_room_decides()
      {
         ScenePlaceRules.From(new ScenePlaceFacts {InSettlement = true, IsCastle = true, RoomId = "tavern"}).Should().Be(ScenePlace.Tavern);
         ScenePlaceRules.From(new ScenePlaceFacts {InSettlement = true, IsTown = true, RoomId = "lordshall"}).Should().Be(ScenePlace.LordsHall);
         ScenePlaceRules.From(new ScenePlaceFacts {InSettlement = true, IsTown = true, RoomId = "prison"}).Should().Be(ScenePlace.Dungeon);
      }

      // STAKE: with no particular room, a town is its streets, a village its lanes, a castle its keep.
      [Test]
      public void GIVEN_a_free_player_in_no_particular_room_WHEN_the_place_is_read_THEN_the_settlement_decides()
      {
         ScenePlaceRules.From(new ScenePlaceFacts {InSettlement = true, IsTown = true, RoomId = "center"}).Should().Be(ScenePlace.TownStreet);
         ScenePlaceRules.From(new ScenePlaceFacts {InSettlement = true, IsVillage = true}).Should().Be(ScenePlace.Village);
         ScenePlaceRules.From(new ScenePlaceFacts {InSettlement = true, IsCastle = true}).Should().Be(ScenePlace.LordsHall);
      }

      // STAKE: a talk on the campaign map happens on the road, or in the army's camp when the player marches with one.
      [Test]
      public void GIVEN_a_free_player_outside_any_settlement_WHEN_the_place_is_read_THEN_it_is_the_road_or_the_army_camp()
      {
         ScenePlaceRules.From(new ScenePlaceFacts()).Should().Be(ScenePlace.OpenCountry);
         ScenePlaceRules.From(new ScenePlaceFacts {InArmy = true}).Should().Be(ScenePlace.ArmyCamp);
      }
   }
}
