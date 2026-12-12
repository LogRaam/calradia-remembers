// Code written by Gabriel Mailhot, 12/12/2026.
// Which letters of an exchange a writer sees before writing the next, and how they read. Dutch [CHIM] (Discord,
// 10/12/2026): letters came "mixed up", one answering the latest letter and the next something from long before, and
// "NPCs should, when writing a letter, reference the last letter". The lines feed LetterPromptBuilder.WithCorrespondence,
// right under the letter's instruction. Wrong here, a writer is shown a letter they could not have read yet (one sent after
// their envelope was sealed), reads the letter they answer twice, or is buried under a year of letters on a small model.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Letters;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class LetterCorrespondencePolicyTests
    {
        // STAKE: an envelope is written when opened, from what its sender knew the day it was sent; a player letter sent
        // after that day had not reached them and must not be answered in it.
        [Test]
        public void GIVEN_a_letter_dated_after_what_the_writer_knew_WHEN_the_letters_are_picked_THEN_it_is_left_out()
        {
            var f = new LetterCorrespondenceFacts {Thread = Thread(Mine(10, "First."), Theirs(20, "Later.")), KnownThroughDay = 15};

            LetterCorrespondencePolicy.Pick(f).Should().ContainSingle().Which.Body.Should().Be("First.");
        }

        // STAKE: the "mixed up" letters. A player letter sent on day 8 that arrives on day 12 had not reached a writer who
        // sealed an envelope on day 10; answered in it, the real answer would come after.
        [Test]
        public void GIVEN_a_player_letter_still_on_the_road_WHEN_the_writer_sealed_THEN_it_had_not_reached_them()
        {
            var onTheRoad = new PlayerLetter {Content = "On the road.", SentOnDay = 8, DeliveryDay = 12, IsDelivered = true};
            var arrived = new PlayerLetter {Content = "Arrived.", SentOnDay = 3, DeliveryDay = 6, IsDelivered = true};

            LetterCorrespondencePolicy.ArrivedBy(new[] {onTheRoad, arrived}, 10).Should().Equal(arrived);
        }

        // STAKE: the letter being answered is already quoted in the instruction; shown again it would be read twice.
        [Test]
        public void GIVEN_the_letter_being_answered_WHEN_the_letters_are_picked_THEN_it_is_not_shown_again()
        {
            var f = new LetterCorrespondenceFacts {Thread = Thread(Mine(10, "My letter."), Theirs(12, "Your  answer.\n")), KnownThroughDay = 30, Answering = "Your answer."};

            LetterCorrespondencePolicy.Pick(f).Should().ContainSingle().Which.Body.Should().Be("My letter.");
        }

        // STAKE: Dutch's "reference the last letter": the newest are the ones kept, still oldest first so the exchange reads in order.
        [Test]
        public void GIVEN_a_long_exchange_WHEN_the_letters_are_picked_THEN_the_newest_are_kept_in_order()
        {
            var f = new LetterCorrespondenceFacts {Thread = Thread(Mine(1, "a"), Theirs(2, "b"), Mine(3, "c"), Theirs(4, "d"), Mine(5, "e"), Theirs(6, "f")), KnownThroughDay = 10};

            LetterCorrespondencePolicy.Pick(f).Select(e => e.Body).Should().Equal("c", "d", "e", "f");
        }

        // STAKE: a small model (Vexilary's 16,000-token window) gets the last exchange only, not four letters.
        [Test]
        public void GIVEN_a_compact_prompt_WHEN_the_letters_are_picked_THEN_only_the_last_two_are_kept()
        {
            var f = new LetterCorrespondenceFacts {Thread = Thread(Mine(1, "a"), Theirs(2, "b"), Mine(3, "c")), KnownThroughDay = 10, Compact = true};

            LetterCorrespondencePolicy.Pick(f).Select(e => e.Body).Should().Equal("b", "c");
        }

        // STAKE: the writer must know which letter was theirs and which the player's, and when, or the exchange reads as one voice.
        [Test]
        public void GIVEN_an_exchange_WHEN_it_is_worded_THEN_each_letter_says_who_wrote_it_and_when()
        {
            var f = new LetterCorrespondenceFacts {Thread = Thread(Mine(85, "I miss you."), Theirs(90, "Soon.")), KnownThroughDay = 100};

            // Dated as the letter's own date line is (CURRENT WORLD STATE), so the two never disagree.
            LetterCorrespondencePolicy.Lines(f, "Aldric").Should().Be(
                $"- {ChronicleCalendar.GameDateOf(85)}, you wrote: \"I miss you.\"{System.Environment.NewLine}- {ChronicleCalendar.GameDateOf(90)}, Aldric wrote: \"Soon.\"");
        }

        // STAKE: a first letter has no exchange to show, and the instruction must stay as it was.
        [Test]
        public void GIVEN_no_letter_the_writer_knew_WHEN_it_is_worded_THEN_there_is_nothing()
        {
            LetterCorrespondencePolicy.Lines(new LetterCorrespondenceFacts {Thread = Thread(Theirs(20, "Later.")), KnownThroughDay = 5}, "Aldric").Should().BeNull();
            LetterCorrespondencePolicy.Lines(new LetterCorrespondenceFacts(), "Aldric").Should().BeNull();
        }

        // STAKE: a long letter is cut at a word, marked as cut, so the prompt is bounded and the writer never quotes half a word.
        [Test]
        public void GIVEN_a_long_letter_WHEN_it_is_quoted_THEN_it_is_cut_at_a_word_and_marked()
        {
            LetterCorrespondencePolicy.Excerpt("one two three four", 10).Should().Be("one two...");
            LetterCorrespondencePolicy.Excerpt("short", 10).Should().Be("short");
        }

        #region helpers

        private static LetterThreadEntry Mine(int day, string body) => new(LetterDirection.Incoming, day, "", body);

        private static LetterThreadEntry Theirs(int day, string body) => new(LetterDirection.Outgoing, day, "", body);

        private static IReadOnlyList<LetterThreadEntry> Thread(params LetterThreadEntry[] entries) => entries;

        #endregion
    }
}
