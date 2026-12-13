// Code written by Gabriel Mailhot, 12/12/2026.
// What the player may do to a character's memories from the Memories panel, and how what they write is kept. Gabriel
// (12/12/2026) made the memories the player's only road into a character's read of the relationship: the read is never
// edited, the memories are. If this is wrong, the player either cannot shape what a character remembers, or breaks what
// the game reads from memories (forgetting a first meeting makes a known character a stranger), or rewrites another mod's
// memory so that mod can never take it back, or loses months later a memory they wrote because compression folded it.

#region

using CalradiaRemembers.Logic.Chat;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class MemoryEditPolicyTests
   {
      private static MemoryEditFacts Memory(NotableEventType kind = NotableEventType.Other, bool fromAnotherMod = false)
         => new() {IsAMemory = true, Kind = kind, FromAnotherMod = fromAnotherMod};

      // STAKE: Gabriel's ruling. The player shapes the relationship through the memories, so an ordinary memory can be
      // rewritten and forgotten.
      [Test]
      public void GIVEN_an_ordinary_memory_WHEN_the_player_selects_it_THEN_they_may_rewrite_it_and_forget_it()
      {
         MemoryEditPolicy.MayRewrite(Memory()).Should().BeTrue();
         MemoryEditPolicy.MayForget(Memory()).Should().BeTrue();
      }

      // STAKE: the game reads a first meeting (have we met), a captivity and a farewell; forgetting a first meeting would make
      // a known character greet the player as a stranger. Their words may still be the player's.
      [TestCase(NotableEventType.FirstMeeting)]
      [TestCase(NotableEventType.Captivity)]
      [TestCase(NotableEventType.Farewell)]
      public void GIVEN_a_memory_the_game_reads_WHEN_the_player_selects_it_THEN_it_may_be_rewritten_but_never_forgotten(NotableEventType kind)
      {
         MemoryEditPolicy.MayRewrite(Memory(kind)).Should().BeTrue();
         MemoryEditPolicy.MayForget(Memory(kind)).Should().BeFalse();
      }

      // STAKE: another mod takes its memory back by its exact words (CrNpcMemory.RemoveMemory); rewritten, it would stay for
      // good. Forgetting it is still the player's right.
      [Test]
      public void GIVEN_a_memory_another_mod_wrote_WHEN_the_player_selects_it_THEN_it_may_be_forgotten_but_never_rewritten()
      {
         MemoryEditPolicy.MayRewrite(Memory(fromAnotherMod: true)).Should().BeFalse();
         MemoryEditPolicy.MayForget(Memory(fromAnotherMod: true)).Should().BeTrue();
      }

      // STAKE: the "no memories yet" line, or nothing selected, offers no button that would act on nothing.
      [Test]
      public void GIVEN_no_memory_selected_WHEN_the_panel_asks_THEN_nothing_is_offered()
      {
         var none = new MemoryEditFacts {IsAMemory = false};
         MemoryEditPolicy.MayRewrite(none).Should().BeFalse();
         MemoryEditPolicy.MayForget(none).Should().BeFalse();
         MemoryEditPolicy.MayRewrite(null).Should().BeFalse();
         MemoryEditPolicy.MayForget(null).Should().BeFalse();
      }

      // STAKE: a rewritten memory must stay the same memory (its picture, its kind, its date, its id) and become the player's
      // own, which compression never folds away (Icezera, 15/11/2026: memories added by hand were gone days later).
      [Test]
      public void GIVEN_a_memory_with_a_picture_WHEN_the_player_rewrites_it_THEN_only_its_words_change_and_it_becomes_theirs()
      {
         var memory = new NotableEvent(40, NotableEventType.Intimacy, "We spoke of the harvest.") {Id = "m1", ImageFile = "m1.png"};

         NotableEvent rewritten = MemoryEditPolicy.Rewritten(memory, "We spoke of the harvest, and of her brother.");

         rewritten.summary.Should().Be("We spoke of the harvest, and of her brother.");
         rewritten.Id.Should().Be("m1");
         rewritten.ImageFile.Should().Be("m1.png");
         rewritten.type.Should().Be(NotableEventType.Intimacy);
         rewritten.gameDay.Should().Be(40);
         rewritten.IsPlayerWritten.Should().BeTrue();
      }

      // STAKE: an old memory with no id would be written back with its old words by a compression pass already running.
      [Test]
      public void GIVEN_an_old_memory_with_no_id_WHEN_the_player_rewrites_it_THEN_it_gets_one()
      {
         MemoryEditPolicy.Rewritten(new NotableEvent(5, NotableEventType.Other, "Old words."), "New words.").Id.Should().NotBeNullOrEmpty();
      }

      // STAKE: a memory the player adds is theirs from the start, so compression keeps it, on the day they chose.
      [Test]
      public void GIVEN_words_and_a_day_WHEN_the_player_adds_a_memory_THEN_it_is_a_plain_memory_of_theirs_on_that_day()
      {
         NotableEvent added = MemoryEditPolicy.Added(70, "We met as children in Pravend.");

         added.gameDay.Should().Be(70);
         added.type.Should().Be(NotableEventType.Other);
         added.IsPlayerWritten.Should().BeTrue();
         added.Id.Should().NotBeNullOrEmpty();
      }

      // STAKE: rewriting one of CR's own long memories must not cut it (the 300-character cap of fed world events was too
      // short), and empty words are no memory at all.
      [Test]
      public void GIVEN_what_the_player_typed_WHEN_it_is_kept_THEN_it_is_trimmed_bounded_and_never_empty()
      {
         MemoryEditPolicy.CleanWords("  We rode north.  ").Should().Be("We rode north.");
         MemoryEditPolicy.CleanWords(new string('a', 400)).Should().HaveLength(400);
         MemoryEditPolicy.CleanWords(new string('a', MemoryEditPolicy.MaxChars + 50)).Should().HaveLength(MemoryEditPolicy.MaxChars);
         MemoryEditPolicy.CleanWords("   ").Should().BeNull();
      }

      // STAKE: "how many days ago" accepts what a player types and refuses what would date a memory in the future or nowhere.
      [Test]
      public void GIVEN_days_ago_as_typed_WHEN_read_THEN_a_whole_number_in_range_is_taken_and_anything_else_refused()
      {
         MemoryEditPolicy.ReadDaysAgo(" 30 ").Should().Be(30);
         MemoryEditPolicy.ReadDaysAgo("0").Should().Be(0);
         MemoryEditPolicy.ReadDaysAgo("-3").Should().BeNull();
         MemoryEditPolicy.ReadDaysAgo("a month").Should().BeNull();
         MemoryEditPolicy.ReadDaysAgo((MemoryEditPolicy.MaxDaysAgo + 1).ToString()).Should().BeNull();
      }

      // STAKE: a memory dated further back than the campaign began still lands on a real day.
      [Test]
      public void GIVEN_more_days_ago_than_the_campaign_has_WHEN_dated_THEN_it_lands_on_day_one()
      {
         MemoryEditPolicy.DayOf(today: 20, daysAgo: 30).Should().Be(1);
         MemoryEditPolicy.DayOf(today: 100, daysAgo: 30).Should().Be(70);
      }

      // STAKE: Gabriel (13/12/2026): the older days, rewritten, become a memory of the player's own "date du jour le plus
      // ancien": they come before every memory still listed, so they must not land after any of them.
      [Test]
      public void GIVEN_memories_on_several_days_WHEN_the_older_days_are_kept_THEN_they_take_the_oldest_day_remembered()
      {
         MemoryEditPolicy.OlderDaysDay(new[] {40, 12, 95}, today: 120).Should().Be(12);
      }

      // STAKE: a character may remember nothing but the older days (every memory condensed away); the player's words still
      // land on a real day.
      [Test]
      public void GIVEN_no_memory_left_but_the_older_days_WHEN_kept_THEN_they_take_today()
      {
         MemoryEditPolicy.OlderDaysDay(new int[0], today: 120).Should().Be(120);
         MemoryEditPolicy.OlderDaysDay(null, today: 0).Should().Be(1);
      }

      // STAKE: the older days have no memory behind them, yet the panel must offer both buttons for them: they are the one
      // thing the character recalls that the player could not reach before (Gabriel, 13/12/2026).
      [Test]
      public void GIVEN_the_older_days_selected_WHEN_asked_THEN_they_may_be_rewritten_and_forgotten()
      {
         var olderDays = new MemoryEditFacts {IsAMemory = true, Kind = NotableEventType.Other};

         MemoryEditPolicy.MayRewrite(olderDays).Should().BeTrue();
         MemoryEditPolicy.MayForget(olderDays).Should().BeTrue();
      }
   }
}
