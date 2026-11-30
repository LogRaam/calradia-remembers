// Code written by Gabriel Mailhot, 29/11/2026.
// The Captives and adult content theme (MCM group Content): how much romance and intimacy characters may express, conception, and
// what a captor may do with you. Every explanation comes from the setting's hint in CrSettings.cs, the report above it, or the code
// that reads it (the levels as the SDK's AdultContentLevel describes them); the source is named above each setting.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>Adult content, conception and captivity.</summary>
      public static OptionGuide Adult => new() {
         Id = "adult", Title = SetupText.AdultTitle, Intro = SetupText.AdultIntro,
         Options = new List<OptionSpec> {
            // source: hint | AdultContentLevel.cs:5 (SDK, NpcMemoryService.Core/Models) | CaptiveEncounterService.cs:162 (captive scenes at Hardcore only)
            Choice("AdultContentLevel", "Adult Content Level", SetupText.AdultAdultContentLevel,
               Pick("AdultContentLevel", "Off", "Off", SetupText.AdultAdultContentLevelOff),
               Pick("AdultContentLevel", "Mature", "Mature", SetupText.AdultAdultContentLevelMature),
               Pick("AdultContentLevel", "Explicit", "Explicit", SetupText.AdultAdultContentLevelExplicit),
               Pick("AdultContentLevel", "Hardcore", "Hardcore", SetupText.AdultAdultContentLevelHardcore)),
            // source: hint ("Explicit or above") | CrSettings.cs:46 comment (Kamen) | ConceptionChancePolicy.cs:14 (DefaultPercent = 15)
            NumberWhen(d => Is(d, "AdultContentLevel", "Explicit") || Is(d, "AdultContentLevel", "Hardcore"),
               "ConceptionChancePercent", "Conception Chance (%)", SetupText.AdultConceptionChancePercent, 0, 100,
               N(0, SetupText.AdultConceptionChancePercent0),
               N(15, SetupText.AdultConceptionChancePercent15),
               N(50, SetupText.AdultConceptionChancePercent50),
               N(100, SetupText.AdultConceptionChancePercent100)),
            // source: hint | CaptiveEncounterService.cs:599 | CaptorAudiencePolicy.cs:71 (at Hardcore an audience takes the place of other scenes only sometimes)
            Switch("CaptorConversations", "Captor Conversations", SetupText.AdultCaptorConversations),
            // source: hint | CrSettings.cs:820 comment | EncounterContextBuilder.cs:1688 (needs Hardcore and the game's death allowed)
            Switch("AllowCaptorExecutions", "Allow Captor Executions", SetupText.AdultAllowCaptorExecutions, d => Is(d, "AdultContentLevel", "Hardcore"))
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Captives and adult content: title and button.</summary>
      public static readonly SetupLine AdultTitle = L("AdultTitle", "Captives and adult content setup");

      /// <summary>Captives and adult content: the opening window.</summary>
      public static readonly SetupLine AdultIntro = L("AdultIntro",
         "This guide goes through how much romance and intimacy characters may express, the chance that intimacy leads to a child, and what a lord " +
         "who holds you captive may do.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Adult Content Level.</summary>
      public static readonly SetupLine AdultAdultContentLevel = L("AdultAdultContentLevel",
         "Adult Content Level sets how much romantic and intimate content characters may express. Off: none, not even romance. Mature: romance and " +
         "attraction, nothing explicit. Explicit: intimacy is on the table, in each character's own manner. Hardcore: adds a character's " +
         "particular tastes when they have some, which most do not, and the captive encounters kept for this level.\n\n" +
         "Why change it: to match what you want in your story. A child can be conceived only at Explicit or above. Mature is the default; it " +
         "applies on your next conversation.");

      /// <summary>Adult Content Level: Off.</summary>
      public static readonly SetupLine AdultAdultContentLevelOff = L("AdultAdultContentLevelOff", "No romantic content at all.");

      /// <summary>Adult Content Level: Mature.</summary>
      public static readonly SetupLine AdultAdultContentLevelMature = L("AdultAdultContentLevelMature", "Romance, nothing explicit (default).");

      /// <summary>Adult Content Level: Explicit.</summary>
      public static readonly SetupLine AdultAdultContentLevelExplicit = L("AdultAdultContentLevelExplicit", "Intimacy allowed; a child can be conceived.");

      /// <summary>Adult Content Level: Hardcore.</summary>
      public static readonly SetupLine AdultAdultContentLevelHardcore = L("AdultAdultContentLevelHardcore",
         "Adds particular tastes and the captive encounters kept for this level.");

      /// <summary>Conception Chance (%).</summary>
      public static readonly SetupLine AdultConceptionChancePercent = L("AdultConceptionChancePercent",
         "Conception Chance is the chance that an intimate act able to make a child (Explicit or above) leads to one. Her age and a recent birth " +
         "still count.\n\n" +
         "Why change it: a player found a child came only about one time in seven, with no way to change it. 15 is the shipped chance; 100 makes " +
         "every such act conceive. It applies immediately.");

      /// <summary>Conception Chance: 0.</summary>
      public static readonly SetupLine AdultConceptionChancePercent0 = L("AdultConceptionChancePercent0", "No child from such an act.");

      /// <summary>Conception Chance: 15.</summary>
      public static readonly SetupLine AdultConceptionChancePercent15 = L("AdultConceptionChancePercent15", "The shipped chance (default).");

      /// <summary>Conception Chance: 50.</summary>
      public static readonly SetupLine AdultConceptionChancePercent50 = L("AdultConceptionChancePercent50", "One time in two.");

      /// <summary>Conception Chance: 100.</summary>
      public static readonly SetupLine AdultConceptionChancePercent100 = L("AdultConceptionChancePercent100", "Every such act conceives.");

      /// <summary>Captor Conversations.</summary>
      public static readonly SetupLine AdultCaptorConversations = L("AdultCaptorConversations",
         "Captor Conversations lets a lord who holds you send for you to talk: courtesy, a ransom, an oath, an exchange. At most one a week, at " +
         "every content level.\n\n" +
         "It is on by default. Why turn it off: if you want no such scene while you are held.");

      /// <summary>Allow Captor Executions.</summary>
      public static readonly SetupLine AdultAllowCaptorExecutions = L("AdultAllowCaptorExecutions",
         "Allow Captor Executions lets a captor's scene end your character, at their own deliberate choice, deep in a Hardcore captive scene. It " +
         "works only at Hardcore, and only when the game's own death is allowed.\n\n" +
         "Why turn it on: if you want captivity to carry a real risk. It is irreversible: game over, or your heir succeeds you. Off by default.");
   }
}
