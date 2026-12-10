// Code written by Gabriel Mailhot, 10/12/2026.
// Dutch [CHIM] (Discord, 10/12/2026): "you'll have a lord/lady spam 3 letters in a row [...] Add an MCM configurable
// options for Letter chance". Since the letter box (Gabriel 31/10/2026, "sans reglage pour le moment") every letter ready
// on a day was sent, one per sender, with nothing limiting how many senders wrote the same day. Gabriel 10/12/2026: "une
// lettre enrichit le Monde, mais sort le joueur de son immersion dans le monde [...] un reglage MCM qui permettrait au
// joueur de configurer ca comme il le voit. Le defaut devrait etre le meilleur equilibre possible". The pace spaces the
// letters characters write of their own accord (LetterBoxPolicy.IsUnasked); a reply, a summons, a divorce, a child's
// news, a blackmail are never held. A letter held back is not lost: it waits for a later day, the weightiest first.

#region

using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Letters
{
   /// <summary>How often characters may write to the player of their own accord.</summary>
   public enum UnaskedLetterPace
   {
      /// <summary>One unasked letter in ten days at most.</summary>
      Rarely,

      /// <summary>One unasked letter in five days at most: the shipped balance.</summary>
      Balanced,

      /// <summary>One unasked letter in two days at most.</summary>
      Often,

      /// <summary>No limit: every letter ready on a day is sent, one per sender (the behaviour before 3.0.1).</summary>
      NoLimit
   }

   /// <summary>Which of today's letters the pace lets through: every asked one, and an unasked one only when its turn has come.</summary>
   public static class UnaskedLetterPacePolicy
   {
      /// <summary>Days between two unasked letters at the rare pace.</summary>
      public const int RarelyDays = 10;

      /// <summary>Days between two unasked letters at the shipped balance (Gabriel 10/12/2026: the default is the best balance).</summary>
      public const int BalancedDays = 5;

      /// <summary>Days between two unasked letters at the lively pace.</summary>
      public const int OftenDays = 2;

      /// <summary>The fewest days between two unasked letters at this pace (0: no limit).</summary>
      public static int DaysBetween(UnaskedLetterPace pace)
      {
         switch (pace)
         {
            case UnaskedLetterPace.Rarely: return RarelyDays;
            case UnaskedLetterPace.Often: return OftenDays;
            case UnaskedLetterPace.NoLimit: return 0;
            default: return BalancedDays;
         }
      }

      /// <summary>
      ///   Today's letters as the pace lets them go, in the order given (the mailbox's priority: awaited, then weight).
      ///   Every asked letter goes. At most one unasked letter goes, the first in that order, and only once
      ///   <see cref="DaysBetween" /> days have passed since the last unasked letter was sent.
      /// </summary>
      public static List<LetterCandidate> Released(IEnumerable<LetterCandidate> ordered, UnaskedLetterPaceFacts facts)
      {
         var released = new List<LetterCandidate>();
         if (ordered == null) return released;

         int gap = DaysBetween(facts?.Pace ?? UnaskedLetterPace.Balanced);
         bool turnHasCome = gap == 0 || facts?.LastUnaskedSentDay == null || facts.Today - facts.LastUnaskedSentDay.Value >= gap;
         var unaskedLeft = gap == 0 ? int.MaxValue : turnHasCome ? 1 : 0;

         foreach (LetterCandidate c in ordered.Where(c => c != null))
         {
            if (!LetterBoxPolicy.IsUnasked(c.Reason))
            {
               released.Add(c);
               continue;
            }

            if (unaskedLeft <= 0) continue;

            released.Add(c);
            unaskedLeft--;
         }

         return released;
      }
   }

   /// <summary>What the pace of unasked letters reads.</summary>
   public sealed class UnaskedLetterPaceFacts
   {
      /// <summary>The pace the player chose.</summary>
      public UnaskedLetterPace Pace { get; init; }

      /// <summary>Today, in campaign days.</summary>
      public int Today { get; init; }

      /// <summary>The day the last unasked letter to the player was sealed, by anyone. Null if none ever was.</summary>
      public int? LastUnaskedSentDay { get; init; }
   }
}
