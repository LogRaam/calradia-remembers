// Code written by Gabriel Mailhot, 03/12/2026.

#region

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
   }
}
