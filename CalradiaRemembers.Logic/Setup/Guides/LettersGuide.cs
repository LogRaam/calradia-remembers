// Code written by Gabriel Mailhot, 29/11/2026.
// The Letters theme: couriers, riders on the map, letters written unasked, and when a letter is written. Every explanation
// comes from the setting's hint in CrSettings.cs, the player report written above it, or the code that reads it.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>Letters: couriers, riders, unasked letters, when a letter is written.</summary>
      public static OptionGuide Letters => new() {
         Id = "letters", Title = SetupText.LettersTitle, Intro = SetupText.LettersIntro,
         Options = new List<OptionSpec> {
            // source: hint + CrSettings.cs:777 comment (kurushimi00) + CourierService.cs:1157 (riders off: no rider for letters to you)
            Switch("LetterRidersOnMap", "Letter Riders on the Map", SetupText.LettersLetterRidersOnMap),
            // source: hint + CrSettings.cs:768 comment (player report 2026-08-05) + CourierService.cs:177
            Switch("InvulnerableCouriers", "Invulnerable Couriers", SetupText.LettersInvulnerableCouriers),
            // source: hint + default at CrSettings.cs:787
            Switch("UnaskedLetters", "Unasked Letters", SetupText.LettersUnaskedLetters),
            // source: hint + CrSettings.cs:789 comment (SgtAlexGreen)
            Switch("WriteLettersOnArrival", "Write Letters on Arrival", SetupText.LettersWriteLettersOnArrival)
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Letters: title and button.</summary>
      public static readonly SetupLine LettersTitle = L("LettersTitle", "Letters setup");

      /// <summary>Letters: the opening window.</summary>
      public static readonly SetupLine LettersIntro = L("LettersIntro",
         "This guide goes through letters: the riders who carry them across the map, whether a courier can be intercepted, whether characters " +
         "write to you of their own accord, and when a letter is written.\n\n" +
         "These change what characters send you and how it reaches you, and one changes what a letter costs.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Letter Riders on the Map.</summary>
      public static readonly SetupLine LettersLetterRidersOnMap = L("LettersLetterRidersOnMap",
         "Letter Riders on the Map sends a rider across the map with each letter to you. Off, no rider comes: a letter reaches your box on its " +
         "date instead and cannot be intercepted on the way. Riders already out turn back within a day. Your own letters still ride.\n\n" +
         "Why turn it off: a player was flooded with letter carriers within seconds and asked to disable them. On by default.");

      /// <summary>Invulnerable Couriers.</summary>
      public static readonly SetupLine LettersInvulnerableCouriers = L("LettersInvulnerableCouriers",
         "Invulnerable Couriers decides whether couriers can be intercepted. Off, the default, bandits or the sender's enemies can catch one: a " +
         "lost letter is sent again, and what it said travels with its captors to whoever beats them.\n\n" +
         "Why turn it on: a player found letters lost too often when the sender was far. On, no courier is ever intercepted.");

      /// <summary>Unasked Letters.</summary>
      public static readonly SetupLine LettersUnaskedLetters = L("LettersUnaskedLetters",
         "Unasked Letters lets characters write to you of their own accord. It is on by default.\n\n" +
         "Why turn it off: to stop letters nobody asked for. Still come: replies to your letters, war summons and levies, divorce, news of your " +
         "children and their support, blackmail, threats, a courtship's answer, patrol reports, farewells, and other mods' letters.");

      /// <summary>Write Letters on Arrival.</summary>
      public static readonly SetupLine LettersWriteLettersOnArrival = L("LettersWriteLettersOnArrival",
         "Write Letters on Arrival decides when a letter's text is written. On, each letter is written as it reaches your box, so it opens at " +
         "once. Off, the default, it is written when you open it.\n\n" +
         "Why turn it on: a player did not want to wait for a letter to be written after clicking it. Off keeps a letter you throw away or " +
         "never open free. The text is as of the day it was sent either way.");
   }
}
