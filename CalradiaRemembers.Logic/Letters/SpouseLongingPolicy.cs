// Code written by Gabriel Mailhot, 10/12/2026.
// Kamen (Discord, 10/12/2026): "My wife literally wrote me 3 letters bcs i didnt reply, each time the same thing but a
// little different." A spouse wrote every 7 days (a consort every 10) once five days had passed since ANY memory, her
// own sealed letter included, so the clock that should have measured the absence restarted on her own letters.
// Gabriel 10/12/2026: "Une femme devrait ecrire qu'une seule fois au 6 mois qu'elle s'ennuie. Et vers la fin des 6 mois et
// non au debut." Half a year of the game's calendar, the same half-year as AwaitingReplyPolicy, measured from the last
// time the player truly reached her (a talk, a letter of theirs, an answer to one of hers), and from her last such letter.

namespace CalradiaRemembers.Logic.Letters
{
   /// <summary>When a spouse or consort away from the player writes that she misses the player: once a half-year, near its end.</summary>
   public static class SpouseLongingPolicy
   {
      /// <summary>How long before the half-year closes she may write: the last week of it.</summary>
      public const int LateWindowDays = 7;

      /// <summary>The half-year of the game's calendar: at most one longing letter in it.</summary>
      public static int HalfYearDays => AwaitingReplyPolicy.SilenceDays;

      /// <summary>Days of absence (no contact at all) before she writes: the half-year less its last week.</summary>
      public static int AbsenceBeforeWriting => HalfYearDays - LateWindowDays;

      /// <summary>
      ///   True when she may write that she misses the player: apart long enough that the half-year is nearly over, and a
      ///   half-year since her last such letter. An unknown last contact leaves only the half-year since her last letter.
      /// </summary>
      public static bool MayWrite(SpouseLongingFacts facts)
      {
         if (facts == null) return false;

         if (facts.LastLongingLetterDay.HasValue && facts.Today - facts.LastLongingLetterDay.Value < HalfYearDays) return false;
         if (facts.LastContactDay.HasValue && facts.Today - facts.LastContactDay.Value < AbsenceBeforeWriting) return false;

         return true;
      }
   }

   /// <summary>What decides whether a spouse or consort writes that she misses the player.</summary>
   public sealed class SpouseLongingFacts
   {
      /// <summary>Today, in campaign days.</summary>
      public int Today { get; init; }

      /// <summary>The last day the player reached her: a talk, a letter of their own, an answer to one of hers. Null if never.</summary>
      public int? LastContactDay { get; init; }

      /// <summary>The day she sealed her last longing letter (spouse correspondence). Null if never.</summary>
      public int? LastLongingLetterDay { get; init; }
   }
}
