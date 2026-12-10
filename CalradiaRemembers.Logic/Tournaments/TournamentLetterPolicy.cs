// Code written by Gabriel Mailhot, 10/12/2026.
// whiskeypatt (Discord, 10/12/2026): "I won a tourney and got 3 letters congratulating me literally a second later."
// Two roads each queued up to two letters for the same tournament: the friends' congratulations
// (LetterTriggerEvaluator, TournamentVictory) and the fighters' own notes (TournamentMemoryFeeder, TournamentResult).
// Gabriel 10/12/2026: "il devrait y avoir qu'une seule lettre de felicitation par tournois gagnes ou qu'une seule
// lettre de depreciation par tournois perdu." So each outcome has ONE road and that road picks ONE writer: a win is the
// friends' congratulation, a loss is a fighter's crowing. A gracious note on a loss (a champion's magnanimity, an early
// opponent's "gracious in defeat") is no longer written: the memory and any rivalry still carry it in person.

#region

using System;
using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Tournaments
{
   /// <summary>Who, if anyone, writes the player the single letter a tournament earns.</summary>
   public static class TournamentLetterPolicy
   {
      /// <summary>The letters one tournament may draw, win or loss.</summary>
      public const int LettersPerTournament = 1;

      /// <summary>
      ///   True when a fighter's own note may be written: only on a LOSS, and only a crowing one (the "depreciation").
      ///   On a win the friends' congratulation is the tournament's one letter, so no fighter writes.
      /// </summary>
      public static bool FighterMayWrite(bool playerWonTournament, TournamentMemoryTone tone)
         => !playerWonTournament && tone == TournamentMemoryTone.Brag;

      /// <summary>
      ///   The fighter who crows over a lost tournament: the one who eliminated the player before a champion who never
      ///   met them, a later round before an earlier one, then by id so the choice is stable. Null when none qualifies.
      /// </summary>
      public static string PickCrowingFighter(IEnumerable<TournamentFighterWriter> fighters)
      {
         if (fighters == null) return null;

         return fighters.Where(f => f != null && !string.IsNullOrEmpty(f.HeroId))
                        .OrderByDescending(f => f.EliminatedThePlayer)
                        .ThenByDescending(f => f.Round)
                        .ThenBy(f => f.HeroId, StringComparer.Ordinal)
                        .Select(f => f.HeroId)
                        .FirstOrDefault();
      }

      /// <summary>
      ///   The friend who congratulates a won tournament: the one who thinks best of the player, then by id. Null when
      ///   none qualifies.
      /// </summary>
      public static string PickCongratulatingFriend(IEnumerable<TournamentFriendWriter> friends)
      {
         if (friends == null) return null;

         return friends.Where(f => f != null && !string.IsNullOrEmpty(f.HeroId))
                       .OrderByDescending(f => f.Regard)
                       .ThenBy(f => f.HeroId, StringComparer.Ordinal)
                       .Select(f => f.HeroId)
                       .FirstOrDefault();
      }
   }

   /// <summary>A fighter of a lost tournament who would crow over it by letter.</summary>
   public sealed class TournamentFighterWriter
   {
      /// <summary>The fighter's hero id.</summary>
      public string HeroId { get; init; }

      /// <summary>True when this fighter beat the player in a bout (not a champion who never faced them).</summary>
      public bool EliminatedThePlayer { get; init; }

      /// <summary>The round of their bout with the player (0 for a champion who never faced them).</summary>
      public int Round { get; init; }
   }

   /// <summary>A friend who would congratulate a won tournament by letter.</summary>
   public sealed class TournamentFriendWriter
   {
      /// <summary>The friend's hero id.</summary>
      public string HeroId { get; init; }

      /// <summary>Their regard for the player (the mod's own ledger).</summary>
      public int Regard { get; init; }
   }
}
