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
            // source: hint + CrSettings.cs comment (Dutch [CHIM], Gabriel 10/12/2026); spacing UnaskedLetterPacePolicy; read only with unasked letters on
            ChoiceWhen(d => On(d, "UnaskedLetters"), "UnaskedLetterPace", "Unasked Letters Pace", SetupText.LettersUnaskedLetterPace,
               Pick("UnaskedLetterPace", "One in Ten Days", "One in Ten Days", SetupText.LettersUnaskedLetterPaceRarely),
               Pick("UnaskedLetterPace", "One in Five Days", "One in Five Days", SetupText.LettersUnaskedLetterPaceBalanced),
               Pick("UnaskedLetterPace", "One in Two Days", "One in Two Days", SetupText.LettersUnaskedLetterPaceOften),
               Pick("UnaskedLetterPace", "No Limit", "No Limit", SetupText.LettersUnaskedLetterPaceNoLimit)),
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
         "This guide sets how letters work: the riders who carry them across the map, whether a courier can be caught on the way, whether " +
         "characters write to you on their own, and when a letter is written.\n\n" +
         "These change what characters send you and how it reaches you, and one changes what a letter costs.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Letter Riders on the Map.</summary>
      public static readonly SetupLine LettersLetterRidersOnMap = L("LettersLetterRidersOnMap",
         "Each letter to you is carried by a rider you can see on the map. Off, no rider comes: the letter reaches your box on its date " +
         "instead, and cannot be caught on the way. Riders already out turn back within a day. Your own letters still ride.\n\n" +
         "Turn it off if the map fills up with letter carriers. On by default.");

      /// <summary>Invulnerable Couriers.</summary>
      public static readonly SetupLine LettersInvulnerableCouriers = L("LettersInvulnerableCouriers",
         "Decides whether couriers can be caught on the road. Off, the default, bandits or the sender's enemies can catch one: the lost " +
         "letter is sent again, and what it said travels with its captors to whoever beats them. On, no courier is ever caught.\n\n" +
         "Turn it on if letters get lost too often when the sender is far away.");

      /// <summary>Unasked Letters.</summary>
      public static readonly SetupLine LettersUnaskedLetters = L("LettersUnaskedLetters",
         "Characters write to you on their own, without being asked. It is on by default.\n\n" +
         "Turn it off to stop letters nobody asked for. These still come: replies to your letters, war summons and levies, divorce, news of " +
         "your children and their support, blackmail, threats, a courtship's answer, patrol reports, farewells, and other mods' letters.");

      /// <summary>Unasked Letters Pace.</summary>
      public static readonly SetupLine LettersUnaskedLetterPace = L("LettersUnaskedLetterPace",
         "How often characters may write to you of their own accord, all writers together. A letter enriches the world but takes you out " +
         "of it for a moment, so they are spaced. A letter held back is not lost: it waits for a later day, the weightiest first.\n\n" +
         "Replies to your letters, war summons, divorce, blackmail and news of your children are never held. One in five days is the " +
         "shipped balance.");

      /// <summary>Unasked Letters Pace: one in ten days.</summary>
      public static readonly SetupLine LettersUnaskedLetterPaceRarely = L("LettersUnaskedLetterPaceRarely", "At most one unasked letter every ten days.");

      /// <summary>Unasked Letters Pace: one in five days.</summary>
      public static readonly SetupLine LettersUnaskedLetterPaceBalanced = L("LettersUnaskedLetterPaceBalanced", "At most one unasked letter every five days. The default.");

      /// <summary>Unasked Letters Pace: one in two days.</summary>
      public static readonly SetupLine LettersUnaskedLetterPaceOften = L("LettersUnaskedLetterPaceOften", "At most one unasked letter every two days.");

      /// <summary>Unasked Letters Pace: no limit.</summary>
      public static readonly SetupLine LettersUnaskedLetterPaceNoLimit = L("LettersUnaskedLetterPaceNoLimit",
         "Every letter ready on a day is sent, one per writer, as before 3.0.1.");

      /// <summary>Write Letters on Arrival.</summary>
      public static readonly SetupLine LettersWriteLettersOnArrival = L("LettersWriteLettersOnArrival",
         "Decides when a letter's text is written. On, each letter is written as it reaches your box, so it opens at once. Off, the default, " +
         "it is written when you open it.\n\n" +
         "Turn it on if you don't want to wait after clicking a letter. Off, a letter you throw away or never open costs nothing. Either " +
         "way, the text is as of the day it was sent.");
   }
}
