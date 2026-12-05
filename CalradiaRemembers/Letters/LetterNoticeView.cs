// Code written by Gabriel Mailhot, 04/12/2026.
// The notices a letter raises, in the player's language: the regard it moved, and the wait while it is written.
// AdaletNamluda55 (Discord, 04/12/2026, Turkish translation, v2.9.1) met English after translating every file: these
// notices were composed by Logic formatters, out of reach of the game's translation, and the untranslated-text map could
// not see them until 82f22fa. This renders the same sentences by key, as QuestOfferView does for the task offer (batch J2).
//
// LetterRegardPolicy.Notice and LetterWaitNotice.Opening and .Reminder stay the English specification (their tests pin what they say);
// LetterRegardPolicyTranslationTests checks that every key's English, filled, is what they write.

#region

using System.Globalization;
using CalradiaRemembers.Foundation;

#endregion

namespace CalradiaRemembers.Letters
{
   /// <summary>The banners a letter raises, in the player's language.</summary>
   internal static class LetterNoticeView
   {
      /// <summary>The banner for a letter that moved the reader's regard; null when it moved nothing.</summary>
      internal static string RegardNotice(string readerName, int shift)
      {
         if (shift == 0) return null;

         string signed = shift.ToString("+#;-#;0", CultureInfo.InvariantCulture);

         return shift > 0
            ? CrText.T("{=CR_LETTER_RegardWarmer}{READER} read your letter and regards you more warmly. ({SHIFT})", ("READER", readerName), ("SHIFT", signed))
            : CrText.T("{=CR_LETTER_RegardCooler}{READER} read your letter and regards you more coldly. ({SHIFT})", ("READER", readerName), ("SHIFT", signed));
      }

      /// <summary>The banner when a letter that is still being written is opened.</summary>
      internal static string Opening(string sender)
         => CrText.T("{=CR_LETTER_OpeningUnwritten}You break the seal of {SENDER}'s letter. It is being written, and opens when it is ready.", ("SENDER", sender));

      /// <summary>The banner repeated while a letter is still being written, with the seconds waited so far.</summary>
      internal static string Reminder(string sender, double waitedSeconds)
         => CrText.T("{=CR_LETTER_WaitReminder}{SENDER}'s letter is still being written ({SECONDS} s)...", ("SENDER", sender), ("SECONDS", ((int) waitedSeconds).ToString(CultureInfo.InvariantCulture)));
   }
}
