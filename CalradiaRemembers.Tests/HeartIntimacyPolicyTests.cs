// Code written by Gabriel Mailhot, 23/10/2026.
// The Heart section's intimate lines (Gabriel, 23/10/2026): at Hardcore only, the nights the player shared with a character
// show on both pages, sober, "du genre de quelque chose que le joueur aurait pu ecrire dans son journal intime". Heart is
// "une section sur l'amour et le desir": what the player took by force is told in the Misdeeds section instead
// (MisdeedsPagePolicyTests). If this is wrong, a player below Hardcore reads what they never opted into, a night is counted
// twice, or a forced scene is told as a night of love. The tastes the player learned in bed are named on the character's
// page (Gabriel, 27/10/2026: "il faudrait le nommer car le joueur pourrait ne pas s'en souvenir"); if that is wrong, the
// page spoils a taste the player never found, or forgets one they did.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Romance;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class HeartIntimacyPolicyTests
   {
      private static string When(int day) => day switch {100 => "spring 1091", 200 => "summer 1092", 300 => "autumn 1093", _ => $"day {day}"};

      // STAKE: Gabriel, 23/10/2026: "En mode Hardcore uniquement." A player on Explicit or below never opted into this.
      [TestCase(AdultContentLevel.Off)]
      [TestCase(AdultContentLevel.Mature)]
      [TestCase(AdultContentLevel.Explicit)]
      public void GIVEN_a_level_below_hardcore_WHEN_a_page_opens_THEN_no_intimate_line_shows(AdultContentLevel level)
      {
         HeartIntimacyPolicy.Shows(level).Should().BeFalse();
      }

      // STAKE: the other half of the same ruling: at Hardcore the lines show.
      [Test]
      public void GIVEN_hardcore_WHEN_a_page_opens_THEN_the_intimate_lines_show()
      {
         HeartIntimacyPolicy.Shows(AdultContentLevel.Hardcore).Should().BeTrue();
      }

      // STAKE: a single night is told as one, dated, in the page's second person.
      [Test]
      public void GIVEN_one_night_together_WHEN_her_page_opens_THEN_it_tells_that_night_and_when()
      {
         var f = new HeartNightsFacts {Name = "Ira", NightDays = new[] {100}};

         HeartIntimacyPolicy.NightsLine(f, When).Should().Be("You shared a night together in spring 1091.");
      }

      // STAKE: sober as a diary: how many, the first and the last, never the content of a night.
      [Test]
      public void GIVEN_several_nights_WHEN_her_page_opens_THEN_it_counts_them_with_the_first_and_the_last()
      {
         var f = new HeartNightsFacts {Name = "Ira", NightDays = new[] {300, 100, 200}};

         HeartIntimacyPolicy.NightsLine(f, When).Should().Be("You have shared three nights together, the first in spring 1091, the last in autumn 1093.");
      }

      // STAKE: a conversation can leave two intimate memories on one day; the page would otherwise count a night twice.
      [Test]
      public void GIVEN_two_intimate_memories_on_one_day_WHEN_counted_THEN_they_are_one_night()
      {
         var f = new HeartNightsFacts {Name = "Ira", NightDays = new[] {100, 100}};

         HeartIntimacyPolicy.NightsLine(f, When).Should().Be("You shared a night together in spring 1091.");
      }

      // STAKE: nights all in one season are not told as "the first in spring 1091, the last in spring 1091".
      [Test]
      public void GIVEN_nights_all_in_one_season_WHEN_her_page_opens_THEN_the_season_is_said_once()
      {
         var f = new HeartNightsFacts {Name = "Ira", NightDays = new[] {100, 101}};

         HeartIntimacyPolicy.NightsLine(f, d => "spring 1091").Should().Be("You have shared two nights together, in spring 1091.");
      }

      // STAKE: a character the player never lay with has no such line.
      [Test]
      public void GIVEN_no_night_WHEN_a_page_opens_THEN_there_is_no_line()
      {
         HeartIntimacyPolicy.NightsLine(new HeartNightsFacts {Name = "Ira"}, When).Should().BeNull();
         HeartIntimacyPolicy.NightsRecapLine(new HeartNightsFacts {Name = "Ira"}, When).Should().BeNull();
      }

      // STAKE: Gabriel: "Les scenes intimes consentantes apparaissent sur la page du joueur", one line per partner.
      [Test]
      public void GIVEN_nights_with_a_partner_WHEN_the_players_page_opens_THEN_a_line_names_the_partner_and_counts_them()
      {
         var one = new HeartNightsFacts {Name = "Ira", NightDays = new[] {100}};
         var many = new HeartNightsFacts {Name = "Ajin the Hawk", NightDays = new[] {100, 200}};

         HeartIntimacyPolicy.NightsRecapLine(one, When).Should().Be("A night with Ira, in spring 1091.");
         HeartIntimacyPolicy.NightsRecapLine(many, When).Should().Be("Two nights with Ajin the Hawk, the first in spring 1091, the last in summer 1092.");
      }

      // STAKE: Gabriel: "il faudrait le nommer car le joueur pourrait ne pas s'en souvenir": what was learned is named.
      [Test]
      public void GIVEN_tastes_the_player_has_learned_WHEN_her_page_opens_THEN_they_are_named()
      {
         var f = new HeartTastesFacts {
            IsFemale = true, Loved = new[] {IntimateAct.OnTop, IntimateAct.OralReceiving}, Disliked = new[] {IntimateAct.RoughHandling},
            Known = new[] {IntimateAct.RoughHandling, IntimateAct.OnTop, IntimateAct.OralReceiving}
         };

         HeartIntimacyPolicy.TastesLine(f).Should().Be("In bed she loves your mouth on her and being on top, and does not like being handled roughly.");
      }

      // STAKE: Gabriel (27/10/2026): "une chose qu'elle aime moins": the three tastes read in one sentence, the warmest first.
      [Test]
      public void GIVEN_all_three_tastes_learned_WHEN_her_page_opens_THEN_they_read_warmest_first()
      {
         var f = new HeartTastesFacts {
            IsFemale = true, Loved = new[] {IntimateAct.OnTop}, LessFond = new[] {IntimateAct.DirtyTalk}, Disliked = new[] {IntimateAct.RoughHandling},
            Known = new[] {IntimateAct.RoughHandling, IntimateAct.DirtyTalk, IntimateAct.OnTop}
         };

         HeartIntimacyPolicy.TastesLine(f).Should().Be("In bed she loves being on top, is less fond of crude words, and does not like being handled roughly.");
      }

      // STAKE: the page never spoils a taste the player has not found in the roleplay.
      [Test]
      public void GIVEN_a_taste_not_yet_learned_WHEN_his_page_opens_THEN_it_is_not_named()
      {
         var f = new HeartTastesFacts {
            IsFemale = false, Loved = new[] {IntimateAct.Kissing}, Disliked = new[] {IntimateAct.AnalReceiving}, Known = new[] {IntimateAct.AnalReceiving}
         };

         HeartIntimacyPolicy.TastesLine(f).Should().Be("In bed he does not like being taken anally.");
         HeartIntimacyPolicy.TastesLine(new HeartTastesFacts {Loved = new[] {IntimateAct.Kissing}}).Should().BeNull();
      }

      // STAKE: a gesture appended to the list without its words would read "In bed she loves something" on her page, and
      // the player would learn nothing.
      [Test]
      public void GIVEN_every_gesture_WHEN_learned_THEN_her_page_names_it_in_words()
      {
         foreach (IntimateAct act in IntimateActPolicy.All)
         {
            string line = HeartIntimacyPolicy.TastesLine(new HeartTastesFacts {IsFemale = true, Loved = new[] {act}, Known = new[] {act}});
            line.Should().NotBeNull().And.NotContain("something", act.ToString());
         }
      }

      // STAKE: three tastes read as a list, and a man's page speaks of him.
      [Test]
      public void GIVEN_three_loved_tastes_WHEN_his_page_opens_THEN_they_read_as_a_list()
      {
         var acts = new[] {IntimateAct.Kissing, IntimateAct.OralGiving, IntimateAct.HandsAndFingers};
         var f = new HeartTastesFacts {IsFemale = false, Loved = acts, Known = acts};

         HeartIntimacyPolicy.TastesLine(f).Should().Be("In bed he loves long, deep kisses, taking you in his mouth and your hands and fingers on him.");
      }

      // STAKE: a forced captive scene must never be counted as a night of love: the romantic memory such a scene would leave
      // is dropped before it is written (CoerciveSceneEventPolicy), so the nights line only ever reads consensual nights.
      [Test]
      public void GIVEN_a_forced_captive_scene_WHEN_the_model_tags_it_intimacy_THEN_no_night_is_written()
      {
         CoerciveSceneEventPolicy.ShouldDropRomanticEvent(NotableEventType.Intimacy, true).Should().BeTrue();
         CoerciveSceneEventPolicy.ShouldDropRomanticEvent(NotableEventType.Intimacy, false).Should().BeFalse();
      }

      // STAKE: the encyclopedia translates the nights lines by this key (how many, the first and the last day), never by the
      // English. A night held twice in one day is one, and no night is no key at all.
      [Test]
      public void GIVEN_nights_on_several_days_WHEN_keyed_THEN_the_key_counts_them_once_with_the_first_and_the_last_day()
      {
         HeartNights n = HeartIntimacyPolicy.Nights(new HeartNightsFacts {Name = "Ylva", NightDays = new[] {300, 100, 100, 200}});

         n.Count.Should().Be(3);
         n.FirstDay.Should().Be(100);
         n.LastDay.Should().Be(300);
         n.Name.Should().Be("Ylva");
         HeartIntimacyPolicy.NightsWords(n, When).Should().Be("You have shared three nights together, the first in spring 1091, the last in autumn 1093.");
         HeartIntimacyPolicy.Nights(new HeartNightsFacts {NightDays = new int[0]}).Should().BeNull();
         HeartIntimacyPolicy.Nights(null).Should().BeNull();
      }

      // STAKE: the count is a word up to twelve and digits after; the edge words the same threshold, and a recap opens with a capital.
      [TestCase(12, "twelve nights with Ylva")]
      [TestCase(13, "13 nights with Ylva")]
      public void GIVEN_many_nights_WHEN_the_recap_is_keyed_THEN_the_count_is_a_word_up_to_twelve(int count, string start)
      {
         HeartNights n = HeartIntimacyPolicy.Nights(new HeartNightsFacts {Name = "Ylva", NightDays = Enumerable.Range(100, count).ToList()});

         HeartIntimacyPolicy.NightsRecapWords(n, _ => "spring 1091").Should().StartWith(char.ToUpperInvariant(start[0]) + start.Substring(1));
         HeartIntimacyPolicy.LargestCountWord.Should().Be(12);
      }

      // STAKE: the encyclopedia translates the tastes line by this key, never by the English: the clauses in the order the line
      // tells them (loves, less fond, dislikes), a gesture told once, and only what the player learned.
      [Test]
      public void GIVEN_tastes_in_the_three_lists_WHEN_keyed_THEN_the_clauses_follow_the_line_order_with_each_gesture_once()
      {
         var f = new HeartTastesFacts {
            IsFemale = true, Loved = new[] {IntimateAct.OnTop, IntimateAct.Kissing}, LessFond = new[] {IntimateAct.DirtyTalk, IntimateAct.Kissing},
            Disliked = new[] {IntimateAct.RoughHandling, IntimateAct.Massage}, Known = new[] {IntimateAct.OnTop, IntimateAct.Kissing, IntimateAct.DirtyTalk, IntimateAct.RoughHandling}
         };

         HeartTastes t = HeartIntimacyPolicy.Tastes(f);

         t.Female.Should().BeTrue();
         t.Clauses.Select(c => c.Kind).Should().Equal(HeartTasteKind.Loves, HeartTasteKind.LessFond, HeartTasteKind.Dislikes);
         t.Clauses[0].Acts.Should().Equal(IntimateAct.Kissing, IntimateAct.OnTop);
         t.Clauses[1].Acts.Should().Equal(IntimateAct.DirtyTalk);
         t.Clauses[2].Acts.Should().Equal(IntimateAct.RoughHandling);
         HeartIntimacyPolicy.TastesLine(f).Should().Be("In bed she loves long, deep kisses and being on top, is less fond of crude words, and does not like being handled roughly.");
         HeartIntimacyPolicy.Tastes(new HeartTastesFacts {Loved = new[] {IntimateAct.Kissing}}).Should().BeNull();
      }
   }
}
