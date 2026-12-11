// Code written by Gabriel Mailhot, 10/12/2026.
// What TournamentAdmirerPolicy decides: whether a won tournament draws an admirer's letter, who writes it, how far it may
// go, and when the thread becomes a romance (Gabriel 10/12/2026: "une lettre d'un ou d'une admiratrice qui pourrait etre
// seduite par le succes et la visibilite du joueur"; "oui un joueur marie si Temptation. Si adulte desactive, une lettre de
// felicitation est acceptable [...] Oui une romance mais seulement si il y a un fil de conversation avec disons 3 repliques
// du joueur"). If it is wrong, a married player is courted with Temptation off, a chaste game gets a proposition, a
// kinsman or a spouse writes as an admirer, or a single polite answer starts a romance.

#region

using System.Collections.Generic;
using CalradiaRemembers.Logic.Tournaments;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class TournamentAdmirerPolicyTests
   {
      private static AdmirerCandidate Free(string id, int attraction = 0)
         => new AdmirerCandidate {HeroId = id, IsAdult = true, CouldBeDrawnToThePlayer = true, Status = RomanticStatus.None, AttractionToPlayer = attraction};

      // STAKE: Gabriel: "potentiellement deux": an admirer is a chance, not every win, and an unknown wins it less often.
      [Test]
      public void GIVEN_an_unknown_player_WHEN_the_chance_is_read_THEN_it_is_the_base()
      {
         TournamentAdmirerPolicy.ChancePercent(new AdmirerChanceFacts {ArenaRank = 0, PlayerClanTier = 1}).Should().Be(TournamentAdmirerPolicy.BaseChancePercent);
      }

      // STAKE: "seduite par le succes et la visibilite du joueur": a famous champion draws admirers more often, never always.
      [Test]
      public void GIVEN_the_arena_s_first_of_a_great_house_WHEN_the_chance_is_read_THEN_it_is_capped()
      {
         TournamentAdmirerPolicy.ChancePercent(new AdmirerChanceFacts {ArenaRank = 1, PlayerClanTier = 6}).Should().Be(TournamentAdmirerPolicy.MaxChancePercent);
         TournamentAdmirerPolicy.ChancePercent(new AdmirerChanceFacts {ArenaRank = 5, PlayerClanTier = 1})
            .Should().Be(TournamentAdmirerPolicy.BaseChancePercent + TournamentAdmirerPolicy.RankedBonusPercent);
      }

      // STAKE: the admirer is taken by a WIN; a loss draws none.
      [Test]
      public void GIVEN_a_loss_WHEN_asked_THEN_no_admirer_writes()
      {
         TournamentAdmirerPolicy.MayAnyoneWrite(new AdmirerOccasionFacts {PlayerWonTournament = false}).Should().BeFalse();
      }

      // STAKE: Gabriel: "oui un joueur marie si Temptation". A married player is never courted with Temptation off.
      [TestCase(false, true)]
      [TestCase(true, false)]
      public void GIVEN_a_married_player_WHEN_temptation_or_adult_is_off_THEN_no_admirer_writes(bool temptation, bool adult)
      {
         TournamentAdmirerPolicy.MayAnyoneWrite(new AdmirerOccasionFacts {PlayerWonTournament = true, PlayerIsMarried = true, TemptationOn = temptation, AdultContentOn = adult})
            .Should().BeFalse();
      }

      // STAKE: with Temptation on, the married player's win may draw an admirer like anyone's.
      [Test]
      public void GIVEN_a_married_player_with_temptation_WHEN_they_win_THEN_an_admirer_may_write()
      {
         TournamentAdmirerPolicy.MayAnyoneWrite(new AdmirerOccasionFacts {PlayerWonTournament = true, PlayerIsMarried = true, TemptationOn = true, AdultContentOn = true})
            .Should().BeTrue();
      }

      // STAKE: Gabriel: "Si adulte desactive, une lettre de felicitation est acceptable". An unwed player's win may draw one even then.
      [Test]
      public void GIVEN_an_unwed_player_with_adult_off_WHEN_they_win_THEN_an_admirer_may_write()
      {
         TournamentAdmirerPolicy.MayAnyoneWrite(new AdmirerOccasionFacts {PlayerWonTournament = true}).Should().BeTrue();
      }

      // STAKE: the one most drawn to the player writes; the same spectators always give the same admirer.
      [Test]
      public void GIVEN_spectators_WHEN_picking_THEN_the_most_drawn_writes()
      {
         TournamentAdmirerPolicy.PickAdmirer(new[] {Free("cool", 5), Free("taken", 40)}).Should().Be("taken");
      }

      // STAKE: a kinsman, a married lord, a child, one of the wrong inclination, a lover already, the rival, or one Temptation
      // restrains from a married player is no admirer.
      [Test]
      public void GIVEN_spectators_who_may_not_admire_WHEN_picking_THEN_nobody_writes()
      {
         var barred = new List<AdmirerCandidate> {
            new AdmirerCandidate {HeroId = "kin", IsAdult = true, CouldBeDrawnToThePlayer = true, IsKin = true},
            new AdmirerCandidate {HeroId = "wed", IsAdult = true, CouldBeDrawnToThePlayer = true, IsMarried = true},
            new AdmirerCandidate {HeroId = "child", IsAdult = false, CouldBeDrawnToThePlayer = true},
            new AdmirerCandidate {HeroId = "other", IsAdult = true, CouldBeDrawnToThePlayer = false},
            new AdmirerCandidate {HeroId = "lover", IsAdult = true, CouldBeDrawnToThePlayer = true, Status = RomanticStatus.Courting},
            new AdmirerCandidate {HeroId = "rival", IsAdult = true, CouldBeDrawnToThePlayer = true, IsTheRivalWriter = true},
            new AdmirerCandidate {HeroId = "beside", IsAdult = true, CouldBeDrawnToThePlayer = true, TravelsWithThePlayer = true},
            new AdmirerCandidate {HeroId = "restrained", IsAdult = true, CouldBeDrawnToThePlayer = true, TemptationRestrains = true}
         };

         TournamentAdmirerPolicy.PickAdmirer(barred).Should().BeNull();
      }

      // STAKE: Gabriel: "Si adulte desactive, une lettre de felicitation est acceptable". Adult off keeps it chaste.
      [Test]
      public void GIVEN_adult_off_WHEN_the_context_is_written_THEN_it_is_chaste()
      {
         TournamentAdmirerPolicy.Context(new AdmirerLetterFacts {TownName = "Poros", AdultContentOn = false})
            .Should().Contain("You watched the player win the tournament at Poros.").And.Contain("chaste").And.NotContain("daring");
      }

      // STAKE: Gabriel: "Avec adulte, la lettre peut aussi faire des propositions plus osees".
      [Test]
      public void GIVEN_adult_on_and_a_married_player_WHEN_the_context_is_written_THEN_it_may_be_daring_and_knows_the_marriage()
      {
         TournamentAdmirerPolicy.Context(new AdmirerLetterFacts {TownName = "Poros", AdultContentOn = true, PlayerSpouseName = "Ira"})
            .Should().Contain("daring").And.Contain("The player is married to Ira, and you know it.");
      }

      // STAKE: the admirer's answers keep the first letter's boundary; a chaste game's second letter stays chaste.
      [Test]
      public void GIVEN_adult_off_WHEN_the_boundary_for_a_reply_is_read_THEN_it_is_chaste_and_names_the_marriage()
      {
         TournamentAdmirerPolicy.Boundary(new AdmirerLetterFacts {AdultContentOn = false, PlayerSpouseName = "Ira"})
            .Should().Contain("chaste").And.Contain("married to Ira").And.NotContain("You watched");
      }

      // STAKE: "disons 3 repliques du joueur": two answers are politeness, the third opens a courtship.
      [Test]
      public void GIVEN_the_player_s_replies_WHEN_counted_THEN_the_third_opens_a_courtship()
      {
         TournamentAdmirerPolicy.OpensRomance(2, RomanticStatus.None).Should().BeFalse();
         TournamentAdmirerPolicy.OpensRomance(3, RomanticStatus.None).Should().BeTrue();
         TournamentAdmirerPolicy.OpensRomance(3, RomanticStatus.Curious).Should().BeTrue();
      }

      // STAKE: a romance already deeper is never set back to a courtship by the admirer's thread.
      [Test]
      public void GIVEN_a_deeper_bond_WHEN_the_thread_reaches_three_THEN_nothing_is_reopened()
      {
         TournamentAdmirerPolicy.OpensRomance(3, RomanticStatus.Intimate).Should().BeFalse();
      }

      // STAKE: "ca devient une conversation standard": once open, the letters are ordinary romantic correspondence.
      [Test]
      public void GIVEN_the_thread_WHEN_the_reply_reason_is_read_THEN_it_turns_romantic_at_three()
      {
         TournamentAdmirerPolicy.ReplyReason(2).Should().Be(LetterReason.TournamentAdmirer);
         TournamentAdmirerPolicy.ReplyReason(3).Should().Be(LetterReason.RomanticCorrespondence);
      }

      // STAKE: only answered admirer letters count; an unanswered one or another subject's letter is no reply in this thread.
      [Test]
      public void GIVEN_letters_WHEN_counting_the_thread_THEN_only_answered_admirer_letters_count()
      {
         var letters = new List<PendingLetter> {
            new PendingLetter {Reason = LetterReason.TournamentAdmirer, PlayerReply = "Thank you."},
            new PendingLetter {Reason = LetterReason.TournamentAdmirer},
            new PendingLetter {Reason = LetterReason.RealmTidings, PlayerReply = "Noted."}
         };

         TournamentAdmirerPolicy.PlayerRepliesInThread(letters).Should().Be(1);
      }
   }
}
