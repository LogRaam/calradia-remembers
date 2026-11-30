// Code written by Gabriel Mailhot, 29/11/2026.
// The Companions and character theme (MCM groups Companions and Character): a companion's contentment and audiences, a
// character's pride, how you are seen, and the hand-authored personalities. Every explanation comes from the setting's hint
// in CrSettings.cs, the player report above it, or the code that reads it.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>Companions' contentment and audiences, pride, your description, custom personalities.</summary>
      public static OptionGuide Companions => new() {
         Id = "companions", Title = SetupText.CompTitle, Intro = SetupText.CompIntro,
         Options = new List<OptionSpec> {
            // source: hint CrSettings.cs:187
            Switch("CompanionContentment", "Companion contentment", SetupText.CompCompanionContentment),
            // source: hint CrSettings.cs:194; read only with contentment on: CompanionHappinessBehavior.cs:291; steps ContentmentPacing.cs:38-40
            ChoiceWhen(d => On(d, "CompanionContentment"), "ContentmentPacing", "Contentment Pacing", SetupText.CompContentmentPacing,
               Pick("ContentmentPacing", "Forgiving", "Forgiving", SetupText.CompContentmentPacingForgiving),
               Pick("ContentmentPacing", "Balanced", "Balanced", SetupText.CompContentmentPacingBalanced),
               Pick("ContentmentPacing", "Exacting", "Exacting", SetupText.CompContentmentPacingExacting)),
            // source: hint CrSettings.cs:201; values Companions/CompanionAudiencePacing.cs:52-55,73-76; contentment gate CompanionAudienceTopicBehavior.cs:657
            Choice("CompanionAudiencePacing", "Companions Asking For A Word", SetupText.CompCompanionAudiencePacing,
               Pick("CompanionAudiencePacing", "Never", "Never", SetupText.CompCompanionAudiencePacingNever),
               Pick("CompanionAudiencePacing", "Rarely", "Rarely", SetupText.CompCompanionAudiencePacingRarely),
               Pick("CompanionAudiencePacing", "Occasionally", "Occasionally", SetupText.CompCompanionAudiencePacingOccasionally),
               Pick("CompanionAudiencePacing", "Often", "Often", SetupText.CompCompanionAudiencePacingOften)),
            // source: hint + CrSettings.cs:887 comment (fkasad)
            Number("SelfEsteemClimb", "Self-Esteem Climb", SetupText.CompSelfEsteemClimb, 0, 4,
               N(0, SetupText.CompSelfEsteemClimb0), N(2, SetupText.CompSelfEsteemClimb2), N(4, SetupText.CompSelfEsteemClimb4)),
            // source: hint + CrSettings.cs:893 comment (CatWithFourEyes)
            Switch("YourDescriptionReplaces", "Your Description Replaces The Game's", SetupText.CompYourDescriptionReplaces),
            // source: hint CrSettings.cs:899
            Switch("UseCustomTraits", "Use custom traits", SetupText.CompUseCustomTraits),
            // source: hint CrSettings.cs:905; not tied to UseCustomTraits, missing folder falls back: NarrativeLoader.cs:101-108
            Text("CustomFolderPath", "Custom Folder Path", SetupText.CompCustomFolderPath)
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Companions and character: title and button.</summary>
      public static readonly SetupLine CompTitle = L("CompTitle", "Companions and character setup");

      /// <summary>Companions and character: the opening window.</summary>
      public static readonly SetupLine CompIntro = L("CompIntro",
         "This guide goes through your companions (whether they grow restless when neglected, how fast they forgive, how often they ask for a word) " +
         "and then the characters themselves: how their pride climbs, how they see you, and the hand-authored personalities you can apply.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Companion contentment.</summary>
      public static readonly SetupLine CompCompanionContentment = L("CompCompanionContentment",
         "With Companion contentment on, a neglected companion grows restless, asks for an audience, and if you keep refusing, eventually leaves by " +
         "letter, never silently. It also gates the occasional audience a companion asks for when they have found a topic to raise. On by default.\n\n" +
         "Why turn it off: if you want companions who never leave and never ask. Off disables both entirely.");

      /// <summary>Contentment Pacing.</summary>
      public static readonly SetupLine CompContentmentPacing = L("CompContentmentPacing",
         "Contentment Pacing sets how fast companions get over a grievance: each week their contentment eases back toward its resting point, by a " +
         "larger step when Forgiving and a smaller one when Exacting. In every setting, a companion left merely idle never leaves you.\n\n" +
         "Why change it: Forgiving if companions sulk too long for your taste, Exacting if you want slights to linger. Balanced is the default.");

      /// <summary>Contentment Pacing: Forgiving.</summary>
      public static readonly SetupLine CompContentmentPacingForgiving = L("CompContentmentPacingForgiving", "Grievances fade fast.");

      /// <summary>Contentment Pacing: Balanced.</summary>
      public static readonly SetupLine CompContentmentPacingBalanced = L("CompContentmentPacingBalanced", "As shipped (default).");

      /// <summary>Contentment Pacing: Exacting.</summary>
      public static readonly SetupLine CompContentmentPacingExacting = L("CompContentmentPacingExacting", "Grievances fade slowly.");

      /// <summary>Companions Asking For A Word.</summary>
      public static readonly SetupLine CompCompanionAudiencePacing = L("CompCompanionAudiencePacing",
         "Companions Asking For A Word sets how often a travelling companion asks for a private word, in a settlement or on the road. Never switches " +
         "it off, road and settlement alike. With The World's Initiative on, it sets how much of its turns companions get. These audiences also need " +
         "Companion contentment on.\n\n" +
         "Why change it: Often for a livelier company, Rarely or Never if the requests interrupt your play. Occasionally is the shipped feel.");

      /// <summary>Companions Asking For A Word: Never.</summary>
      public static readonly SetupLine CompCompanionAudiencePacingNever = L("CompCompanionAudiencePacingNever", "No companion ever asks.");

      /// <summary>Companions Asking For A Word: Rarely.</summary>
      public static readonly SetupLine CompCompanionAudiencePacingRarely = L("CompCompanionAudiencePacingRarely", "About three weeks apart at least.");

      /// <summary>Companions Asking For A Word: Occasionally.</summary>
      public static readonly SetupLine CompCompanionAudiencePacingOccasionally = L("CompCompanionAudiencePacingOccasionally", "About two weeks apart at least (default).");

      /// <summary>Companions Asking For A Word: Often.</summary>
      public static readonly SetupLine CompCompanionAudiencePacingOften = L("CompCompanionAudiencePacingOften", "As often as once a week.");

      /// <summary>Self-Esteem Climb.</summary>
      public static readonly SetupLine CompSelfEsteemClimb = L("CompSelfEsteemClimb",
         "Self-Esteem Climb sets how hard a character's pride climbs once already high. At 0 every success counts in full. At 2, half way up a " +
         "victory counts a quarter, and near the top almost nothing. Higher is harder still.\n\n" +
         "Why change it: a player found almost everyone in his faction at 100 just by doing chores; a higher value keeps pride rare at the top. " +
         "2 is the default. Applies immediately.");

      /// <summary>Self-Esteem Climb: 0.</summary>
      public static readonly SetupLine CompSelfEsteemClimb0 = L("CompSelfEsteemClimb0", "Every success counts in full.");

      /// <summary>Self-Esteem Climb: 2.</summary>
      public static readonly SetupLine CompSelfEsteemClimb2 = L("CompSelfEsteemClimb2", "Pride slows as it rises (default).");

      /// <summary>Self-Esteem Climb: 4.</summary>
      public static readonly SetupLine CompSelfEsteemClimb4 = L("CompSelfEsteemClimb4", "The hardest climb.");

      /// <summary>Your Description Replaces The Game's.</summary>
      public static readonly SetupLine CompYourDescriptionReplaces = L("CompYourDescriptionReplaces",
         "Off by default: your own appearance note (written in the encyclopedia or with cr.appearance) is added after what the game shows of you. " +
         "On: your note alone is how characters see you.\n\n" +
         "Why turn it on: for a race or a look the game cannot show. Applies immediately.");

      /// <summary>Use custom traits.</summary>
      public static readonly SetupLine CompUseCustomTraits = L("CompUseCustomTraits",
         "Use custom traits applies the hand-authored personalities from ModuleData/character_overrides.json, replacing an authored character's five " +
         "vanilla traits.\n\n" +
         "Why turn it on: to play those characters with the personalities written in that file instead of the game's traits. Off by default. Edits to the file load " +
         "on the next campaign, or with cr.reload_lore.");

      /// <summary>Custom Folder Path.</summary>
      public static readonly SetupLine CompCustomFolderPath = L("CompCustomFolderPath",
         "Custom Folder Path is where your edited prompts and styles are read from. Blank means the mod's own ModuleData/Custom. A folder that does " +
         "not exist is ignored, and the mod's own is used.\n\n" +
         "Why change it: an absolute path keeps your edits outside the mod, so an update never wipes them (enter the path again after an update). " +
         "Applies on the next campaign or with cr.reload_lore.");
   }
}
