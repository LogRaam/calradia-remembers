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
         "This guide covers how the world's lords come to you and what they do on their own: lords riding out to meet you, news, " +
         "edicts, the realms' strategy, raids, legends, hidden affairs, soldiers in battle, the council and quest rewards.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Lords Approaching You.</summary>
      public static readonly SetupLine WorldInterceptionPacing = L("WorldInterceptionPacing",
         "How often someone seeks you out for a word: a lord who rides out to you on the road, or, as you walk into a town, a lord " +
         "there or a notable with a trouble of their own ground (bandits near the town, a lair in its hills, a good its market lacks). " +
         "It sets two things together: the chance that someone asks (each day on the road, each time you enter a town), and how long " +
         "the same person waits before wanting another word. Never switches it off entirely.\n\n" +
         "Change it if you are stopped too often, or would like people to start conversations more. Occasionally is the default. With The " +
         "World's Initiative on, it also sets how many of its turns go to them.");

      /// <summary>Lords Approaching You: Never.</summary>
      public static readonly SetupLine WorldInterceptionPacingNever = L("WorldInterceptionPacingNever", "No one seeks you out: no lord rides out to you, no one asks for a word as you enter a town.");

      /// <summary>Lords Approaching You: Rarely.</summary>
      public static readonly SetupLine WorldInterceptionPacingRarely = L("WorldInterceptionPacingRarely", "10% a day or a visit, the same person waits 60 days.");

      /// <summary>Lords Approaching You: Occasionally.</summary>
      public static readonly SetupLine WorldInterceptionPacingOccasionally = L("WorldInterceptionPacingOccasionally",
         "25% a day or a visit, the same person waits 30 days (default).");

      /// <summary>Lords Approaching You: Often.</summary>
      public static readonly SetupLine WorldInterceptionPacingOften = L("WorldInterceptionPacingOften", "50% a day or a visit, the same person waits 15 days.");

      /// <summary>Lords Hold Their Course.</summary>
      public static readonly SetupLine WorldLordsHoldTheirCourse = L("WorldLordsHoldTheirCourse",
         "What a lord does on his way to speak with you. On: he keeps riding toward you until he reaches you, or gives up after a " +
         "few days. Off: as before 2.6.8, he may turn back to his own affairs and lose interest quickly.\n\n" +
         "Change it if lords give up too easily (keep it on), or if you prefer the old way where they gave up quickly (turn it off). It " +
         "is on by default and applies to the next chase.");

      /// <summary>NPCs Raise World News.</summary>
      public static readonly SetupLine WorldNpcsRaiseWorldNews = L("WorldNpcsRaiseWorldNews",
         "On: a character may stop you to ask what you make of distant news that does not involve you. Off: they approach you only " +
         "about something between the two of you. Talk of their own deeds and yours is allowed either way.\n\n" +
         "Turn it on if you want the world's news talked about. It is off by default because these stops grew tiresome: most such " +
         "characters had nothing of their own to say, and turning them down wasted play time.");

      /// <summary>Lords can ride in your party.</summary>
      public static readonly SetupLine WorldEnableRideWithMe = L("WorldEnableRideWithMe",
         "An idle lord or lady of another clan can agree to ride in your party for a while, keeping their own house.\n\n" +
         "It is on by default. Turn it off if you want only the escort, where their own party rides alongside yours. The console command " +
         "cr.retainer enable overrides it for the session.");

      /// <summary>Characters can add news to the world.</summary>
      public static readonly SetupLine WorldEnableNpcWorldClaims = L("WorldEnableNpcWorldClaims",
         "Characters sometimes invent things in conversation. Off: what they invent stays in that conversation. On: a blight, " +
         "brigands, a death or an omen they mention can become a real rumour that others may hear. Never numbers, money, or who " +
         "holds what: the game owns those.\n\n" +
         "Turn it on if you want what characters say to spread through the world. It is off by default.");

      /// <summary>Edicts of the world's lords.</summary>
      public static readonly SetupLine WorldEnableNpcEdicts = L("WorldEnableNpcEdicts",
         "Lords decree edicts on their own towns, and rulers on their realms, to answer a sore need such as hunger, unrest or " +
         "lawlessness. You hear of them as realm news.\n\n" +
         "Turn it on for a world whose lords act on their troubles. It is off by default, as it was in its first version. Your own " +
         "edicts work either way.");

      /// <summary>Lords play the realm's strategy.</summary>
      public static readonly SetupLine WorldEnableLordStrategy = L("WorldEnableLordStrategy",
         "When one realm grows far too strong, lords of the other realms put war, peace, alliances and calls to arms against it to " +
         "their realm's vote. They also plot against houses grown too strong, yours included.\n\n" +
         "Turn it on for lords who act on their house's and realm's ambition, knowing your own house can become their target. It is off " +
         "by default, as it was in its first version.");

      /// <summary>Friends May Spare Your Villages.</summary>
      public static readonly SetupLine WorldRaidRestraint = L("WorldRaidRestraint",
         "When a war sets a friend or relative against you, chance decides once whether they spare you: the closer they are to you, " +
         "the likelier they leave your villages alone.\n\n" +
         "It is on by default. Turn it off if you want every lord to raid as in the base game.");

      /// <summary>Legends.</summary>
      public static readonly SetupLine WorldLegends = L("WorldLegends",
         "A battle won against the odds, a siege held or a last stand can become a legend that characters tell in their own way, " +
         "yours included. At most one a season, not counting your own.\n\n" +
         "It is on by default. Turn it off if you want no new legends, and none told.");

      /// <summary>Hidden Affairs Among Lords.</summary>
      public static readonly SetupLine WorldHiddenAffairs = L("WorldHiddenAffairs",
         "Now and then a married lord takes a secret lover, a handful at most. Send a companion to spy on a lord to find out. A " +
         "discovered affair can be used or told to others.\n\n" +
         "It is on by default, and never happens with adult content Off. Turn it off if you want no new affairs in your world.");

      /// <summary>Women In The Ranks.</summary>
      public static readonly SetupLine WorldWomenInRanks = L("WorldWomenInRanks",
         "Some soldiers in battle are women: a quarter in Sturgia, Battania and the Khuzait, a tenth among the Nords and the " +
         "Southern Empire, none elsewhere. The shares are in women_in_ranks.json.\n\n" +
         "It is on by default. Turn it off if another mod already does this.");

      /// <summary>Enable Council.</summary>
      public static readonly SetupLine WorldEnableCouncil = L("WorldEnableCouncil",
         "You can call a council of companions, kin, clan lords, or a war council, from a town, castle or village menu, and from a " +
         "button on the campaign map while on land.\n\n" +
         "It is on by default. Turn it off to hide those entry points if you do not use councils. The console can still open one.");

      /// <summary>Council Voices.</summary>
      public static readonly SetupLine WorldCouncilVoices = L("WorldCouncilVoices",
         "How a new council speaks; you can switch it in the council window. One call for the table keeps the scene flowing " +
         "together, but the other members speak from little more than their name. One call per member gives each one their real " +
         "memories and regard, with one call to your AI each.\n\n" +
         "Change it if council members sound too alike: one call per member gives truer voices, but more calls and more waiting. One " +
         "call for the table is the default.");

      /// <summary>Council Voices: one call for the table.</summary>
      public static readonly SetupLine WorldCouncilVoicesTable = L("WorldCouncilVoicesTable",
         "One call, a scene that flows together (default).");

      /// <summary>Council Voices: one call per member.</summary>
      public static readonly SetupLine WorldCouncilVoicesMember = L("WorldCouncilVoicesMember",
         "Each member's real memories and regard, one call each.");

      /// <summary>Strategic Assessment (AI).</summary>
      public static readonly SetupLine WorldEnableStrategicAssessment = L("WorldEnableStrategicAssessment",
         "The advice shown in the Balance of Power window. On: your companion with the best Tactics writes it, or a soldier of your " +
         "warband if you have no companion, and the better their Tactics, the better the advice.\n\n" +
         "It is on by default. Turn it off for a plain summary with no call to your AI. You also get the plain summary when you are " +
         "alone.");

      /// <summary>Authored Quests (experimental).</summary>
      public static readonly SetupLine WorldAuthoredQuests = L("WorldAuthoredQuests",
         "Characters can ask your help with a written tale: a quest in several stages, like the wolf of the wood.\n\n" +
         "It is experimental and off by default. Turn it on to be offered these tales. Turned off, no new tale is offered; one already " +
         "under way goes on, and the console command cr.story_abandon sets it aside.");

      /// <summary>Allow Fief And Marriage Quest Rewards.</summary>
      public static readonly SetupLine WorldAllowFiefAndMarriageQuestRewards = L("WorldAllowFiefAndMarriageQuestRewards",
         "A lord can promise one of their own fiefs, or a marriage into their house, as a quest reward, given when you complete the " +
         "quest.\n\n" +
         "Off by default: lords never offer a fief or a marriage as payment for a task. Turn it on if you want such rewards. The promise " +
         "is then checked when made and again when paid, and either given for real or honestly scaled down.");
   }
}
