// Code written by Gabriel Mailhot, 10/12/2026.
// What TournamentLetterPolicy decides: who writes the one rival letter a tournament earns, won or lost, and what the
// tournament proved of how the crown was won. If it is wrong, the player is flooded again (whiskeypatt, Discord
// 10/12/2026: "I won a tourney and got 3 letters congratulating me literally a second later"), the competition Gabriel
// asked to feed goes quiet ("il faut alimenter la competition. C'est un sport de competition."), or a letter claims the
// player avoided the fighting when nothing proves it.

#region

using CalradiaRemembers.Logic.Tournaments;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class TournamentLetterPolicyTests
   {
      private static TournamentRivalCandidate Met(string id, int round, bool eliminated = false)
         => new TournamentRivalCandidate {HeroId = id, FacedThePlayer = true, Round = round, EliminatedThePlayer = eliminated};

      // STAKE: Gabriel 10/12/2026: "Donc 1 lettre et potentiellement deux": one rival letter, the admirer being the only other.
      [Test]
      public void GIVEN_the_policy_WHEN_reading_the_cap_THEN_a_tournament_draws_one_rival_letter()
      {
         TournamentLetterPolicy.RivalLettersPerTournament.Should().Be(1);
      }

      // STAKE: a rivalry already standing is the competition to feed; it writes before a stranger from this bracket.
      [Test]
      public void GIVEN_a_standing_rival_and_the_eliminator_WHEN_picking_THEN_the_standing_rival_writes()
      {
         TournamentLetterPolicy.PickRival(new[] {
            Met("eliminator", 4, eliminated: true),
            new TournamentRivalCandidate {HeroId = "rival", FacedThePlayer = true, Round = 1, RivalryFormed = true}
         }, false).Should().Be("rival");
      }

      // STAKE: the one who knocked the player out has the most to say, more than a champion who never met them.
      [Test]
      public void GIVEN_the_eliminator_and_a_champion_who_never_met_the_player_WHEN_picking_THEN_the_eliminator_writes()
      {
         TournamentLetterPolicy.PickRival(new[] {
            new TournamentRivalCandidate {HeroId = "champion", IsChampion = true},
            Met("eliminator", 3, eliminated: true)
         }, false).Should().Be("eliminator");
      }

      // STAKE: more meetings behind them make a sharper rivalry; the letter should come from that history.
      [Test]
      public void GIVEN_two_opponents_WHEN_one_has_met_the_player_more_THEN_that_one_writes()
      {
         TournamentLetterPolicy.PickRival(new[] {
            Met("new", 4),
            new TournamentRivalCandidate {HeroId = "old", FacedThePlayer = true, Round = 1, EarlierMeetings = 2}
         }, true).Should().Be("old");
      }

      // STAKE: the choice must not depend on the order heroes were read, or the same tourney could draw different letters.
      [Test]
      public void GIVEN_two_opponents_alike_WHEN_picking_THEN_the_later_round_writes()
      {
         TournamentLetterPolicy.PickRival(new[] {Met("a", 1), Met("b", 4)}, true).Should().Be("b");
      }

      // STAKE: Gabriel: "gagner sans se battre est une strategie valide". A won crown with no hero met still draws a rival.
      [Test]
      public void GIVEN_a_win_with_no_hero_met_WHEN_picking_THEN_a_hero_of_the_field_writes()
      {
         TournamentLetterPolicy.PickRival(new[] {new TournamentRivalCandidate {HeroId = "field"}}, true).Should().Be("field");
      }

      // STAKE: on a loss, a hero who never met the player and did not win has nothing to write about.
      [Test]
      public void GIVEN_a_loss_WHEN_a_hero_only_shared_the_lists_THEN_they_do_not_write()
      {
         TournamentLetterPolicy.PickRival(new[] {new TournamentRivalCandidate {HeroId = "field"}}, false).Should().BeNull();
      }

      // STAKE: a companion riding with the player talks; a letter from the next tent reads absurd.
      [Test]
      public void GIVEN_the_only_opponent_travels_with_the_player_WHEN_picking_THEN_nobody_writes()
      {
         TournamentLetterPolicy.PickRival(new[] {
            new TournamentRivalCandidate {HeroId = "companion", FacedThePlayer = true, Round = 2, TravelsWithThePlayer = true}
         }, true).Should().BeNull();
      }

      // STAKE: the friend who thinks best of the player is the one whose congratulation means the most.
      [Test]
      public void GIVEN_several_friends_WHEN_picking_the_congratulation_THEN_the_warmest_writes()
      {
         TournamentLetterPolicy.PickCongratulatingFriend(new[] {
            new TournamentFriendWriter {HeroId = "cool", Regard = 30},
            new TournamentFriendWriter {HeroId = "warm", Regard = 80}
         }).Should().Be("warm");
      }

      // STAKE: no one qualifies, no letter: never a letter from nobody.
      [Test]
      public void GIVEN_no_writer_WHEN_picking_THEN_nobody_writes()
      {
         TournamentLetterPolicy.PickRival(new TournamentRivalCandidate[0], true).Should().BeNull();
         TournamentLetterPolicy.PickCongratulatingFriend(null).Should().BeNull();
      }

      // STAKE: Gabriel: "Ca pourrait etre souligne dans la lettre". A won crown with almost no blow struck is worth remarking.
      [TestCase(0)]
      [TestCase(1)]
      public void GIVEN_a_win_with_few_knockdowns_WHEN_asked_THEN_the_letter_may_remark_on_it(int knockdowns)
      {
         TournamentLetterPolicy.WonWithoutMuchFighting(true, knockdowns).Should().BeTrue();
      }

      // STAKE: NPCs never lie: with no journal, or a crown won blow by blow, the letter claims nothing of the kind.
      [Test]
      public void GIVEN_no_journal_or_many_knockdowns_or_a_loss_WHEN_asked_THEN_nothing_is_claimed()
      {
         TournamentLetterPolicy.WonWithoutMuchFighting(true, null).Should().BeFalse();
         TournamentLetterPolicy.WonWithoutMuchFighting(true, 5).Should().BeFalse();
         TournamentLetterPolicy.WonWithoutMuchFighting(false, 0).Should().BeFalse();
      }

      // STAKE: the remark states the journal's number, never more.
      [Test]
      public void GIVEN_no_knockdown_WHEN_the_line_is_written_THEN_it_says_not_a_single_opponent()
      {
         TournamentLetterPolicy.FewKnockdownsLine(0).Should().Contain("without striking down a single opponent");
         TournamentLetterPolicy.FewKnockdownsLine(1).Should().Contain("only 1 opponent");
      }

      // STAKE: the rival recalls the earlier meetings, without counting this tournament's bout twice.
      [Test]
      public void GIVEN_a_tally_including_this_bout_WHEN_the_line_is_written_THEN_only_earlier_meetings_count()
      {
         TournamentLetterPolicy.EarlierMeetingsLine(new TournamentMeetings {PlayerWins = 2, YourWins = 1, ThisBoutPlayerWon = true, RivalryFormed = true})
            .Should().Contain("2 time(s)").And.Contain("they won 1, you won 1").And.Contain("rivals now");
      }

      // STAKE: a first meeting has no history to recall; inventing one would be a lie.
      [Test]
      public void GIVEN_this_was_their_first_meeting_WHEN_the_line_is_written_THEN_it_is_empty()
      {
         TournamentLetterPolicy.EarlierMeetingsLine(new TournamentMeetings {PlayerWins = 1, YourWins = 0, ThisBoutPlayerWon = true}).Should().BeEmpty();
      }
   }
}
