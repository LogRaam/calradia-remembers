// Code written by Gabriel Mailhot, 10/11/2026.
// CharacterVoicePolicy draws, from a hero's id, station, age and traits, how that character speaks: one habit of speech,
// how freely they curse, how their piety shows. Gabriel (10/11/2026) asked for a voice per character after reading AI
// Influence 7.0.0; kurushimi00 (Nexus, 01/11/2026) heard characters recite alike. If this is wrong, a character's habit
// changes between two conversations (nothing is saved, so the draw IS the memory), a preacher swears like a mercenary,
// or every character of a station sounds the same again. Thoragoros1 (Nexus, 05/12/2026) heard the habits as tics
// ("so repetitious and artificial sounding") and asked to turn them off: if this is wrong, the switch does nothing, or a
// habit hands the model a phrase to say again and again.

#region

using System.Linq;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Character;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class CharacterVoicePolicyTests
   {
      private static CharacterVoiceFacts Facts(string id, string station = "lord", int age = 35, RomanticTraits traits = null)
         => new() {HeroId = id, Station = station, Age = age, Traits = traits ?? new RomanticTraits()};

      // STAKE: nothing is saved, so a lord who answered with questions yesterday must still do so after a reload.
      [Test]
      public void GIVEN_the_same_hero_WHEN_the_voice_is_drawn_twice_THEN_it_is_the_same_voice()
      {
         CharacterVoice first = CharacterVoicePolicy.Draw(Facts("lord_1_1"));
         CharacterVoice second = CharacterVoicePolicy.Draw(Facts("lord_1_1"));

         second.Habit.Should().Be(first.Habit);
         second.Coarseness.Should().Be(first.Coarseness);
         second.Piety.Should().Be(first.Piety);
      }

      // STAKE: a lord who grows more honourable keeps the way he talks; only how he curses may soften.
      [Test]
      public void GIVEN_a_hero_whose_traits_move_WHEN_the_voice_is_drawn_THEN_the_habit_stays()
      {
         CharacterVoice before = CharacterVoicePolicy.Draw(Facts("lord_4_2", traits: new RomanticTraits {Honor = -1}));
         CharacterVoice after = CharacterVoicePolicy.Draw(Facts("lord_4_2", traits: new RomanticTraits {Honor = 2, Mercy = 1}));

         after.Habit.Should().Be(before.Habit);
      }

      // STAKE: the whole point: a hall of lords must not all speak with one habit.
      [Test]
      public void GIVEN_many_lords_WHEN_their_voices_are_drawn_THEN_they_do_not_share_one_habit()
      {
         int distinct = Enumerable.Range(0, 40).Select(i => CharacterVoicePolicy.Draw(Facts($"lord_{i}_1")).Habit).Distinct().Count();

         distinct.Should().BeGreaterThan(15);
      }

      // STAKE: a merchant talking of his house and forebears, or a gang leader haggling like a guildsman, breaks the station.
      [Test]
      public void GIVEN_a_station_WHEN_its_habits_are_listed_THEN_habits_of_other_stations_are_not_among_them()
      {
         CharacterVoicePolicy.HabitsFor("merchant", 35).Should().NotContain(h => h.Contains("forebears"));
         CharacterVoicePolicy.HabitsFor("lord", 35).Should().Contain(h => h.Contains("forebears"));
         CharacterVoicePolicy.HabitsFor("lord", 35).Should().NotContain(h => h.Contains("haggle"));
      }

      // STAKE: a girl of twenty calling a grown lord "child" is absurd; an old man doing it is a character.
      [Test]
      public void GIVEN_a_young_or_an_old_character_WHEN_habits_are_listed_THEN_the_elder_habits_belong_to_the_old()
      {
         CharacterVoicePolicy.HabitsFor("lord", 20).Should().NotContain(h => h.Contains("child, lad"));
         CharacterVoicePolicy.HabitsFor("lord", 60).Should().Contain(h => h.Contains("child, lad"));
         CharacterVoicePolicy.HabitsFor("lord", 60).Should().NotContain(h => h.Contains("older and harder than you are"));
      }

      // THE AUDIT (VonLemberg, 15/11/2026): "This could cause a previously stable speaking style to change abruptly on a
      // birthday." A character who speaks with a lifelong habit keeps it across 25 and across 50; only a habit of youth
      // or of old age comes and goes with the age.
      [Test]
      public void GIVEN_a_character_with_a_lifelong_habit_WHEN_they_turn_25_or_50_THEN_they_speak_as_they_did()
      {
         var lifelong = CharacterVoicePolicy.HabitsFor("lord", 35);
         var changedWithoutAnAgeHabit = 0;

         for (var i = 0; i < 300; i++)
         {
            string id = "lord_" + i;
            string young = CharacterVoicePolicy.Draw(Facts(id, age: 24)).Habit;
            string grown = CharacterVoicePolicy.Draw(Facts(id, age: 25)).Habit;
            string stillGrown = CharacterVoicePolicy.Draw(Facts(id, age: 49)).Habit;
            string old = CharacterVoicePolicy.Draw(Facts(id, age: 50)).Habit;

            grown.Should().Be(stillGrown);
            if (lifelong.Contains(young) && young != grown) changedWithoutAnAgeHabit++;
            if (lifelong.Contains(old) && old != grown) changedWithoutAnAgeHabit++;
         }

         changedWithoutAnAgeHabit.Should().Be(0);
      }

      // STAKE ("while preserving legitimate age-related characteristics"): some of the young and some of the old still
      // show a habit of their age, or the age habits would be dead text.
      [Test]
      public void GIVEN_many_young_and_old_characters_WHEN_voices_are_drawn_THEN_some_show_a_habit_of_their_age()
      {
         var lifelong = CharacterVoicePolicy.HabitsFor("lord", 35);

         Enumerable.Range(0, 300).Count(i => !lifelong.Contains(CharacterVoicePolicy.Draw(Facts("lord_" + i, age: 20)).Habit)).Should().BeGreaterThan(0);
         Enumerable.Range(0, 300).Count(i => !lifelong.Contains(CharacterVoicePolicy.Draw(Facts("lord_" + i, age: 60)).Habit)).Should().BeGreaterThan(0);
      }

      // THE AUDIT (VonLemberg, 15/11/2026): "Prefer speech patterns that influence how NPCs respond rather than what
      // subjects they constantly introduce." Gabriel: "reformule oui". The hunter and the man of the land keep their
      // images, and are no longer told to bring them into everything, or a lord answers every question with a horse.
      [Test]
      public void GIVEN_the_habits_of_the_hunt_and_of_the_land_WHEN_read_THEN_they_colour_an_answer_without_steering_the_talk()
      {
         string hunt = CharacterVoicePolicy.HabitsFor("lord", 35).Single(h => h.Contains("the hunt and the horse"));
         string land = CharacterVoicePolicy.HabitsFor("headman", 35).Single(h => h.Contains("seasons, seed, rain and rot"));

         foreach (string habit in new[] {hunt, land})
         {
            habit.Should().NotContain("everything");
            habit.Should().Contain("you do not turn the talk to them");
         }
      }

      // STAKE: the station pack makes a preacher deferential and holy; a cursing, faithless preacher contradicts it.
      [Test]
      public void GIVEN_a_preacher_WHEN_the_voice_is_drawn_THEN_they_never_curse_and_are_devout()
      {
         var sinner = new RomanticTraits {Honor = -2, Mercy = -2, Calculating = -2};

         CharacterVoicePolicy.CoarsenessOf("preacher", sinner, 40, 1).Should().Be(Coarseness.Never);
         CharacterVoicePolicy.PietyOf("preacher", sinner, 9).Should().Be(Piety.Devout);
      }

      // STAKE: a hot-headed, merciless gang leader who never swears reads false; an honourable lord who swears like one too.
      [Test]
      public void GIVEN_a_merciless_impulsive_gang_leader_and_an_honourable_lord_WHEN_cursing_is_judged_THEN_one_curses_often_and_the_other_never()
      {
         CharacterVoicePolicy.CoarsenessOf("gangleader", new RomanticTraits {Mercy = -1, Calculating = -1}, 35, 0).Should().Be(Coarseness.Often);
         CharacterVoicePolicy.CoarsenessOf("lord", new RomanticTraits {Honor = 1}, 35, 1).Should().Be(Coarseness.Never);
      }

      // STAKE: a child hero who curses like a soldier.
      [Test]
      public void GIVEN_a_child_WHEN_cursing_is_judged_THEN_they_never_curse()
      {
         CharacterVoicePolicy.CoarsenessOf("gangleader", new RomanticTraits {Mercy = -2, Calculating = -2}, 12, 1).Should().Be(Coarseness.Never);
      }

      // STAKE: honour and mercy make believers, dishonour and scheming make hypocrites; the same roll reads differently.
      [Test]
      public void GIVEN_one_roll_WHEN_an_honourable_or_a_scheming_character_is_judged_THEN_the_first_is_devout_and_the_second_believes_for_show()
      {
         CharacterVoicePolicy.PietyOf("lord", new RomanticTraits {Honor = 1, Mercy = 1}, 4).Should().Be(Piety.Devout);
         CharacterVoicePolicy.PietyOf("lord", new RomanticTraits(), 4).Should().Be(Piety.Ordinary);
         CharacterVoicePolicy.PietyOf("lord", new RomanticTraits {Honor = -1, Calculating = 1}, 6).Should().Be(Piety.ForShow);
      }

      // STAKE: Calradia has no named faith of its own; a voice that names a god invents one (STAY WITHIN WHAT YOU KNOW).
      [Test]
      public void GIVEN_any_voice_WHEN_rendered_at_Normal_THEN_it_names_no_god_and_holds_the_habit_to_now_and_then()
      {
         foreach (Piety piety in new[] {Piety.Devout, Piety.Ordinary, Piety.ForShow})
         {
            string text = CharacterVoicePolicy.Render(new CharacterVoice {Habit = "You speak in short sentences.", Piety = piety, Coarseness = Coarseness.Rarely},
                                                      SpeechHabitFrequency.Normal);

            text.Should().StartWith("You speak in short sentences.");
            text.Should().Contain("never in every line");
            text.Should().Contain("never in the same words twice");
            text.Should().NotContainEquivalentOf(" god");
         }
      }

      // THE REPORT (Thoragoros1, Nexus, 05/12/2026): "please, please, please, let us turn this off." Off means no habit at
      // all; how freely they curse and how their piety shows are not tics and stay.
      [Test]
      public void GIVEN_speech_habits_Off_WHEN_a_voice_is_rendered_THEN_the_habit_is_not_said_and_cursing_and_piety_stay()
      {
         string text = CharacterVoicePolicy.Render(new CharacterVoice {Habit = "You speak in short sentences.", Piety = Piety.Devout, Coarseness = Coarseness.Never},
                                                   SpeechHabitFrequency.Off);

         text.Should().NotContain("short sentences");
         text.Should().NotContain("Let it show");
         text.Should().StartWith("You never curse");
         text.Should().Contain("You are devout");
      }

      // STAKE ("the last three women I talked to" each repeated hers all conversation): by default a habit is a moment the
      // player notices once or twice, not the mark of every reply.
      [Test]
      public void GIVEN_the_default_frequency_WHEN_a_voice_is_rendered_THEN_the_habit_shows_once_or_twice_in_a_conversation()
      {
         string text = CharacterVoicePolicy.Render(new CharacterVoice {Habit = "You speak in short sentences.", Piety = Piety.Ordinary, Coarseness = Coarseness.Rarely});

         text.Should().StartWith("You speak in short sentences.");
         text.Should().Contain("once or twice in a whole conversation at most");
         text.Should().Contain("never in the same words twice");
      }

      // THE REPORT (Thoragoros1, 05/12/2026): "one liked counting things, another kept saying how her 'thoughts are running
      // ahead of me', and then the third kept saying how she had to be brief". A habit that hands the model words to say
      // (a quoted formula, a pet word, an apology, a promise) comes back verbatim; none is left in the catalogue.
      [Test]
      public void GIVEN_every_habit_of_every_station_and_age_WHEN_read_THEN_none_hands_the_model_a_phrase_to_repeat()
      {
         string[] stations = {"ruler", "lord", "noble", "companion", "wanderer", "merchant", "artisan", "headman", "ruralnotable", "gangleader", "preacher"};
         var all = stations.SelectMany(s => new[] {20, 35, 60}.SelectMany(a => CharacterVoicePolicy.HabitsFor(s, a))).Distinct().ToList();

         all.Should().NotBeEmpty();
         all.Should().NotContain(h => h.Contains("\""), "a quoted phrase is said as written, every time");
         all.Should().NotContain(h => h.Contains("count things off"));
         all.Should().NotContain(h => h.Contains("brief"));
         all.Should().NotContain(h => h.Contains("apologize"));
         all.Should().NotContain(h => h.Contains("pet word"));
      }

      // STAKE: a hero with no habit (nothing to say) must render nothing rather than a dangling rule.
      [Test]
      public void GIVEN_no_voice_WHEN_rendered_THEN_nothing_is_said()
      {
         CharacterVoicePolicy.Render(null).Should().BeNull();
      }
   }
}
