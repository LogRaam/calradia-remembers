// Code written by Gabriel Mailhot, 29/11/2026.
// RecallWords gives the words a search for earlier words matches on (Long Memory's recall), in any language, and
// RecallQueryPolicy says what a turn with no player line searches with. Bhelogan (Discord, 29/11/2026): "In Chinese, a whole
// clause becomes one token... French gets English stemming"; "Round table turns and composed openings pass null, so Long Memory
// is skipped." If these are wrong, a player writing Chinese gets no recall at all, a French plural misses its singular, small
// talk drags an unrelated talk into the prompt, or the round table never recalls anything.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.StoryArchive;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class RecallWordsTests
   {
      private const string Her = "comp_ira";

      private static bool Share(string a, string b) => RecallWords.Keys(a).Intersect(RecallWords.Keys(b)).Any();

      private static StoryArchiveRecord Line(string episode, string text)
         => new StoryArchiveRecord {Id = System.Guid.NewGuid().ToString("N"), Kind = StoryArchiveKind.Line, EpisodeId = episode, Time = 10, Text = text, SpeakerId = Her, Audience = new List<string> {Her}};

      // STAKE (Bhelogan): a Chinese sentence has no spaces; read as one word, "the longsword" asked about never met the night
      // she promised to teach it, and Long Memory recalled nothing for a Chinese player (0 of 4 on the bench).
      [Test]
      public void GIVEN_a_chinese_question_WHEN_an_earlier_line_names_the_same_thing_THEN_they_share_a_word()
         => Share("那把长剑的事呢？", "你说过冬天之前会教我用长剑。").Should().BeTrue();

      // STAKE (bench, 29/11/2026): a bigram built on a word like "give me" is in half of all Chinese lines; with it, "will you
      // marry me" recalled "pass me the bread".
      [Test]
      public void GIVEN_a_chinese_question_WHEN_it_shares_only_the_glue_of_a_sentence_THEN_nothing_is_shared()
         => Share("你愿意嫁给我吗？", "把面包递给我。").Should().BeFalse();

      // STAKE: a French or Turkish plural finds its singular without knowing the game's language (a player may write
      // English in a French game).
      [TestCase("Où sont les chevaux ?", "Ton cheval est à l'écurie.")]
      [TestCase("Kervanlar ne oldu?", "Sargot yolunda bir kervan soyuldu.")]
      [TestCase("About what you promised me that night...", "I give you my promise.")]
      public void GIVEN_a_word_in_another_form_WHEN_compared_THEN_they_share_a_word(string question, string earlier)
         => Share(question, earlier).Should().BeTrue();

      // STAKE: French words that only hold a sentence together never make two unrelated lines look alike.
      [Test]
      public void GIVEN_french_small_talk_WHEN_compared_with_an_unrelated_line_THEN_nothing_is_shared()
         => Share("Comment vas-tu aujourd'hui ?", "Nous avons chassé les pillards jusque dans les collines.").Should().BeFalse();

      // STAKE: the recall itself, end to end: a Chinese player who picks up the thread gets the earlier words back.
      [Test]
      public void GIVEN_an_earlier_chinese_talk_WHEN_the_player_asks_about_it_THEN_the_passage_is_recalled()
      {
         var records = new List<StoryArchiveRecord> {
            Line("night", "说下去，我在听。"), Line("night", "路上走了一整天。"), Line("night", "你说过冬天之前会教我用长剑。"),
            Line("market", "拉格塔市场的马价太离谱了。"), Line("market", "粮食比去年夏天贵了一倍。")
         };

         LongMemoryRecall.Find(new LongMemoryRecallFacts {Records = records, CharacterId = Her, Query = "那把长剑的事呢？", CurrentEpisodeId = "now"})
                         .SelectMany(p => p.Lines).Should().Contain(l => l.Text.Contains("长剑"));
      }

      // STAKE (Bhelogan): a round-table turn has no player line; what was just said is what the speaker remembers earlier
      // words about, and only the last exchange, so the search is not drowned in every word of the evening.
      [Test]
      public void GIVEN_a_talk_under_way_WHEN_a_turn_has_no_player_line_THEN_the_last_three_lines_are_the_query()
         => RecallQueryPolicy.FromRecentLines(new[] {"one", "two", "", "three", "four"}).Should().Be("two\nthree\nfour");

      // STAKE: before anything is said there is nothing to search with, and nothing is recalled rather than everything.
      [Test]
      public void GIVEN_nothing_said_yet_WHEN_a_turn_has_no_player_line_THEN_there_is_no_query()
         => RecallQueryPolicy.FromRecentLines(new string[0]).Should().BeNull();
   }
}
