// Code written by Gabriel Mailhot, 03/12/2026.

#region

using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Calendar;

#endregion

namespace CalradiaRemembers.Logic.Letters
{
   /// <summary>
   ///   How long a sweetheart or a spouse waits for an answer to a love letter before writing that the silence weighs
   ///   on them. tashmetu relayed a player's report (03/12/2026): his wife's letters filled with unanswered letters and
   ///   reminders. Five days of silence was the old wait; Gabriel 03/12/2026: "5 jours c'est trop court. Je dirais 6
   ///   mois. Il faut se projeter au Moyen-Age, le courrier etait pas comme des courriels ou des SMS". Half a game year.
   /// </summary>
   public static class AwaitingReplyPolicy
   {
      /// <summary>Days of silence after delivery before a follow-up may be written: half a year of the game's calendar.</summary>
      public static int SilenceDays => WorldCalendar.DaysPerYear / 2;

      /// <summary>True once a letter delivered on <paramref name="deliveredDay" /> has gone unanswered long enough.</summary>
      public static bool SilenceIsLongEnough(int today, int deliveredDay) => today - deliveredDay >= SilenceDays;

      /// <summary>
      ///   True when the player broke the silence after the love letter reached them, in any thread: bdionysis80 (Discord,
      ///   07/12/2026), Dame Silvina wrote "near a month, no answer has come" two days after they had exchanged letters about
      ///   their son, because only a reply to that very love letter counted. A reply to any of her letters, a letter the
      ///   player wrote her unbidden, or a conversation, on or after the day it arrived, ends the silence.
      /// </summary>
      public static bool PlayerSpokeSince(PlayerContactFacts facts)
      {
         if (facts == null) return false;
         int since = facts.DeliveredDay;

         return On(facts.AnsweredLetterDeliveryDays, since) || On(facts.OwnLetterSentDays, since) || On(facts.ConversationDays, since);
      }

      /// <summary>
      ///   True when a follow-up was already written in the player's present silence toward this sender: since the last
      ///   love letter the player answered, one of the unanswered ones already drew its follow-up. One "your silence weighs
      ///   on me" per silence, not one per unanswered letter (Gabriel 03/12/2026, after the half-year wait); answering any
      ///   letter ends the silence, and the next one may draw a follow-up again.
      /// </summary>
      public static bool FollowUpAlreadySentThisSilence(IEnumerable<LoveLetterState> letters)
      {
         int lastAnswered = int.MinValue;
         var unanswered = new List<LoveLetterState>();
         foreach (LoveLetterState l in letters)
         {
            if (l.Answered) lastAnswered = l.SentOnDay > lastAnswered ? l.SentOnDay : lastAnswered;
            else unanswered.Add(l);
         }

         foreach (LoveLetterState l in unanswered)
            if (l.FollowUpSent && l.SentOnDay > lastAnswered) return true;

         return false;
      }

      private static bool On(IEnumerable<int> days, int since) => days != null && days.Any(d => d >= since);
   }

   /// <summary>When the player last reached a character who wrote them a love letter, by every road.</summary>
   public sealed class PlayerContactFacts
   {
      /// <summary>The day the love letter reached the player.</summary>
      public int DeliveredDay { get; init; }

      /// <summary>The delivery days of her letters, of any subject, that the player answered.</summary>
      public IEnumerable<int> AnsweredLetterDeliveryDays { get; init; }

      /// <summary>The days the player sent her a letter of their own.</summary>
      public IEnumerable<int> OwnLetterSentDays { get; init; }

      /// <summary>The days of her memories written in a conversation with the player.</summary>
      public IEnumerable<int> ConversationDays { get; init; }
   }

   /// <summary>What the follow-up rule reads of one love letter a character sent the player.</summary>
   public readonly struct LoveLetterState
   {
      public LoveLetterState(int sentOnDay, bool answered, bool followUpSent)
      {
         SentOnDay = sentOnDay;
         Answered = answered;
         FollowUpSent = followUpSent;
      }

      /// <summary>The day it was sent.</summary>
      public int SentOnDay { get; }

      /// <summary>The player wrote back to it.</summary>
      public bool Answered { get; }

      /// <summary>It already drew its "your silence weighs on me" follow-up.</summary>
      public bool FollowUpSent { get; }
   }
}
