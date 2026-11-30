// Code written by Gabriel Mailhot, 29/11/2026.
// The Lords and the world theme (MCM group Content and Relationships): how lords come to the player, what the world does on its
// own, and the council. Every explanation comes from the setting's hint in CrSettings.cs, the report or ruling above it, or the code
// that reads it; the source is named above each setting.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>Lords on the road, the living world, and the council.</summary>
      public static OptionGuide World => new() {
         Id = "world", Title = SetupText.WorldTitle, Intro = SetupText.WorldIntro,
         Options = new List<OptionSpec> {
            // source: hint | InterceptionPacing.cs:44 (daily chance 0/10/25/50) | InterceptionPacing.cs:62 (cooldown 60/30/15)
            Choice("InterceptionPacing", "Lords Approaching You", SetupText.WorldInterceptionPacing,
               Pick("InterceptionPacing", "Never", "Never", SetupText.WorldInterceptionPacingNever),
               Pick("InterceptionPacing", "Rarely", "Rarely", SetupText.WorldInterceptionPacingRarely),
               Pick("InterceptionPacing", "Occasionally", "Occasionally", SetupText.WorldInterceptionPacingOccasionally),
               Pick("InterceptionPacing", "Often", "Often", SetupText.WorldInterceptionPacingOften)),
            // source: hint | CrSettings.cs:743 comment (Fakade, Lordfadooboo)
            Switch("LordsHoldTheirCourse", "Lords Hold Their Course", SetupText.WorldLordsHoldTheirCourse, d => !Is(d, "InterceptionPacing", "Never")),
            // source: hint | CrSettings.cs:677 comment (Kilju101, Lordfadooboo, fkasad)
            Switch("NpcsRaiseWorldNews", "NPCs Raise World News", SetupText.WorldNpcsRaiseWorldNews),
            // source: hint
            Switch("EnableRideWithMe", "Lords can ride in your party", SetupText.WorldEnableRideWithMe),
            // source: hint
            Switch("EnableNpcWorldClaims", "Characters can add news to the world", SetupText.WorldEnableNpcWorldClaims),
            // source: hint | CrSettings.cs:389 comment (Gabriel, off for the first build)
            Switch("EnableNpcEdicts", "Edicts of the world's lords", SetupText.WorldEnableNpcEdicts),
            // source: hint | CrSettings.cs:396 comment (Gabriel, off for the first build)
            Switch("EnableLordStrategy", "Lords play the realm's strategy", SetupText.WorldEnableLordStrategy),
            // source: hint
            Switch("RaidRestraint", "Friends May Spare Your Villages", SetupText.WorldRaidRestraint),
            // source: hint
            Switch("Legends", "Legends", SetupText.WorldLegends),
            // source: hint
            Switch("HiddenAffairs", "Hidden Affairs Among Lords", SetupText.WorldHiddenAffairs),
            // source: hint | CrSettings.cs:931 comment (Gabriel)
            Switch("WomenInRanks", "Women In The Ranks", SetupText.WorldWomenInRanks),
            // source: hint
            Switch("EnableCouncil", "Enable Council", SetupText.WorldEnableCouncil),
            // source: hint | ChatViewModel.ActivateCouncil reads it (docs/maps/settings.md); the console still opens a council with Enable Council off, so no dependency
            Choice("CouncilVoices", "Council Voices", SetupText.WorldCouncilVoices,
               Pick("CouncilVoices", "OneCallForTheTable", "One call for the table", SetupText.WorldCouncilVoicesTable),
               Pick("CouncilVoices", "OneCallPerMember", "One call per member", SetupText.WorldCouncilVoicesMember)),
            // source: hint | BalanceOfPowerManager.cs:45 (filled when the Balance of Power opens, not the council) | StrategicAssessmentService.cs:59
            Switch("EnableStrategicAssessment", "Strategic Assessment (AI)", SetupText.WorldEnableStrategicAssessment),
            // source: hint | CrSettings.cs:736 comment (shipped off, marked experimental)
            Switch("AuthoredQuests", "Authored Quests (experimental)", SetupText.WorldAuthoredQuests),
            // source: hint | CrSettings.cs:830 comment (the Caladog case)
            Switch("AllowFiefAndMarriageQuestRewards", "Allow Fief And Marriage Quest Rewards", SetupText.WorldAllowFiefAndMarriageQuestRewards)
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Lords and the world: title and button.</summary>
      public static readonly SetupLine WorldTitle = L("WorldTitle", "Lords and the world setup");

      /// <summary>Lords and the world: the opening window.</summary>
      public static readonly SetupLine WorldIntro = L("WorldIntro",
         "This guide goes through how the world's lords come to you and what they do on their own: lords riding out to meet you, news, edicts, " +
         "the realms' strategy, raids, legends, hidden affairs, soldiers in battle, the council and quest rewards.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Lords Approaching You.</summary>
      public static readonly SetupLine WorldInterceptionPacing = L("WorldInterceptionPacing",
         "Lords Approaching You sets how often a lord rides out to have a word with you on the road. It moves two things together: the daily chance " +
         "that a lord sets out, and how long the same lord waits before wanting another word. Never switches it off entirely.\n\n" +
         "Why change it: some evenings you want lords to start conversations, other evenings you do not want to be stopped. Occasionally is the " +
         "shipped feel. With The World's Initiative on, it sets how much of its turns lords get.");

      /// <summary>Lords Approaching You: Never.</summary>
      public static readonly SetupLine WorldInterceptionPacingNever = L("WorldInterceptionPacingNever", "No lord rides out to you; the road is yours.");

      /// <summary>Lords Approaching You: Rarely.</summary>
      public static readonly SetupLine WorldInterceptionPacingRarely = L("WorldInterceptionPacingRarely", "10% a day, the same lord waits 60 days.");

      /// <summary>Lords Approaching You: Occasionally.</summary>
      public static readonly SetupLine WorldInterceptionPacingOccasionally = L("WorldInterceptionPacingOccasionally",
         "25% a day, the same lord waits 30 days (default).");

      /// <summary>Lords Approaching You: Often.</summary>
      public static readonly SetupLine WorldInterceptionPacingOften = L("WorldInterceptionPacingOften", "50% a day, the same lord waits 15 days.");

      /// <summary>Lords Hold Their Course.</summary>
      public static readonly SetupLine WorldLordsHoldTheirCourse = L("WorldLordsHoldTheirCourse",
         "Lords Hold Their Course decides what a lord riding out to speak with you does on the way. On: he holds his course until he reaches you, " +
         "or gives up after a few days. Off: as before 2.6.8, he may turn back to his own affairs and lose interest quickly.\n\n" +
         "Why change it: players asked for both. One wanted lords to keep coming once they set out; another liked the old way, where they gave up " +
         "quickly. It is on by default and applies to the next chase.");

      /// <summary>NPCs Raise World News.</summary>
      public static readonly SetupLine WorldNpcsRaiseWorldNews = L("WorldNpcsRaiseWorldNews",
         "NPCs Raise World News decides whether a character may stop you to ask what you make of distant news that does not involve you. Off: an NPC " +
         "approaches you only about something between the two of you. Their own deeds and yours are always allowed either way.\n\n" +
         "It is off by default because three players found these stops tiresome: most such characters had nothing of their own to say, and " +
         "declining them wasted play time. Why turn it on: if you want the world's news talked about.");

      /// <summary>Lords can ride in your party.</summary>
      public static readonly SetupLine WorldEnableRideWithMe = L("WorldEnableRideWithMe",
         "Lords can ride in your party lets an idle lord or lady of another clan agree to ride in your party for a time, keeping their own house.\n\n" +
         "It is on by default. Why turn it off: if you want only the escort, where their own party rides alongside yours. The console command " +
         "cr.retainer enable overrides it for the session.");

      /// <summary>Characters can add news to the world.</summary>
      public static readonly SetupLine WorldEnableNpcWorldClaims = L("WorldEnableNpcWorldClaims",
         "Characters can add news to the world decides what happens to something a character invents in conversation. Off: it stays in that " +
         "conversation. On: a blight, brigands, a death or an omen they mention can become a real rumour that others may hear. Never numbers, " +
         "money, or who holds what: the game owns those.\n\n" +
         "Why turn it on: to let what characters say spread through the world. It is off by default.");

      /// <summary>Edicts of the world's lords.</summary>
      public static readonly SetupLine WorldEnableNpcEdicts = L("WorldEnableNpcEdicts",
         "Edicts of the world's lords lets the lords decree edicts on their own towns, and rulers on their realms, to answer a sore need such as " +
         "hunger, unrest or lawlessness. You hear of them as realm news.\n\n" +
         "Why turn it on: for a world whose lords act on their troubles. It is off by default, as it was in its first build. Your own edicts work " +
         "either way.");

      /// <summary>Lords play the realm's strategy.</summary>
      public static readonly SetupLine WorldEnableLordStrategy = L("WorldEnableLordStrategy",
         "Lords play the realm's strategy: when one realm grows far too strong, lords of the other realms put war, peace, alliances and calls to " +
         "arms against it to their realm's vote, and plot against houses grown too strong, yours included.\n\n" +
         "Why turn it on: for lords who act on their house's and realm's ambition. Know that your own house can become their target. It is off by " +
         "default, as it was in its first build.");

      /// <summary>Friends May Spare Your Villages.</summary>
      public static readonly SetupLine WorldRaidRestraint = L("WorldRaidRestraint",
         "Friends May Spare Your Villages: when a war sets a friend or relative against you, they draw once. The closer they are, the likelier they " +
         "leave your villages alone.\n\n" +
         "It is on by default. Why turn it off: if you want every lord to raid as in the base game.");

      /// <summary>Legends.</summary>
      public static readonly SetupLine WorldLegends = L("WorldLegends",
         "Legends: a battle won against the odds, a siege held or a last stand can become a legend that characters tell in their own way, yours " +
         "included. At most one a season, your own excepted.\n\n" +
         "It is on by default. Why turn it off: if you want no new legend, and none told.");

      /// <summary>Hidden Affairs Among Lords.</summary>
      public static readonly SetupLine WorldHiddenAffairs = L("WorldHiddenAffairs",
         "Hidden Affairs Among Lords: now and then a married lord takes a hidden lover, a handful at most. Send a companion to spy on a lord to find " +
         "out. A found affair can be used or told.\n\n" +
         "It is on by default, and never happens with adult content Off. Why turn it off: if you want no new affair in your world.");

      /// <summary>Women In The Ranks.</summary>
      public static readonly SetupLine WorldWomenInRanks = L("WorldWomenInRanks",
         "Women In The Ranks makes some soldiers in battle women: a quarter in Sturgia, Battania and the Khuzait, a tenth among the Nords and the " +
         "Southern Empire, none elsewhere. The shares are in women_in_ranks.json.\n\n" +
         "It is on by default. Why turn it off: if another mod already does this.");

      /// <summary>Enable Council.</summary>
      public static readonly SetupLine WorldEnableCouncil = L("WorldEnableCouncil",
         "Enable Council lets you convene a council of companions, kin, clan lords or a war council, from a town, castle or village menu, and from " +
         "a button on the campaign map while on land.\n\n" +
         "It is on by default. Why turn it off: to hide those entry points if you do not use councils. The console can still open one.");

      /// <summary>Council Voices.</summary>
      public static readonly SetupLine WorldCouncilVoices = L("WorldCouncilVoices",
         "Council Voices sets how a new council is voiced; you can flip it in the council window. One call for the table keeps the scene cohesive, " +
         "but voices the others from little more than a name. One call per member gives each their real memory and regard, at a round-trip " +
         "apiece.\n\n" +
         "Why change it: one call per member for truer voices, at more model calls and more waiting. One call for the table is the default.");

      /// <summary>Council Voices: one call for the table.</summary>
      public static readonly SetupLine WorldCouncilVoicesTable = L("WorldCouncilVoicesTable", "A cohesive scene in one call (default).");

      /// <summary>Council Voices: one call per member.</summary>
      public static readonly SetupLine WorldCouncilVoicesMember = L("WorldCouncilVoicesMember", "Each member's real memory and regard, one call each.");

      /// <summary>Strategic Assessment (AI).</summary>
      public static readonly SetupLine WorldEnableStrategicAssessment = L("WorldEnableStrategicAssessment",
         "Strategic Assessment (AI) is the counsel shown in the Balance of Power window. On: it is written by your highest-Tactics companion, or a " +
         "warband soldier if you have none, and the sharper their Tactics the better the counsel.\n\n" +
         "It is on by default. Why turn it off: to get a plain summary with no AI call. You also get the plain summary when you are alone.");

      /// <summary>Authored Quests (experimental).</summary>
      public static readonly SetupLine WorldAuthoredQuests = L("WorldAuthoredQuests",
         "Authored Quests lets characters ask your help with a written tale: a quest in several stages, like the wolf of the wood.\n\n" +
         "It is experimental and off by default. Why turn it on: to be offered these tales. Turned off, no new tale is offered; one under way goes " +
         "on, and cr.story_abandon sets it aside.");

      /// <summary>Allow Fief And Marriage Quest Rewards.</summary>
      public static readonly SetupLine WorldAllowFiefAndMarriageQuestRewards = L("WorldAllowFiefAndMarriageQuestRewards",
         "Allow Fief And Marriage Quest Rewards lets a lord promise one of their own fiefs, or a marriage into their house, as a quest reward, " +
         "delivered when you complete it.\n\n" +
         "Off by default, lords never offer a fief or a marriage as the price of a task. Why turn it on: if you want such rewards; the promise is " +
         "then checked when given and again at payout, and delivered for real or honestly scaled down.");
   }
}
