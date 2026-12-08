// Code written by Gabriel Mailhot, 06/12/2026.
// SceneSheetPolicy draws what a scene holds when the conversation opens, from a closed catalogue, with the game's dice
// (Gabriel 06/12/2026: the scene "composee d'avance comme on le fait avec un Tale... les objets seraient determines a
// l'ouverture de la conversation, base sur le contexte du jeu"). The sheet feeds the observations and every NPC's
// prompt. If it is wrong, a search turns up a weapon every time (escape made free), a dungeon holds a tree, a summer
// scene holds icicles, or an NPC denies the dagger the player just saw. PerceptionPolicy decides how much of it, and of
// people, the player perceives by his skills ("les competences aident", Gabriel 06/12/2026).

#region

using System.Linq;
using CalradiaRemembers.Logic.AuthoredQuests;
using CalradiaRemembers.Logic.Perception;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Perception
{
   [TestFixture]
   public sealed class SceneSheetPolicyTests
   {
      private static SceneSheetFacts At(ScenePlace place, string season = "summer")
         => new() {Place = place, Surroundings = new SceneSurroundingsFacts {Season = season, Hour = 14}};

      // STAKE: the mod declares what is possible before the model speaks; anything outside the catalogue would be invented.
      [Test]
      public void GIVEN_any_place_WHEN_the_sheet_is_drawn_THEN_every_object_comes_from_the_catalogue_and_none_twice()
      {
         foreach (ScenePlace place in System.Enum.GetValues(typeof(ScenePlace)).Cast<ScenePlace>())
         {
            SceneSheet sheet = SceneSheetPolicy.Draw(At(place), StubRandomSource.AlwaysLow);

            sheet.Entries.Should().OnlyContain(e => SceneSheetPolicy.Catalogue.Contains(e.Spec));
            sheet.Entries.Select(e => e.Spec.Key).Should().OnlyHaveUniqueItems();
         }
      }

      // STAKE: "nothing useful" must be the common answer, or every search for a weapon succeeds and escape is free.
      [Test]
      public void GIVEN_dice_that_miss_both_weapon_rolls_WHEN_the_sheet_is_drawn_THEN_it_holds_no_weapon_of_any_kind()
      {
         SceneSheet sheet = SceneSheetPolicy.Draw(At(ScenePlace.BanditCamp), StubRandomSource.AlwaysHigh);

         sheet.Entries.Should().NotContain(e => e.Spec.Kind == SceneObjectKind.Weapon || e.Spec.Kind == SceneObjectKind.ImprovisedWeapon);
      }

      // STAKE: when the dice do fall for it, a camp where arms are carried can hold a real weapon.
      [Test]
      public void GIVEN_dice_that_hit_the_weapon_roll_WHEN_a_bandit_camp_is_drawn_THEN_it_holds_a_real_weapon()
      {
         SceneSheet sheet = SceneSheetPolicy.Draw(At(ScenePlace.BanditCamp), StubRandomSource.AlwaysLow);

         sheet.Entries.Should().Contain(e => e.Spec.Kind == SceneObjectKind.Weapon);
      }

      // STAKE: a dungeon cell holding a fallen branch or the treeline would break the scene at the first look.
      [Test]
      public void GIVEN_a_dungeon_WHEN_its_candidates_are_read_THEN_nothing_of_the_open_air_is_among_them()
      {
         SceneSheetPolicy.Candidates(At(ScenePlace.Dungeon)).Should().NotContain(s => s.OutdoorsOnly);
      }

      // STAKE: icicles in summer, or no ice in a winter village, would tell the player the scene ignores the season.
      [Test]
      public void GIVEN_the_season_WHEN_a_village_s_candidates_are_read_THEN_winter_things_appear_only_in_winter()
      {
         SceneSheetPolicy.Candidates(At(ScenePlace.Village, "summer")).Should().NotContain(s => s.Season == "winter");
         SceneSheetPolicy.Candidates(At(ScenePlace.Village, "Winter")).Should().Contain(s => s.Key == "icicle");
      }

      // STAKE: a place the game could not name still gets a plausible sheet, never something that needs the open air.
      [Test]
      public void GIVEN_an_unknown_place_WHEN_its_candidates_are_read_THEN_only_things_any_room_could_hold_remain()
      {
         SceneSheetPolicy.Candidates(At(ScenePlace.Unknown)).Should().OnlyContain(s => s.Places.Length == 0 && !s.OutdoorsOnly);
      }

      // STAKE: the block must tell every NPC the list is closed and shared, or one denies the dagger or produces another.
      [Test]
      public void GIVEN_a_sheet_WHEN_it_is_written_for_the_prompt_THEN_it_lists_each_object_with_its_distance_and_says_the_list_is_closed()
      {
         SceneSheet sheet = SceneSheetPolicy.Draw(At(ScenePlace.Tavern), StubRandomSource.AlwaysLow);

         string block = SceneSheetText.Compose(sheet);

         block.Should().Contain("nothing else of use").And.Contain("the same for everyone");
         // Not a list to recite: the objects come up when someone looks, reaches or uses one.
         block.Should().Contain("only when someone looks for it");
         foreach (SceneSheetEntry e in sheet.Entries) block.Should().Contain(e.Spec.Words + ", " + SceneSheetText.DistanceWords(e.Distance));
      }

      // STAKE: Wendy (Discord, 08/12/2026) left the tavern mid-talk and the scene kept being described as the tavern. The
      // block is the OPENING place; it must tell the characters that if the talk has moved, they follow it, or the scene
      // stays stuck where it began.
      [Test]
      public void GIVEN_a_sheet_WHEN_it_is_written_THEN_it_says_to_follow_the_talk_if_it_has_moved_from_the_opening_place()
      {
         string block = SceneSheetText.Compose(SceneSheetPolicy.Draw(At(ScenePlace.Tavern), StubRandomSource.AlwaysLow));

         block.Should().Contain("where the talk BEGAN").And.Contain("follow where it has gone");
      }

      // STAKE: an empty sheet must add no block at all, rather than a header promising objects that are not there.
      [Test]
      public void GIVEN_an_empty_sheet_WHEN_it_is_written_THEN_there_is_no_block()
      {
         SceneSheetText.Compose(new SceneSheet()).Should().BeNull();
      }

      // ── Perception by skill ─────────────────────────────────────────────

      // STAKE: Gabriel: the skills help; a skilled courtier or rogue reads more than a clumsy one.
      [Test]
      public void GIVEN_the_player_s_skills_WHEN_he_reads_someone_THEN_the_better_of_charm_and_roguery_sets_how_much_he_sees()
      {
         PerceptionPolicy.ReadingPeople(new PeopleReadingFacts {PlayerCharm = 20, PlayerRoguery = 30}).Should().Be(PerceptionDepth.Vague);
         PerceptionPolicy.ReadingPeople(new PeopleReadingFacts {PlayerCharm = 20, PlayerRoguery = PerceptionPolicy.FairEyeSkill}).Should().Be(PerceptionDepth.Fair);
         PerceptionPolicy.ReadingPeople(new PeopleReadingFacts {PlayerCharm = PerceptionPolicy.KeenEyeSkill}).Should().Be(PerceptionDepth.Keen);
      }

      // STAKE: a calculating character hides what he feels; reading him as easily as an open one would flatten him.
      [Test]
      public void GIVEN_a_calculating_character_WHEN_a_keen_reader_watches_him_THEN_he_reads_him_only_fairly()
      {
         PerceptionPolicy.ReadingPeople(new PeopleReadingFacts {PlayerCharm = 200, TargetCalculating = 1}).Should().Be(PerceptionDepth.Fair);
      }

      // STAKE: the night must dim the eye, or a scout sees as much in the dark as at noon.
      [Test]
      public void GIVEN_the_night_WHEN_a_keen_scout_looks_around_THEN_his_eye_is_only_fair()
      {
         PerceptionPolicy.Noticing(new NoticingFacts {PlayerScouting = 200, IsNight = true}).Should().Be(PerceptionDepth.Fair);
         PerceptionPolicy.Noticing(new NoticingFacts {PlayerScouting = 200}).Should().Be(PerceptionDepth.Keen);
      }

      // STAKE: plain things are seen by anyone; a hidden one rewards the keen eye, or a fair one when it is within reach.
      [Test]
      public void GIVEN_a_hidden_object_WHEN_eyes_of_each_depth_look_THEN_only_a_keen_eye_or_a_fair_one_at_arm_s_length_finds_it()
      {
         var hidden = new SceneSheetEntry {Spec = new SceneObjectSpec {Key = "x", Words = "a key on a nail", Hidden = true}, Distance = SceneDistance.AFewPaces};
         var hiddenAtHand = new SceneSheetEntry {Spec = hidden.Spec, Distance = SceneDistance.AtHand};
         var plain = new SceneSheetEntry {Spec = new SceneObjectSpec {Key = "y", Words = "a bench"}, Distance = SceneDistance.AcrossThePlace};

         PerceptionPolicy.Notices(plain, PerceptionDepth.Vague).Should().BeTrue();
         PerceptionPolicy.Notices(hidden, PerceptionDepth.Vague).Should().BeFalse();
         PerceptionPolicy.Notices(hidden, PerceptionDepth.Fair).Should().BeFalse();
         PerceptionPolicy.Notices(hiddenAtHand, PerceptionDepth.Fair).Should().BeTrue();
         PerceptionPolicy.Notices(hidden, PerceptionDepth.Keen).Should().BeTrue();
      }
   }
}
