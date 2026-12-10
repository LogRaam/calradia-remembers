// Code written by Gabriel Mailhot, 10/12/2026.
// What TournamentLetterPolicy decides: which single letter a tournament draws. A win is one friend's congratulation, a
// loss is one fighter's crowing. If it is wrong, the player is flooded again (whiskeypatt, Discord 10/12/2026: "I won a
// tourney and got 3 letters congratulating me literally a second later"), or a loss draws a polite note where Gabriel
// asked for the one depreciation letter.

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
      // STAKE: Gabriel 10/12/2026: "qu'une seule lettre de felicitation par tournois gagnes". Two roads with a cap of two each
      // let three or four letters reach the player for one win.
      [Test]
      public void GIVEN_the_policy_WHEN_reading_the_cap_THEN_a_tournament_draws_one_letter()
      {
         TournamentLetterPolicy.LettersPerTournament.Should().Be(1);
      }

      // STAKE: on a win the friends' congratulation is the one letter; a fighter's own note would make a second.
      [TestCase(TournamentMemoryTone.Gracious)]
      [TestCase(TournamentMemoryTone.Brag)]
      public void GIVEN_the_player_won_WHEN_a_fighter_would_write_THEN_they_do_not(TournamentMemoryTone tone)
      {
         TournamentLetterPolicy.FighterMayWrite(true, tone).Should().BeFalse();
      }

      // STAKE: Gabriel 10/12/2026: "qu'une seule lettre de depreciation par tournois perdu". A loss draws crowing, not a polite note.
      [Test]
      public void GIVEN_the_player_lost_WHEN_a_braggart_would_write_THEN_they_may()
      {
         TournamentLetterPolicy.FighterMayWrite(false, TournamentMemoryTone.Brag).Should().BeTrue();
      }

      // STAKE: a gracious or measured fighter of a lost tournament no longer writes; in person and the rivalry still carry it.
      [TestCase(TournamentMemoryTone.Gracious)]
      [TestCase(TournamentMemoryTone.Respect)]
      [TestCase(TournamentMemoryTone.Sore)]
      public void GIVEN_the_player_lost_WHEN_a_fighter_is_not_a_braggart_THEN_they_do_not_write(TournamentMemoryTone tone)
      {
         TournamentLetterPolicy.FighterMayWrite(false, tone).Should().BeFalse();
      }

      // STAKE: the one who knocked the player out has the most to crow about, more than a champion who never met them.
      [Test]
      public void GIVEN_the_eliminator_and_a_champion_who_never_fought_the_player_WHEN_picking_THEN_the_eliminator_writes()
      {
         TournamentLetterPolicy.PickCrowingFighter(new[] {
            new TournamentFighterWriter {HeroId = "champion", EliminatedThePlayer = false, Round = 0},
            new TournamentFighterWriter {HeroId = "eliminator", EliminatedThePlayer = true, Round = 3}
         }).Should().Be("eliminator");
      }

      // STAKE: the choice must not depend on the order heroes were read, or the same tourney could draw different letters.
      [Test]
      public void GIVEN_two_braggarts_who_beat_the_player_WHEN_picking_THEN_the_later_round_writes()
      {
         TournamentLetterPolicy.PickCrowingFighter(new[] {
            new TournamentFighterWriter {HeroId = "a", EliminatedThePlayer = true, Round = 1},
            new TournamentFighterWriter {HeroId = "b", EliminatedThePlayer = true, Round = 4}
         }).Should().Be("b");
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
         TournamentLetterPolicy.PickCrowingFighter(new TournamentFighterWriter[0]).Should().BeNull();
         TournamentLetterPolicy.PickCongratulatingFriend(null).Should().BeNull();
      }
   }
}
