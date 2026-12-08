// Code written by Gabriel Mailhot, 06/12/2026.
// ObservationPrompt writes what the perception narrator is given when the player observes (`+...+`, Gabriel 06/12/2026:
// looking "sans que le NPC reponde", the answer "ne devrait pas etre un beat de la conversation"; "les competences
// aident"). The player's eye decides what reaches the narrator: what a clumsy eye cannot see, the narrator is never told,
// so it cannot let it slip. If this is wrong, a novice spots the key hidden across the cell, a clumsy reader learns the
// lord's hidden fury, or the narrator makes the NPC answer the look and the scene moves on without the player.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.Perception;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Perception
{
   [TestFixture]
   public sealed class ObservationPromptTests
   {
      private static readonly SceneSheetEntry HiddenKey = new() {
         Spec = new SceneObjectSpec {Key = "key_on_nail", Words = "a key on a nail", Hidden = true}, Distance = SceneDistance.AcrossThePlace
      };

      private static readonly SceneSheetEntry Bench = new() {Spec = new SceneObjectSpec {Key = "bench", Words = "a bench"}, Distance = SceneDistance.AFewPaces};

      private static ObservationFacts With(int scouting = 0, int charm = 0, ObservedPerson person = null)
         => new() {
            Question = "I look around for anything I could use",
            PlayerName = "Arwa",
            Sheet = new SceneSheet {Entries = new List<SceneSheetEntry> {HiddenKey, Bench}},
            PlayerScouting = scouting,
            PlayerCharm = charm,
            People = person == null ? new List<ObservedPerson>() : new List<ObservedPerson> {person}
         };

      private static readonly ObservedPerson Furious = new() {Name = "Bob", Mood = "short-tempered", Shows = "his jaw is clenched and he keeps glancing at the door."};

      // STAKE: a novice who looks around must not be handed the hidden key; only what anyone would see reaches the narrator.
      [Test]
      public void GIVEN_a_clumsy_eye_WHEN_the_player_looks_around_THEN_the_narrator_is_never_told_of_the_hidden_thing()
      {
         string prompt = ObservationPrompt.System(With(scouting: 0));

         prompt.Should().Contain("a bench").And.NotContain("a key on a nail");
      }

      // STAKE: Gabriel: the skills help. A keen scout finds what the others walk past.
      [Test]
      public void GIVEN_a_keen_eye_WHEN_the_player_looks_around_THEN_the_hidden_thing_is_among_what_he_can_see()
      {
         ObservationPrompt.System(With(scouting: PerceptionPolicy.KeenEyeSkill)).Should().Contain("a key on a nail");
      }

      // STAKE: Gabriel's example "+j'observe Bob, est-ce qu'il semble nerveux?+": a clumsy reader gets "hard to tell", never Bob's hidden state.
      [Test]
      public void GIVEN_a_clumsy_reader_WHEN_he_watches_someone_THEN_neither_the_mood_nor_what_shows_reaches_the_narrator()
      {
         string prompt = ObservationPrompt.System(With(charm: 0, person: Furious));

         prompt.Should().Contain("Bob: what they feel cannot be told");
         prompt.Should().NotContain("short-tempered").And.NotContain("jaw is clenched");
      }

      // STAKE: a fair reader sees the plain mood; only a keen one sees the small tells.
      [Test]
      public void GIVEN_readers_of_each_skill_WHEN_they_watch_someone_THEN_the_fair_one_reads_the_mood_and_the_keen_one_the_tells()
      {
         string fair = ObservationPrompt.System(With(charm: PerceptionPolicy.FairEyeSkill, person: Furious));
         string keen = ObservationPrompt.System(With(charm: PerceptionPolicy.KeenEyeSkill, person: Furious));

         fair.Should().Contain("short-tempered").And.NotContain("jaw is clenched");
         keen.Should().Contain("short-tempered").And.Contain("jaw is clenched");
      }

      // STAKE: a calculating character hides himself; even a keen reader then reads only his plain mood.
      [Test]
      public void GIVEN_a_calculating_character_WHEN_a_keen_reader_watches_him_THEN_his_tells_stay_hidden()
      {
         var schemer = new ObservedPerson {Name = Furious.Name, Mood = Furious.Mood, Shows = Furious.Shows, Calculating = 1};

         ObservationPrompt.System(With(charm: PerceptionPolicy.KeenEyeSkill, person: schemer)).Should().NotContain("jaw is clenched");
      }

      // STAKE: the observation is not a beat; the narrator must be told nobody reacts and the scene does not go on.
      [Test]
      public void GIVEN_any_observation_WHEN_the_prompt_is_written_THEN_it_forbids_any_reaction_and_any_false_detail()
      {
         string prompt = ObservationPrompt.System(With());

         prompt.Should().Contain("You are not a character and you take no turn in the scene");
         prompt.Should().Contain("Nobody speaks, moves, notices the look or answers it");
         prompt.Should().Contain("false never is");
      }

      // STAKE: only the last lines of the conversation are read, so a long scene does not drown the question.
      [Test]
      public void GIVEN_a_long_conversation_WHEN_the_prompt_is_written_THEN_only_its_last_lines_are_given()
      {
         var lines = new List<string>();
         for (int i = 1; i <= 20; i++) lines.Add("Bob: line " + i);
         var facts = new ObservationFacts {Question = "q", RecentLines = lines};

         string prompt = ObservationPrompt.System(facts);

         prompt.Should().Contain("Bob: line 20").And.Contain("Bob: line " + (21 - ObservationPrompt.RecentLineCount));
         prompt.Split('\n').Select(l => l.Trim()).Should().NotContain("Bob: line " + (20 - ObservationPrompt.RecentLineCount));
      }

      // STAKE: Gabriel 07/12/2026 (3.0.1): in a tale the place is the tale's own. Its scene stands in place of the sheet, and the
      // narrator is told a look never hands over a find.
      [Test]
      public void GIVEN_a_tale_scene_WHEN_the_prompt_is_written_THEN_the_scene_replaces_the_sheet_and_no_find_is_given()
      {
         var facts = new ObservationFacts {
            Question = "q", PlayerScouting = PerceptionPolicy.KeenEyeSkill, Sheet = With().Sheet,
            TaleScene = new List<string> {"Fresh boot prints in the mud lead into the wood."}
         };

         string prompt = ObservationPrompt.System(facts);

         prompt.Should().Contain("boot prints").And.NotContain("a bench").And.NotContain("a key on a nail");
         prompt.Should().Contain("Never reveal or invent a find");
      }

      // STAKE: whiskeypatt (Discord 07/12/2026), "+I glance at his angry expression+". The player's guess must not come back
      // as a fact: a calm character read as angry is a falsehood told to the player.
      [Test]
      public void GIVEN_a_look_that_assumes_a_mood_WHEN_the_prompt_is_written_THEN_the_guess_is_never_taken_for_a_fact()
      {
         ObservationPrompt.System(With()).Should().Contain("That is a guess, never a fact");
      }

      // STAKE: the observation is not a turn; the narrator must not end by asking what the player does, as a tale's narrator would.
      [Test]
      public void GIVEN_any_observation_WHEN_the_prompt_is_written_THEN_it_never_ends_on_a_question()
      {
         ObservationPrompt.System(With()).Should().Contain("never end on a question");
      }

      // STAKE: the player's own words are what is answered, in the user message, without the plus signs.
      [Test]
      public void GIVEN_an_observation_WHEN_the_user_message_is_written_THEN_it_carries_the_question()
      {
         ObservationPrompt.User(With()).Should().Be("(Arwa only looks, from where they stand) I look around for anything I could use");
      }

      // STAKE: Gabriel 07/12/2026, "une observation ne devrait pas permettre d'actions". Measured that day: +I take the dagger
      // and slip it into my boot+ came back with the dagger in the boot, and +I open the chest+ with the chest opened and its
      // contents invented. The player believes he holds a dagger the game never gave him, and the character never knew.
      [Test]
      public void GIVEN_an_observation_worded_as_a_deed_WHEN_the_prompt_is_written_THEN_the_deed_is_only_pictured_from_where_the_player_stands()
      {
         ObservationFacts facts = With();
         string prompt = ObservationPrompt.System(facts);

         prompt.Should().Contain("Arwa stays where they stand and touches nothing");
         prompt.Should().Contain("is only what Arwa pictures doing, not what they do");
         prompt.Should().Contain("Never tell it as done, never say whether it would work");
         ObservationPrompt.User(facts).Should().StartWith("(Arwa only looks, from where they stand)");
      }

      // STAKE: Gabriel 07/12/2026 wanted the deed told as the player's intention, pictured ("une projection de son intention").
      // Measured that day, pictured deeds made the narrator invent a door the scene did not hold ("the door at your back is
      // closed") and decide whether the lord was watching. The player would then act in the conversation on a lord "not
      // looking" that the character, played by another call, never heard of, and on an exit that does not exist.
      [Test]
      public void GIVEN_a_pictured_deed_WHEN_the_prompt_is_written_THEN_nothing_unlisted_is_seen_and_nobody_s_gaze_is_decided()
      {
         string prompt = ObservationPrompt.System(With());

         prompt.Should().Contain("Something the line names that is not listed below is not seen from here");
         prompt.Should().Contain("Where anyone is looking is not given: never say whether they watch Arwa or the thing pictured");
      }
   }
}
