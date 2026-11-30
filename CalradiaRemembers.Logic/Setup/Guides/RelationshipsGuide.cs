// Code written by Gabriel Mailhot, 29/11/2026.
// The Relationships theme: how regard grows, love and its rivals, and what the realm demands or punishes. Every explanation
// comes from the setting's hint in CrSettings.cs, the player report or ruling above it, or the code that reads it.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>Regard, love, jealousy, crime and the realm's demands.</summary>
      public static OptionGuide Relationships => new() {
         Id = "relationships", Title = SetupText.RelTitle, Intro = SetupText.RelIntro,
         Options = new List<OptionSpec> {
            // source: hint CrSettings.cs:653; IntimacyPacingRules.cs:22-26; CompanionSecretAffectionPolicy.cs:37-39
            Choice("RelationshipWarmth", "Relationship Pacing", SetupText.RelRelationshipWarmth,
               Pick("RelationshipWarmth", "Grounded", "Grounded", SetupText.RelRelationshipWarmthGrounded),
               Pick("RelationshipWarmth", "Warm", "Warm", SetupText.RelRelationshipWarmthWarm),
               Pick("RelationshipWarmth", "Storyteller", "Storyteller", SetupText.RelRelationshipWarmthStoryteller)),
            // source: hint CrSettings.cs:102
            Number("MarriageRegardNeeded", "Marriage Regard Needed", SetupText.RelMarriageRegardNeeded, 10, 50,
               N(10, SetupText.RelMarriageRegardNeeded10), N(30, SetupText.RelMarriageRegardNeeded30), N(50, SetupText.RelMarriageRegardNeeded50)),
            // source: hint CrSettings.cs:109
            Number("RegardDecayDays", "Regard Warmth Cooldown (days)", SetupText.RelRegardDecayDays, 0, 30,
               N(0, SetupText.RelRegardDecayDays0), N(7, SetupText.RelRegardDecayDays7), N(30, SetupText.RelRegardDecayDays30)),
            // source: hint + CrSettings.cs:374 comment (tashmetu)
            Switch("ClanStandingWarmsFirstMeetings", "Clan standing warms first meetings", SetupText.RelClanStandingWarmsFirstMeetings),
            // source: hint + CrSettings.cs:382 comment (tashmetu)
            Switch("ShowSecretMemories", "Show secret memories", SetupText.RelShowSecretMemories),
            // source: hint CrSettings.cs:312
            Switch("EnableJealousy", "Enable Jealousy", SetupText.RelEnableJealousy),
            // source: hint CrSettings.cs:319
            Switch("EnableStolenLove", "Enable Stolen Love", SetupText.RelEnableStolenLove),
            // source: hint CrSettings.cs:326
            Switch("AllowKillingCharacters", "Allow killing characters", SetupText.RelAllowKillingCharacters),
            // source: hint + CrSettings.cs:333 comment (Gabriel 26/09, froggyluv 23/10)
            Switch("EnableArrests", "Arrests and outlaws", SetupText.RelEnableArrests),
            // source: hint + CrSettings.cs:345 comment (Fakade)
            Switch("JudgeMercenaryDepartures", "Mercenary departures are judged", SetupText.RelJudgeMercenaryDepartures),
            // source: hint + CrSettings.cs:353 comment (Maifailun, Gabriel 15/10)
            Switch("EnableWarDuty", "Vassal war duty", SetupText.RelEnableWarDuty),
            // source: hint CrSettings.cs:362
            NumberWhen(d => On(d, "EnableWarDuty"), "WarDutyWindowDays", "War duty window (days)", SetupText.RelWarDutyWindowDays, 10, 120,
               N(15, SetupText.RelWarDutyWindowDays15), N(30, SetupText.RelWarDutyWindowDays30), N(60, SetupText.RelWarDutyWindowDays60)),
            // source: hint CrSettings.cs:368
            NumberWhen(d => On(d, "EnableWarDuty"), "WarLevyScalePercent", "War levy scale (%)", SetupText.RelWarLevyScalePercent, 25, 400,
               N(50, SetupText.RelWarLevyScalePercent50), N(100, SetupText.RelWarLevyScalePercent100), N(200, SetupText.RelWarLevyScalePercent200))
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Relationships: title and button.</summary>
      public static readonly SetupLine RelTitle = L("RelTitle", "Relationships setup");

      /// <summary>Relationships: the opening window.</summary>
      public static readonly SetupLine RelIntro = L("RelIntro",
         "This guide covers how the people of Calradia come to like you: how fast their regard (how much they like you) grows, what " +
         "a marriage asks, and what your clan's standing brings. Then love and its rivals (jealousy, affairs), and the harder side: " +
         "killing, arrests, judged contracts and a vassal's war duty.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Relationship Pacing.</summary>
      public static readonly SetupLine RelRelationshipWarmth = L("RelRelationshipWarmth",
         "This sets how quickly friendship and love grow as you talk with people. It is a matter of taste, not difficulty: Grounded " +
         "keeps the core game's feel, Warm rewards good company, Storyteller puts roleplay first. A warmer choice also means a " +
         "character needs less regard before intimacy, and a companion confesses a secret fondness sooner. Insults cost the same in " +
         "all three.\n\n" +
         "Change it if bonds grow too slowly for the story you want to tell. Grounded is the default.");

      /// <summary>Relationship Pacing: Grounded.</summary>
      public static readonly SetupLine RelRelationshipWarmthGrounded = L("RelRelationshipWarmthGrounded", "The core game's feel; bonds are earned (default).");

      /// <summary>Relationship Pacing: Warm.</summary>
      public static readonly SetupLine RelRelationshipWarmthWarm = L("RelRelationshipWarmthWarm", "Good company is rewarded.");

      /// <summary>Relationship Pacing: Storyteller.</summary>
      public static readonly SetupLine RelRelationshipWarmthStoryteller = L("RelRelationshipWarmthStoryteller", "Roleplay first; bonds deepen most readily.");

      /// <summary>Marriage Regard Needed.</summary>
      public static readonly SetupLine RelMarriageRegardNeeded = L("RelMarriageRegardNeeded",
         "A lord or lady accepts a love-match marriage only once they like you this much. What counts is their own regard for you or " +
         "your clan's relation with them, whichever is higher. Their family's blessing can still open a match below this bar.\n\n" +
         "Change it if a love match feels too hard to win: a lower number makes it easier. 50 is the default, and also the highest " +
         "allowed. It applies at once.");

      /// <summary>Marriage Regard Needed: 10.</summary>
      public static readonly SetupLine RelMarriageRegardNeeded10 = L("RelMarriageRegardNeeded10", "The lowest bar: a little warmth is enough.");

      /// <summary>Marriage Regard Needed: 30.</summary>
      public static readonly SetupLine RelMarriageRegardNeeded30 = L("RelMarriageRegardNeeded30", "Lower than the default.");

      /// <summary>Marriage Regard Needed: 50.</summary>
      public static readonly SetupLine RelMarriageRegardNeeded50 = L("RelMarriageRegardNeeded50", "The usual bar (default).");

      /// <summary>Regard Warmth Cooldown.</summary>
      public static readonly SetupLine RelRegardDecayDays = L("RelRegardDecayDays",
         "Each point of regard takes one more warm moment to earn than the last, so a deep bond takes time. After this many days, " +
         "that extra cost drops back one step.\n\n" +
         "Change it if regard climbs too slowly or too fast. 0 turns this off: regard never gets harder to earn and rises as fast as you " +
         "earn it. A longer wait makes a deep bond slower to build. 7 is the default. It applies at once.");

      /// <summary>Regard Warmth Cooldown: 0.</summary>
      public static readonly SetupLine RelRegardDecayDays0 = L("RelRegardDecayDays0", "Off: regard never gets harder to earn.");

      /// <summary>Regard Warmth Cooldown: 7.</summary>
      public static readonly SetupLine RelRegardDecayDays7 = L("RelRegardDecayDays7",
         "The extra cost drops a step after a week (default).");

      /// <summary>Regard Warmth Cooldown: 30.</summary>
      public static readonly SetupLine RelRegardDecayDays30 = L("RelRegardDecayDays30", "The longest: deep bonds come slowly.");

      /// <summary>Clan standing warms first meetings.</summary>
      public static readonly SetupLine RelClanStandingWarmsFirstMeetings = L("RelClanStandingWarmsFirstMeetings",
         "When you next speak with someone whose clan already counts you a friend, they start out warmer toward you, once, up to " +
         "friendly regard. The rest you earn in person, and a past offence still stands. Off: regard starts from zero.\n\n" +
         "Turn it off if you want every bond earned face to face, whatever your clan's standing. It is on by default, so a lord does not " +
         "greet you as a near-stranger when his clan stands at +54 with you.");

      /// <summary>Show secret memories.</summary>
      public static readonly SetupLine RelShowSecretMemories = L("RelShowSecretMemories",
         "Other mods can give characters secrets, such as an affair or a hidden fondness. This lists them in the character's " +
         "Memories panel, marked secret.\n\n" +
         "It is off by default so you discover secrets in play, not by reading a panel: otherwise a wife's affair could show in her " +
         "lover's panel before it comes to light. Turn it on if you would rather see everything a character holds, spoilers and all.");

      /// <summary>Enable Jealousy.</summary>
      public static readonly SetupLine RelEnableJealousy = L("RelEnableJealousy",
         "Partners react when you favour or slight them, a partner you neglect for another can feel wronged, and agreements for an " +
         "open relationship matter. It makes the world richer. It is on by default.\n\n" +
         "Turn it off for a drama-free household: no jealousy of any kind, from any partner.");

      /// <summary>Enable Stolen Love.</summary>
      public static readonly SetupLine RelEnableStolenLove = L("RelEnableStolenLove",
         "Off, the default: a married character turns down an affair. On: you can seduce a married character, but only along a path " +
         "with conditions, true to their personality; an honourable or content one holds firm however high your standing. Explicit " +
         "content still follows Adult Content Level.\n\n" +
         "Turn it on if you want affairs with married characters in your story.");

      /// <summary>Allow killing characters.</summary>
      public static readonly SetupLine RelAllowKillingCharacters = L("RelAllowKillingCharacters",
         "Off, the default: in conversation you may rob or beat someone, but never kill them. On: you can try to kill, and it is " +
         "never certain; it depends on how you two compare and whether they are alone.\n\n" +
         "Turn it on for a darker campaign where a talk can end in blood. The world answers: it is a crime, you lose standing, and their " +
         "kin remember.");

      /// <summary>Arrests and outlaws.</summary>
      public static readonly SetupLine RelEnableArrests = L("RelEnableArrests",
         "If you are a vassal or a mercenary, a grave act brings a warrant: face your liege's council, or flee as an outlaw with a " +
         "price on your head. Robbing merchants in peacetime makes you a brigand. A ruler is never arrested.\n\n" +
         "Turn it on for a realm whose law has teeth. It is off by default because it can cost you your fiefs and put you at war. " +
         "Turning it off lifts every bounty and stops the hunters; a trial already under way still runs to its end.");

      /// <summary>Mercenary departures are judged.</summary>
      public static readonly SetupLine RelJudgeMercenaryDepartures = L("RelJudgeMercenaryDepartures",
         "When your mercenary contract ends, the realm's lords judge how you left. Leaving a losing war, or going over to its enemy, " +
         "costs their regard, and that fades over a year. Renewing a contract within days does not count as leaving. It is on by " +
         "default.\n\n" +
         "Turn it off if you want to sell your sword freely, without the lords holding it against you.");

      /// <summary>Vassal war duty.</summary>
      public static readonly SetupLine RelEnableWarDuty = L("RelEnableWarDuty",
         "If you are a sworn vassal (never a mercenary) and sit out the realm's war, the ruler summons you to answer for it. Then " +
         "you are asked for a levy in coin, or troops, horses or arms instead, and giving nothing may cost you a fief.\n\n" +
         "Turn it on for a liege who expects you to fight. It is off by default because it can cost you a fief. Your service is recorded " +
         "either way.");

      /// <summary>War duty window.</summary>
      public static readonly SetupLine RelWarDutyWindowDays = L("RelWarDutyWindowDays",
         "As a sworn vassal at war, you may go this many days without fighting for the realm (a battle, a siege, or a day in its " +
         "army) before the ruler calls you to account.\n\n" +
         "Change it if the summons comes too soon or too late: shorter, and the ruler calls you sooner; longer, and more days of war " +
         "pass first. Default 30.");

      /// <summary>War duty window: 15.</summary>
      public static readonly SetupLine RelWarDutyWindowDays15 = L("RelWarDutyWindowDays15", "The summons comes sooner.");

      /// <summary>War duty window: 30.</summary>
      public static readonly SetupLine RelWarDutyWindowDays30 = L("RelWarDutyWindowDays30", "The usual window (default).");

      /// <summary>War duty window: 60.</summary>
      public static readonly SetupLine RelWarDutyWindowDays60 = L("RelWarDutyWindowDays60", "More days before the summons.");

      /// <summary>War levy scale.</summary>
      public static readonly SetupLine RelWarLevyScalePercent = L("RelWarLevyScalePercent",
         "This makes the levy lighter or heavier: what a ruler asks of a vassal who did not fight. The levy grows with your clan " +
         "tier and the fiefs you hold, at most 10,000 per hand-over.\n\n" +
         "Change it if the levy feels too light or too heavy: lower is lighter, higher is heavier. 100 is the levy as designed.");

      /// <summary>War levy scale: 50.</summary>
      public static readonly SetupLine RelWarLevyScalePercent50 = L("RelWarLevyScalePercent50", "Half the designed levy.");

      /// <summary>War levy scale: 100.</summary>
      public static readonly SetupLine RelWarLevyScalePercent100 = L("RelWarLevyScalePercent100", "As designed (default).");

      /// <summary>War levy scale: 200.</summary>
      public static readonly SetupLine RelWarLevyScalePercent200 = L("RelWarLevyScalePercent200", "Twice the designed levy.");
   }
}
