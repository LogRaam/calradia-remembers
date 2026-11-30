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
         "This guide goes through how the people of Calradia come to like you: how fast regard grows, what a marriage asks, and what your clan's " +
         "standing brings. Then love and its rivals (jealousy, affairs), and the harder side: killing, arrests, judged contracts and a vassal's war duty.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Relationship Pacing.</summary>
      public static readonly SetupLine RelRelationshipWarmth = L("RelRelationshipWarmth",
         "Relationship Pacing sets how relationships grow through conversation. It is a philosophy, not a difficulty: Grounded keeps the core game's " +
         "feel, Warm rewards good company, Storyteller is roleplay-first. It also lowers the regard a character asks before intimacy, and how soon a " +
         "companion dares confess a secret fondness. Insults cost the same everywhere.\n\n" +
         "Why change it: if bonds feel too slow for the story you want to tell. Grounded is the default.");

      /// <summary>Relationship Pacing: Grounded.</summary>
      public static readonly SetupLine RelRelationshipWarmthGrounded = L("RelRelationshipWarmthGrounded", "The core game's feel; bonds are earned (default).");

      /// <summary>Relationship Pacing: Warm.</summary>
      public static readonly SetupLine RelRelationshipWarmthWarm = L("RelRelationshipWarmthWarm", "Good company is rewarded.");

      /// <summary>Relationship Pacing: Storyteller.</summary>
      public static readonly SetupLine RelRelationshipWarmthStoryteller = L("RelRelationshipWarmthStoryteller", "Roleplay first; bonds deepen most readily.");

      /// <summary>Marriage Regard Needed.</summary>
      public static readonly SetupLine RelMarriageRegardNeeded = L("RelMarriageRegardNeeded",
         "Marriage Regard Needed is the regard a lord or lady must hold for you before accepting a love-match marriage: their personal regard or your " +
         "clan relation, whichever is higher. Their family's blessing can still open a match below it.\n\n" +
         "Why change it: to make a love match easier to win. 50 is the shipped bar, and also the highest allowed. Applies immediately.");

      /// <summary>Marriage Regard Needed: 10.</summary>
      public static readonly SetupLine RelMarriageRegardNeeded10 = L("RelMarriageRegardNeeded10", "The lowest bar: a little warmth is enough.");

      /// <summary>Marriage Regard Needed: 30.</summary>
      public static readonly SetupLine RelMarriageRegardNeeded30 = L("RelMarriageRegardNeeded30", "A lower bar than shipped.");

      /// <summary>Marriage Regard Needed: 50.</summary>
      public static readonly SetupLine RelMarriageRegardNeeded50 = L("RelMarriageRegardNeeded50", "The shipped bar (default).");

      /// <summary>Regard Warmth Cooldown.</summary>
      public static readonly SetupLine RelRegardDecayDays = L("RelRegardDecayDays",
         "Regard Warmth Cooldown is how long warmth settles before it can deepen again. Each point of regard costs one more warm moment than the " +
         "last, and a step relaxes after this many days.\n\n" +
         "Why change it: 0 turns it off, so warmth never gets dearer and regard climbs as fast as you earn it. A longer cooldown makes a deep bond " +
         "slower to build. 7 is the default. Applies immediately.");

      /// <summary>Regard Warmth Cooldown: 0.</summary>
      public static readonly SetupLine RelRegardDecayDays0 = L("RelRegardDecayDays0", "Off: warmth never gets dearer.");

      /// <summary>Regard Warmth Cooldown: 7.</summary>
      public static readonly SetupLine RelRegardDecayDays7 = L("RelRegardDecayDays7", "A step relaxes after a week (default).");

      /// <summary>Regard Warmth Cooldown: 30.</summary>
      public static readonly SetupLine RelRegardDecayDays30 = L("RelRegardDecayDays30", "The longest: deep bonds come slowly.");

      /// <summary>Clan standing warms first meetings.</summary>
      public static readonly SetupLine RelClanStandingWarmsFirstMeetings = L("RelClanStandingWarmsFirstMeetings",
         "When you next speak with someone whose clan already counts you a friend, they start warmer toward you, once, up to friendly regard; the " +
         "rest is earned in person. An offence stands. Off: regard starts from zero.\n\n" +
         "It came from a player whose lord met him as a near-stranger though his clan stood at +54 with him. On by default. Why turn it off: if you " +
         "want every bond earned face to face, whatever your clan's standing.");

      /// <summary>Show secret memories.</summary>
      public static readonly SetupLine RelShowSecretMemories = L("RelShowSecretMemories",
         "Show secret memories lists, in a character's Memories panel, the secrets other mods give them (an affair, a hidden fondness), marked secret.\n\n" +
         "It is off by default, so you learn them in play rather than by reading the panel: a player once read a wife's secret affair in her " +
         "lover's panel before it came to light. Why turn it on: if you would rather see everything a character holds, spoilers and all.");

      /// <summary>Enable Jealousy.</summary>
      public static readonly SetupLine RelEnableJealousy = L("RelEnableJealousy",
         "With Enable Jealousy on, partners react to being favoured or slighted, a neglected co-partner can feel wronged, and open-relationship pacts " +
         "matter. The world is richer for it. It is on by default.\n\n" +
         "Why turn it off: for a drama-free household, with no jealousy of any kind, from any partner.");

      /// <summary>Enable Stolen Love.</summary>
      public static readonly SetupLine RelEnableStolenLove = L("RelEnableStolenLove",
         "Off by default: a married character resists an affair. On: seducing a married character becomes a gated path true to their personality; an " +
         "honourable or content one holds firm however high your standing. Explicit content still follows Adult Content Level.\n\n" +
         "Why turn it on: if you want affairs with married characters to be part of your story.");

      /// <summary>Allow killing characters.</summary>
      public static readonly SetupLine RelAllowKillingCharacters = L("RelAllowKillingCharacters",
         "Off by default: in conversation you may rob or beat someone, never kill. On: a killing attempt becomes possible, never a formality; it " +
         "turns on how you compare and whether they are alone.\n\n" +
         "Why turn it on: for a darker campaign where a talk can end in blood. The world answers: a crime, lost standing, kin who remember.");

      /// <summary>Arrests and outlaws.</summary>
      public static readonly SetupLine RelEnableArrests = L("RelEnableArrests",
         "On: as a vassal or mercenary, a grave act brings a warrant: face your liege's council or flee as an outlaw with a price on your head. " +
         "Robbing merchants in peace makes you a brigand. A ruler is never arrested.\n\n" +
         "Why turn it on: for a realm whose law has teeth. It is off by default because it can cost you your fiefs and put you at war. Turning it off " +
         "lifts every bounty and stops the hunters; a trial already under way still runs to its end.");

      /// <summary>Mercenary departures are judged.</summary>
      public static readonly SetupLine RelJudgeMercenaryDepartures = L("RelJudgeMercenaryDepartures",
         "On by default: when a mercenary contract ends, the realm's lords judge it. Leaving a losing war, or going to its enemy, costs their regard, " +
         "which fades over a year. A contract renewed within days is no departure.\n\n" +
         "Why turn it off: a player asked for it, to sell your sword freely without the lords holding it against you.");

      /// <summary>Vassal war duty.</summary>
      public static readonly SetupLine RelEnableWarDuty = L("RelEnableWarDuty",
         "On: a sworn vassal (never a mercenary) who sits out the realm's war is summoned by the ruler to answer for it, then asked a levy in coin, " +
         "or troops, horses or arms instead, and may lose a fief by giving nothing.\n\n" +
         "Why turn it on: for a liege who expects you to fight. It is off by default because it can cost you a fief. Your service is recorded either way.");

      /// <summary>War duty window.</summary>
      public static readonly SetupLine RelWarDutyWindowDays = L("RelWarDutyWindowDays",
         "War duty window is how many days of war a sworn vassal may go without fighting for the realm (a battle, a siege, a day in its army) before " +
         "the ruler calls them to account.\n\n" +
         "Why change it: shorter, and the ruler calls you to account sooner; longer, and more days of war pass before the summons. Default 30.");

      /// <summary>War duty window: 15.</summary>
      public static readonly SetupLine RelWarDutyWindowDays15 = L("RelWarDutyWindowDays15", "The summons comes sooner.");

      /// <summary>War duty window: 30.</summary>
      public static readonly SetupLine RelWarDutyWindowDays30 = L("RelWarDutyWindowDays30", "As shipped (default).");

      /// <summary>War duty window: 60.</summary>
      public static readonly SetupLine RelWarDutyWindowDays60 = L("RelWarDutyWindowDays60", "More days before the summons.");

      /// <summary>War levy scale.</summary>
      public static readonly SetupLine RelWarLevyScalePercent = L("RelWarLevyScalePercent",
         "War levy scale scales the levy a ruler asks of a vassal who did not fight. The levy grows with clan tier and fiefs held, at most 10,000 " +
         "per hand-over.\n\n" +
         "Why change it: lower for a lighter levy, higher for a heavier one. 100 is as designed.");

      /// <summary>War levy scale: 50.</summary>
      public static readonly SetupLine RelWarLevyScalePercent50 = L("RelWarLevyScalePercent50", "Half the designed levy.");

      /// <summary>War levy scale: 100.</summary>
      public static readonly SetupLine RelWarLevyScalePercent100 = L("RelWarLevyScalePercent100", "As designed (default).");

      /// <summary>War levy scale: 200.</summary>
      public static readonly SetupLine RelWarLevyScalePercent200 = L("RelWarLevyScalePercent200", "Twice the designed levy.");
   }
}
