// Code written by Gabriel Mailhot, 10/12/2026.
// whiskeypatt (Discord, 10/12/2026): "I won a tourney and got 3 letters congratulating me literally a second later."
// Two roads each queued up to two letters for the same tournament. Gabriel 10/12/2026 first ruled one letter per
// tournament, then redesigned it: "il faut alimenter la competition. C'est un sport de competition. Il y a une rivalite
// entre les participants, parfois avec respect, parfois moins. Il faut faire miroiter ca. Mais j'ajouterais aussi une
// lettre d'un ou d'une admiratrice [...] Donc 1 lettre et potentiellement deux."
// So a tournament, won or lost, draws ONE rival letter, in whatever spirit the rival's character gives it (crowing,
// gracious, measured or sore). An existing rivalry writes first. On a win the admirer may add a second letter
// (TournamentAdmirerPolicy). On the player's "no hero in my bouts" win, Gabriel: "gagner sans se battre est une strategie
// valide. Ca pourrait etre souligne dans la lettre": a hero of the tournament the player never met writes as the rival,
// and when the combat journal proves the player struck down few opponents, the letter says so.

#region

using System;
using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Tournaments
{
   /// <summary>Who writes the player the rival letter a tournament earns, and what the tournament proved of how they won.</summary>
   public static class TournamentLetterPolicy
   {
      /// <summary>The rival letters one tournament may draw, win or loss.</summary>
      public const int RivalLettersPerTournament = 1;

      /// <summary>
      ///   The most opponents the player may have struck down by their own hand across a won tournament for the letters to
      ///   remark that they won while letting others do the fighting.
      /// </summary>
      public const int FewKnockdowns = 1;

      /// <summary>
      ///   True when a hero may be the tournament's rival writer. A hero who met the player in a bout, or the champion, may
      ///   always write; a hero who only shared the lists writes only on a win, about a crown taken without meeting them.
      /// </summary>
      public static bool MayBeTheRival(TournamentRivalCandidate candidate, bool playerWonTournament)
      {
         if (candidate == null || string.IsNullOrEmpty(candidate.HeroId)) return false;
         if (candidate.TravelsWithThePlayer) return false;

         return candidate.FacedThePlayer || candidate.IsChampion || playerWonTournament;
      }

      /// <summary>
      ///   The rival who writes: a standing rivalry first, then one who met the player in a bout, then the champion, then
      ///   the one with more meetings behind them, then the one who put the player out, a later round before an earlier
      ///   one, then by id so the same tournament always draws the same writer. Null when none qualifies.
      /// </summary>
      public static string PickRival(IEnumerable<TournamentRivalCandidate> candidates, bool playerWonTournament)
      {
         if (candidates == null) return null;

         return candidates.Where(c => MayBeTheRival(c, playerWonTournament))
                          .OrderByDescending(c => c.RivalryFormed)
                          .ThenByDescending(c => c.FacedThePlayer)
                          .ThenByDescending(c => c.IsChampion)
                          .ThenByDescending(c => c.EarlierMeetings)
                          .ThenByDescending(c => c.EliminatedThePlayer)
                          .ThenByDescending(c => c.Round)
                          .ThenBy(c => c.HeroId, StringComparer.Ordinal)
                          .Select(c => c.HeroId)
                          .FirstOrDefault();
      }

      /// <summary>
      ///   The friend who congratulates a won tournament no hero of it writes about: the one who thinks best of the player,
      ///   then by id. Null when none qualifies.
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

      /// <summary>
      ///   True when the journal proves the player won while striking down few opponents by their own hand. Unknown (no
      ///   journal) is never claimed: NPCs never lie.
      /// </summary>
      public static bool WonWithoutMuchFighting(bool playerWonTournament, int? playerKnockdowns)
         => playerWonTournament && playerKnockdowns.HasValue && playerKnockdowns.Value <= FewKnockdowns;

      /// <summary>The line a letter adds when <see cref="WonWithoutMuchFighting" /> holds, stating the journal's number.</summary>
      public static string FewKnockdownsLine(int playerKnockdowns)
      {
         string struck = playerKnockdowns <= 0
            ? "without striking down a single opponent with their own hand"
            : $"while striking down only {playerKnockdowns} opponent with their own hand";

         return $"The player took the crown {struck}, letting the others wear each other down: a way of winning you find worth remarking on.";
      }

      /// <summary>
      ///   The earlier head-to-heads (the rivalry ledger counts the lists and the battlefield), in the rival's own terms, or empty when this tournament was their first. The tally
      ///   counts this tournament's bout already, so it is taken out.
      /// </summary>
      public static string EarlierMeetingsLine(TournamentMeetings meetings)
      {
         if (meetings == null) return string.Empty;

         int playerWins = Math.Max(0, meetings.PlayerWins - (meetings.ThisBoutPlayerWon == true ? 1 : 0));
         int yourWins = Math.Max(0, meetings.YourWins - (meetings.ThisBoutPlayerWon == false ? 1 : 0));
         if (playerWins + yourWins == 0) return string.Empty;

         string rivalry = meetings.RivalryFormed ? " You count each other rivals now." : string.Empty;

         return $"Before this tournament you had crossed swords with the player {playerWins + yourWins} time(s), in the lists or in battle: they won {playerWins}, you won {yourWins}.{rivalry}";
      }
   }

   /// <summary>A hero of the tournament who might write the rival letter.</summary>
   public sealed class TournamentRivalCandidate
   {
      /// <summary>The hero's id.</summary>
      public string HeroId { get; init; }

      /// <summary>True when they shared a bout with the player in this tournament.</summary>
      public bool FacedThePlayer { get; init; }

      /// <summary>True when they beat the player in a bout (put them out).</summary>
      public bool EliminatedThePlayer { get; init; }

      /// <summary>True when they took the crown.</summary>
      public bool IsChampion { get; init; }

      /// <summary>The round of their bout with the player, 0 when they never met.</summary>
      public int Round { get; init; }

      /// <summary>True when a standing arena rivalry already binds them to the player.</summary>
      public bool RivalryFormed { get; init; }

      /// <summary>Their arena meetings with the player before this tournament.</summary>
      public int EarlierMeetings { get; init; }

      /// <summary>True when they travel in the player's party: they would speak, not write.</summary>
      public bool TravelsWithThePlayer { get; init; }
   }

   /// <summary>A friend who would congratulate a won tournament by letter.</summary>
   public sealed class TournamentFriendWriter
   {
      /// <summary>The friend's hero id.</summary>
      public string HeroId { get; init; }

      /// <summary>Their regard for the player (the mod's own ledger).</summary>
      public int Regard { get; init; }
   }

   /// <summary>The arena tally between the rival and the player, as the rivalry ledger holds it after this tournament.</summary>
   public sealed class TournamentMeetings
   {
      /// <summary>The player's wins over this rival, this tournament's bout included.</summary>
      public int PlayerWins { get; init; }

      /// <summary>The rival's wins over the player, this tournament's bout included.</summary>
      public int YourWins { get; init; }

      /// <summary>Who won this tournament's bout between them: true the player, false the rival, null when they never met.</summary>
      public bool? ThisBoutPlayerWon { get; init; }

      /// <summary>True when the rivalry has crystallized.</summary>
      public bool RivalryFormed { get; init; }
   }
}
