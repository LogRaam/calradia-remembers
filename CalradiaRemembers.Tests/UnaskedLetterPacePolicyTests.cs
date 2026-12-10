// Code written by Gabriel Mailhot, 10/12/2026.
// What UnaskedLetterPacePolicy decides: which of today's ready letters reach the player, so letters written of a
// character's own accord are spaced by the pace the player chose. If it is wrong, letters arrive three at a time again
// (Dutch [CHIM], Discord 10/12/2026: "you'll have a lord/lady spam 3 letters in a row"), or a letter the game holds the
// player to (a summons, a reply) is held back by a pace meant only for unasked letters.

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
   public sealed class UnaskedLetterPacePolicyTests
   {
      private static LetterCandidate C(string sender, LetterReason reason) => new LetterCandidate {SenderId = sender, Reason = reason};

      private static List<string> Senders(IEnumerable<LetterCandidate> cs) => cs.Select(c => c.SenderId).ToList();

      // STAKE: Gabriel 10/12/2026: the default must be the best balance between enriching the world and keeping the player in it.
      [Test]
      public void GIVEN_the_presets_WHEN_reading_their_spacing_THEN_balanced_is_five_days_and_no_limit_is_none()
      {
         UnaskedLetterPacePolicy.DaysBetween(UnaskedLetterPace.Rarely).Should().Be(10);
         UnaskedLetterPacePolicy.DaysBetween(UnaskedLetterPace.Balanced).Should().Be(5);
         UnaskedLetterPacePolicy.DaysBetween(UnaskedLetterPace.Often).Should().Be(2);
         UnaskedLetterPacePolicy.DaysBetween(UnaskedLetterPace.NoLimit).Should().Be(0);
      }

      // STAKE: Dutch's report: three unasked letters on one day. Only the first in the mailbox's priority goes.
      [Test]
      public void GIVEN_three_unasked_letters_ready_WHEN_their_turn_has_come_THEN_only_the_first_goes()
      {
         var ready = new[] {C("wife", LetterReason.SpouseCorrespondence), C("friend", LetterReason.TournamentVictory), C("lord", LetterReason.RealmTidings)};

         Senders(UnaskedLetterPacePolicy.Released(ready, new UnaskedLetterPaceFacts {Pace = UnaskedLetterPace.Balanced, Today = 50, LastUnaskedSentDay = 40})).Should().Equal("wife");
      }

      // STAKE: within the spacing, no unasked letter goes, so the player is not pulled out of play again so soon.
      [Test]
      public void GIVEN_an_unasked_letter_sent_two_days_ago_WHEN_balanced_THEN_none_goes_today()
      {
         var ready = new[] {C("wife", LetterReason.SpouseCorrespondence)};

         UnaskedLetterPacePolicy.Released(ready, new UnaskedLetterPaceFacts {Pace = UnaskedLetterPace.Balanced, Today = 50, LastUnaskedSentDay = 48}).Should().BeEmpty();
      }

      // STAKE: a reply to the player's letter, a war summons, a divorce demand, a blackmail: the game holds the player to
      // them or the player asked for them, so no pace ever holds them back.
      [TestCase(LetterReason.PlayerLetterReply)]
      [TestCase(LetterReason.WarSummons)]
      [TestCase(LetterReason.SpouseDivorceDemand)]
      [TestCase(LetterReason.Blackmail)]
      public void GIVEN_an_asked_letter_WHEN_the_unasked_turn_has_not_come_THEN_it_still_goes(LetterReason reason)
      {
         var ready = new[] {C("unasked", LetterReason.SpouseCorrespondence), C("asked", reason)};

         Senders(UnaskedLetterPacePolicy.Released(ready, new UnaskedLetterPaceFacts {Pace = UnaskedLetterPace.Rarely, Today = 50, LastUnaskedSentDay = 49})).Should().Equal("asked");
      }

      // STAKE: a player who wants the old flow of letters keeps it.
      [Test]
      public void GIVEN_no_limit_WHEN_three_unasked_letters_are_ready_THEN_all_go()
      {
         var ready = new[] {C("a", LetterReason.SpouseCorrespondence), C("b", LetterReason.TournamentVictory), C("c", LetterReason.RealmTidings)};

         UnaskedLetterPacePolicy.Released(ready, new UnaskedLetterPaceFacts {Pace = UnaskedLetterPace.NoLimit, Today = 50, LastUnaskedSentDay = 50}).Should().HaveCount(3);
      }

      // STAKE: a new game, or a save where nobody ever wrote unasked, gets its first letter without waiting.
      [Test]
      public void GIVEN_no_unasked_letter_ever_sent_WHEN_one_is_ready_THEN_it_goes()
      {
         UnaskedLetterPacePolicy.Released(new[] {C("a", LetterReason.RealmTidings)}, new UnaskedLetterPaceFacts {Pace = UnaskedLetterPace.Rarely, Today = 3}).Should().HaveCount(1);
      }
   }
}
