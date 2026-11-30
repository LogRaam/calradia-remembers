// Code written by Gabriel Mailhot, 29/11/2026.
// The World's Initiative theme (MCM group The World's Initiative). The explanations come from the hints, Gabriel's ruling above
// the group in CrSettings.cs, and the rule that reads them (WorldInitiativePolicy, its presets, ModSettings.WorldInitiative).

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>How often, and in what order, the world comes to the player unasked.</summary>
      public static OptionGuide Initiative => new() {
         Id = "initiative", Title = SetupText.InitTitle, Intro = SetupText.InitIntro,
         // With the pace Off nothing after it does anything (WorldInitiativeBehavior.cs:154), so nothing after it is asked.
         Options = AfterFirstOnlyWhen(d => !Is(d, "WorldInitiativePace", "Off"), new List<OptionSpec> {
            // source: hint | CrSettings.cs:938 comment | WorldInitiativePolicy.cs:44-54 (presets) | WorldInitiativeBehavior.cs:154 (Off)
            Choice("WorldInitiativePace", "How Often the World Comes to You", SetupText.InitWorldInitiativePace,
               Pick("WorldInitiativePace", "Off", "Off", SetupText.InitWorldInitiativePaceOff),
               Pick("WorldInitiativePace", "Rarely", "Rarely", SetupText.InitWorldInitiativePaceRarely),
               Pick("WorldInitiativePace", "Occasionally", "Occasionally", SetupText.InitWorldInitiativePaceOccasionally),
               Pick("WorldInitiativePace", "Often", "Often", SetupText.InitWorldInitiativePaceOften),
               Pick("WorldInitiativePace", "Custom", "Custom", SetupText.InitWorldInitiativePaceCustom)),
            // source: hint | WorldInitiativePolicy.cs:102 | WorldInitiativePolicy.cs:51 (Often allows 2)
            NumberWhen(d => Is(d, "WorldInitiativePace", "Custom"), "InitiativeAtOnce", "At Once (Custom)", SetupText.InitInitiativeAtOnce, 1, 3,
               N(1, SetupText.InitInitiativeAtOnce1),
               N(2, SetupText.InitInitiativeAtOnce2),
               N(3, SetupText.InitInitiativeAtOnce3)),
            // source: hint | WorldInitiativePolicy.cs:117-118 | WorldInitiativePolicy.cs:49-51 (presets)
            NumberWhen(d => Is(d, "WorldInitiativePace", "Custom"), "InitiativePerWindow", "Interruptions per Window (Custom)", SetupText.InitInitiativePerWindow, 1, 10,
               N(2, SetupText.InitInitiativePerWindow2),
               N(3, SetupText.InitInitiativePerWindow3),
               N(5, SetupText.InitInitiativePerWindow5)),
            // source: hint | WorldInitiativePolicy.cs:117 | WorldInitiativePolicy.cs:140 (variety counts over the window too) | WorldInitiativePolicy.cs:49 (Rarely 10)
            NumberWhen(d => Is(d, "WorldInitiativePace", "Custom"), "InitiativeWindowDays", "Window (days, Custom)", SetupText.InitInitiativeWindowDays, 1, 30,
               N(7, SetupText.InitInitiativeWindowDays7),
               N(10, SetupText.InitInitiativeWindowDays10)),
            // source: hint | WorldInitiativePolicy.cs:106 | WorldInitiativePolicy.cs:49-51 (presets)
            NumberWhen(d => Is(d, "WorldInitiativePace", "Custom"), "InitiativeGapHours", "Time Between Two (hours, Custom)", SetupText.InitInitiativeGapHours, 0, 72,
               N(6, SetupText.InitInitiativeGapHours6),
               N(12, SetupText.InitInitiativeGapHours12),
               N(36, SetupText.InitInitiativeGapHours36)),
            // source: hint | WorldInitiativeModel.cs:163 (settling: arriving in a town, a battle or a scene) | WorldInitiativePolicy.cs:49-51 (presets)
            NumberWhen(d => Is(d, "WorldInitiativePace", "Custom"), "InitiativeSettlingHours", "Settling Delay (hours, Custom)", SetupText.InitInitiativeSettlingHours, 0, 24,
               N(1, SetupText.InitInitiativeSettlingHours1),
               N(2, SetupText.InitInitiativeSettlingHours2),
               N(4, SetupText.InitInitiativeSettlingHours4)),
            // source: hint | WorldInitiativePolicy.cs:103 | WorldInitiativePolicy.cs:49-51 (presets)
            NumberWhen(d => Is(d, "WorldInitiativePace", "Custom"), "InitiativeQuietHours", "Quiet After Your Own Talk (hours, Custom)", SetupText.InitInitiativeQuietHours, 0, 96,
               N(12, SetupText.InitInitiativeQuietHours12),
               N(24, SetupText.InitInitiativeQuietHours24),
               N(48, SetupText.InitInitiativeQuietHours48)),
            // source: hint | WorldInitiativePolicy.cs:139-140, 179-184 (x0.75, x0.5, x0.25 within the window)
            Choice("InitiativeVariety", "Variety", SetupText.InitInitiativeVariety,
               Pick("InitiativeVariety", "Low", "Low", SetupText.InitInitiativeVarietyLow),
               Pick("InitiativeVariety", "Normal", "Normal", SetupText.InitInitiativeVarietyNormal),
               Pick("InitiativeVariety", "Strong", "Strong", SetupText.InitInitiativeVarietyStrong)),
            // source: hint | WorldInitiativePolicy.cs:82
            Number("InitiativeExpireDays", "Requests Expire After (days)", SetupText.InitInitiativeExpireDays, 1, 30,
               N(5, SetupText.InitInitiativeExpireDays5),
               N(10, SetupText.InitInitiativeExpireDays10),
               N(20, SetupText.InitInitiativeExpireDays20)),
            // source: hint | WorldInitiativePolicy.cs:58-66 | WorldInitiativeModel.cs:93 (a letter waits in the book)
            Choice("InitiativeLettersCountAs", "Letters Count As", SetupText.InitInitiativeLettersCountAs,
               Pick("InitiativeLettersCountAs", "AFullInterruption", "A Full Interruption", SetupText.InitInitiativeLettersCountAsAFullInterruption),
               Pick("InitiativeLettersCountAs", "Half", "Half", SetupText.InitInitiativeLettersCountAsHalf),
               Pick("InitiativeLettersCountAs", "Nothing", "Nothing", SetupText.InitInitiativeLettersCountAsNothing)),
            // source: hint | WorldInitiativePolicy.cs:96-100 | CrSettings.cs:938 comment
            Switch("InitiativeUrgentWait", "Urgent Matters Wait Their Turn", SetupText.InitInitiativeUrgentWait),
            // source: hint | WorldInitiativePolicy.cs:88, 108-115, 130-137 | ModSettings.cs:467 + InitiativeDials.cs:17-22 (Lords Approaching You)
            Number("InitiativeWeightLords", "Weight: Lords (%)", SetupText.InitInitiativeWeightLords, 0, 200,
               N(0, SetupText.InitInitiativeWeightLords0),
               N(50, SetupText.InitInitiativeWeightLords50),
               N(100, SetupText.InitInitiativeWeightLords100),
               N(200, SetupText.InitInitiativeWeightLords200)),
            // source: hint | WorldInitiativePolicy.cs:88, 130-137 | ModSettings.cs:468 + InitiativeDials.cs:25-30 (Companions Asking For A Word)
            Number("InitiativeWeightCompanions", "Weight: Companions (%)", SetupText.InitInitiativeWeightCompanions, 0, 200,
               N(0, SetupText.InitInitiativeWeightCompanions0),
               N(50, SetupText.InitInitiativeWeightCompanions50),
               N(100, SetupText.InitInitiativeWeightCompanions100),
               N(200, SetupText.InitInitiativeWeightCompanions200)),
            // source: hint | WorldInitiativeModel.cs:29 (an unhappy wife who has something to say) | WorldInitiativePolicy.cs:88, 130-137
            Number("InitiativeWeightHousehold", "Weight: Household (%)", SetupText.InitInitiativeWeightHousehold, 0, 200,
               N(0, SetupText.InitInitiativeWeightHousehold0),
               N(50, SetupText.InitInitiativeWeightHousehold50),
               N(100, SetupText.InitInitiativeWeightHousehold100),
               N(200, SetupText.InitInitiativeWeightHousehold200)),
            // source: hint | WorldInitiativePolicy.cs:88, 130-137
            Number("InitiativeWeightTales", "Weight: Tales (%)", SetupText.InitInitiativeWeightTales, 0, 200,
               N(0, SetupText.InitInitiativeWeightTales0),
               N(50, SetupText.InitInitiativeWeightTales50),
               N(100, SetupText.InitInitiativeWeightTales100),
               N(200, SetupText.InitInitiativeWeightTales200)),
            // source: hint | WorldInitiativeModel.cs:38 | WorldInitiativePolicy.cs:84-88 (urgent matters never switched off by a weight)
            Number("InitiativeWeightWarAndLaw", "Weight: War and Law (%)", SetupText.InitInitiativeWeightWarAndLaw, 0, 200,
               N(0, SetupText.InitInitiativeWeightWarAndLaw0),
               N(50, SetupText.InitInitiativeWeightWarAndLaw50),
               N(100, SetupText.InitInitiativeWeightWarAndLaw100),
               N(200, SetupText.InitInitiativeWeightWarAndLaw200)),
            // source: hint | WorldInitiativePolicy.cs:88, 130-137
            Number("InitiativeWeightAims", "Weight: Lords' Aims (%)", SetupText.InitInitiativeWeightAims, 0, 200,
               N(0, SetupText.InitInitiativeWeightAims0),
               N(50, SetupText.InitInitiativeWeightAims50),
               N(100, SetupText.InitInitiativeWeightAims100),
               N(200, SetupText.InitInitiativeWeightAims200))
         })
      };
   }

   public static partial class SetupText
   {
      /// <summary>Initiative: title and button.</summary>
      public static readonly SetupLine InitTitle = L("InitTitle", "The world's initiative setup");

      /// <summary>Initiative: the opening window.</summary>
      public static readonly SetupLine InitIntro = L("InitIntro",
         "This guide sets how often the world comes to you without being asked: lords who want a word or ride out after you, companions, your spouse " +
         "and kin, written tales, war and the law, and lords with a plan of their own.\n\n" +
         "A single conductor decides whose turn it is, so you can keep playing and are not pulled into a conversation too often. You choose its pace, " +
         "and how much room each kind gets.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>How Often the World Comes to You.</summary>
      public static readonly SetupLine InitWorldInitiativePace = L("InitWorldInitiativePace",
         "This sets how often characters and events come to you on their own. Rarely, Occasionally and Often fill in every timing for you; Custom lets " +
         "you set each timing yourself in the next windows. The default is Occasionally.\n\n" +
         "Change it if you are interrupted too often, or not often enough.\n\n" +
         "Off removes the conductor: each system paces itself as before, and the settings after this one do nothing.");

      /// <summary>Pace: Off.</summary>
      public static readonly SetupLine InitWorldInitiativePaceOff = L("InitWorldInitiativePaceOff", "No conductor: each system paces itself.");

      /// <summary>Pace: Rarely.</summary>
      public static readonly SetupLine InitWorldInitiativePaceRarely = L("InitWorldInitiativePaceRarely",
         "Up to 2 turns in 10 days, 36 hours apart, none for 48 hours after a talk you started.");

      /// <summary>Pace: Occasionally.</summary>
      public static readonly SetupLine InitWorldInitiativePaceOccasionally = L("InitWorldInitiativePaceOccasionally",
         "(default) Up to 3 turns in 7 days, 12 hours apart, none for 24 hours after a talk you started.");

      /// <summary>Pace: Often.</summary>
      public static readonly SetupLine InitWorldInitiativePaceOften = L("InitWorldInitiativePaceOften",
         "Up to 5 turns in 7 days, 6 hours apart, none for 12 hours after a talk you started, two at once.");

      /// <summary>Pace: Custom.</summary>
      public static readonly SetupLine InitWorldInitiativePaceCustom = L("InitWorldInitiativePaceCustom", "You set each timing in the next windows.");

      /// <summary>At Once (Custom).</summary>
      public static readonly SetupLine InitInitiativeAtOnce = L("InitInitiativeAtOnce",
         "How many matters may be waiting for you at the same time, for example a lord riding after you and someone asking for a word in town. The " +
         "default is 1; Often uses 2.\n\n" +
         "Change it if you do not mind two matters waiting together.\n\n" +
         "Used only with the Custom pace.");

      /// <summary>At Once: 1.</summary>
      public static readonly SetupLine InitInitiativeAtOnce1 = L("InitInitiativeAtOnce1", "(default) One at a time.");

      /// <summary>At Once: 2.</summary>
      public static readonly SetupLine InitInitiativeAtOnce2 = L("InitInitiativeAtOnce2", "Two at once, as Often does.");

      /// <summary>At Once: 3.</summary>
      public static readonly SetupLine InitInitiativeAtOnce3 = L("InitInitiativeAtOnce3", "The most the menu allows.");

      /// <summary>Interruptions per Window (Custom).</summary>
      public static readonly SetupLine InitInitiativePerWindow = L("InitInitiativePerWindow",
         "This is the main count: how many times the world may come to you within the span of days set in the next window. The default is 3.\n\n" +
         "Change it if you get too many interruptions (lower it) or want a busier world (raise it).\n\n" +
         "A letter that asks for a turn counts as you choose further down. Used only with the Custom pace.");

      /// <summary>Interruptions per Window: 2.</summary>
      public static readonly SetupLine InitInitiativePerWindow2 = L("InitInitiativePerWindow2", "Fewer, as Rarely does.");

      /// <summary>Interruptions per Window: 3.</summary>
      public static readonly SetupLine InitInitiativePerWindow3 = L("InitInitiativePerWindow3", "(default) As Occasionally does.");

      /// <summary>Interruptions per Window: 5.</summary>
      public static readonly SetupLine InitInitiativePerWindow5 = L("InitInitiativePerWindow5", "More, as Often does.");

      /// <summary>Window (days, Custom).</summary>
      public static readonly SetupLine InitInitiativeWindowDays = L("InitInitiativeWindowDays",
         "The number of game days the interruptions above are counted over. Variety, further down, also looks back over these days. The default is 7.\n\n" +
         "Change it if you want the same number of interruptions spread more thinly: a longer span spaces them out.\n\n" +
         "Used only with the Custom pace.");

      /// <summary>Window: 7.</summary>
      public static readonly SetupLine InitInitiativeWindowDays7 = L("InitInitiativeWindowDays7", "(default) A week.");

      /// <summary>Window: 10.</summary>
      public static readonly SetupLine InitInitiativeWindowDays10 = L("InitInitiativeWindowDays10", "Ten days, as Rarely does.");

      /// <summary>Time Between Two (hours, Custom).</summary>
      public static readonly SetupLine InitInitiativeGapHours = L("InitInitiativeGapHours",
         "The shortest time, in game hours, between two interruptions. The default is 12.\n\n" +
         "Change it if two come too close together (raise it), or if you do not mind them back to back (lower it).\n\n" +
         "Used only with the Custom pace.");

      /// <summary>Time Between Two: 6.</summary>
      public static readonly SetupLine InitInitiativeGapHours6 = L("InitInitiativeGapHours6", "Close together, as Often does.");

      /// <summary>Time Between Two: 12.</summary>
      public static readonly SetupLine InitInitiativeGapHours12 = L("InitInitiativeGapHours12", "(default) Half a day.");

      /// <summary>Time Between Two: 36.</summary>
      public static readonly SetupLine InitInitiativeGapHours36 = L("InitInitiativeGapHours36", "A day and a half, as Rarely does.");

      /// <summary>Settling Delay (hours, Custom).</summary>
      public static readonly SetupLine InitInitiativeSettlingHours = L("InitInitiativeSettlingHours",
         "After a battle or a conversation ends, the world waits this many game hours before it comes to you. The default is 2.\n\n" +
         "Change it if you want more breathing room after a fight or a talk: raise it.\n\n" +
         "Used only with the Custom pace.");

      /// <summary>Settling Delay: 1.</summary>
      public static readonly SetupLine InitInitiativeSettlingHours1 = L("InitInitiativeSettlingHours1", "One hour, as Often does.");

      /// <summary>Settling Delay: 2.</summary>
      public static readonly SetupLine InitInitiativeSettlingHours2 = L("InitInitiativeSettlingHours2", "(default) Two hours.");

      /// <summary>Settling Delay: 4.</summary>
      public static readonly SetupLine InitInitiativeSettlingHours4 = L("InitInitiativeSettlingHours4", "Four hours, as Rarely does.");

      /// <summary>Quiet After Your Own Talk (hours, Custom).</summary>
      public static readonly SetupLine InitInitiativeQuietHours = L("InitInitiativeQuietHours",
         "After a conversation you started yourself, the world leaves you alone for this many game hours. The default is 24.\n\n" +
         "Change it if you talk to many characters yourself and want the world to hold back meanwhile: raise it.\n\n" +
         "Used only with the Custom pace.");

      /// <summary>Quiet After Your Own Talk: 12.</summary>
      public static readonly SetupLine InitInitiativeQuietHours12 = L("InitInitiativeQuietHours12", "Half a day, as Often does.");

      /// <summary>Quiet After Your Own Talk: 24.</summary>
      public static readonly SetupLine InitInitiativeQuietHours24 = L("InitInitiativeQuietHours24", "(default) A day.");

      /// <summary>Quiet After Your Own Talk: 48.</summary>
      public static readonly SetupLine InitInitiativeQuietHours48 = L("InitInitiativeQuietHours48", "Two days, as Rarely does.");

      /// <summary>Variety.</summary>
      public static readonly SetupLine InitInitiativeVariety = L("InitInitiativeVariety",
         "When one kind has just come to you, it steps back so the others get their turn. Over the counting span of days, its chance in the draw is " +
         "cut by a quarter on Low, by half on Normal, by three quarters on Strong. The world's urgent matters are not affected. The default is Normal.\n\n" +
         "Change it if one kind keeps crowding out the rest (Strong), or if you do not mind the same kind twice (Low).");

      /// <summary>Variety: Low.</summary>
      public static readonly SetupLine InitInitiativeVarietyLow = L("InitInitiativeVarietyLow", "Steps back a little.");

      /// <summary>Variety: Normal.</summary>
      public static readonly SetupLine InitInitiativeVarietyNormal = L("InitInitiativeVarietyNormal", "(default) Steps back by half.");

      /// <summary>Variety: Strong.</summary>
      public static readonly SetupLine InitInitiativeVarietyStrong = L("InitInitiativeVarietyStrong", "Steps far back.");

      /// <summary>Requests Expire After (days).</summary>
      public static readonly SetupLine InitInitiativeExpireDays = L("InitInitiativeExpireDays",
         "A character who has waited this many game days to come to you drops the matter, like stale news. The world's urgent matters never expire. " +
         "The default is 10.\n\n" +
         "Change it if you want only fresh matters to reach you (lower it), or want a waiting character to still get a word later (raise it).");

      /// <summary>Requests Expire After: 5.</summary>
      public static readonly SetupLine InitInitiativeExpireDays5 = L("InitInitiativeExpireDays5", "Only fresh matters.");

      /// <summary>Requests Expire After: 10.</summary>
      public static readonly SetupLine InitInitiativeExpireDays10 = L("InitInitiativeExpireDays10", "(default) Ten days.");

      /// <summary>Requests Expire After: 20.</summary>
      public static readonly SetupLine InitInitiativeExpireDays20 = L("InitInitiativeExpireDays20", "Matters wait longer.");

      /// <summary>Letters Count As.</summary>
      public static readonly SetupLine InitInitiativeLettersCountAs = L("InitInitiativeLettersCountAs",
         "Most letters do not take a turn. A few do: a lord's friendship or threat, a companion's farewell, a divorce demand. This sets how much each " +
         "of those uses up from your count of interruptions. The default is half, because a letter closes with a click and waits in the book.\n\n" +
         "Change it if letters feel like real interruptions to you (count them in full), or if they never do (count them as nothing).");

      /// <summary>Letters Count As: A Full Interruption.</summary>
      public static readonly SetupLine InitInitiativeLettersCountAsAFullInterruption = L("InitInitiativeLettersCountAsAFullInterruption", "As much as an audience.");

      /// <summary>Letters Count As: Half.</summary>
      public static readonly SetupLine InitInitiativeLettersCountAsHalf = L("InitInitiativeLettersCountAsHalf", "(default) Half an interruption.");

      /// <summary>Letters Count As: Nothing.</summary>
      public static readonly SetupLine InitInitiativeLettersCountAsNothing = L("InitInitiativeLettersCountAsNothing", "Letters cost nothing.");

      /// <summary>Urgent Matters Wait Their Turn.</summary>
      public static readonly SetupLine InitInitiativeUrgentWait = L("InitInitiativeUrgentWait",
         "Off (default): urgent matters skip the line. An arrest, your liege's war summons, an ambush or an envoy with a short deadline comes whenever " +
         "the moment allows, ahead of the count. On: they wait their turn like the rest.\n\n" +
         "Change it only if you want every interruption, even the world's urgent ones, held to your pace.");

      /// <summary>Weight: Lords (%).</summary>
      public static readonly SetupLine InitInitiativeWeightLords = L("InitInitiativeWeightLords",
         "How often lords who want a word or ride out to you are picked, compared with the other kinds. Among matters of the same urgency, at 200 a " +
         "lord's request is twice as likely to be picked as one of a kind at 100. 0 turns them off. A kind that waits still gets a turn once a month. " +
         "A more pressing matter still comes first. Your Lords Approaching You setting also counts here: Never stops them, Rarely halves them, Often " +
         "adds half. The default is 100, even.\n\n" +
         "Change it if you want to see more or fewer lords than the other kinds.");

      /// <summary>Weight: Lords: 0.</summary>
      public static readonly SetupLine InitInitiativeWeightLords0 = L("InitInitiativeWeightLords0", "Off.");

      /// <summary>Weight: Lords: 50.</summary>
      public static readonly SetupLine InitInitiativeWeightLords50 = L("InitInitiativeWeightLords50", "Half as likely.");

      /// <summary>Weight: Lords: 100.</summary>
      public static readonly SetupLine InitInitiativeWeightLords100 = L("InitInitiativeWeightLords100", "(default) Even.");

      /// <summary>Weight: Lords: 200.</summary>
      public static readonly SetupLine InitInitiativeWeightLords200 = L("InitInitiativeWeightLords200", "Twice as likely.");

      /// <summary>Weight: Companions (%).</summary>
      public static readonly SetupLine InitInitiativeWeightCompanions = L("InitInitiativeWeightCompanions",
         "How often your companions asking for a word are picked, compared with the other kinds. Among matters of the same urgency, at 200 they are " +
         "twice as likely to be picked as a kind at 100. 0 turns them off. A kind that waits still gets a turn once a month. Your Companions Asking " +
         "For A Word setting also counts here: Never stops them, Rarely halves them, Often adds half. The default is 100, even.\n\n" +
         "Change it if you want to hear from your companions more or less than from the rest.");

      /// <summary>Weight: Companions: 0.</summary>
      public static readonly SetupLine InitInitiativeWeightCompanions0 = L("InitInitiativeWeightCompanions0", "Off.");

      /// <summary>Weight: Companions: 50.</summary>
      public static readonly SetupLine InitInitiativeWeightCompanions50 = L("InitInitiativeWeightCompanions50", "Half as likely.");

      /// <summary>Weight: Companions: 100.</summary>
      public static readonly SetupLine InitInitiativeWeightCompanions100 = L("InitInitiativeWeightCompanions100", "(default) Even.");

      /// <summary>Weight: Companions: 200.</summary>
      public static readonly SetupLine InitInitiativeWeightCompanions200 = L("InitInitiativeWeightCompanions200", "Twice as likely.");

      /// <summary>Weight: Household (%).</summary>
      public static readonly SetupLine InitInitiativeWeightHousehold = L("InitInitiativeWeightHousehold",
         "How often your spouse and kin are picked, compared with the other kinds, for example an unhappy wife who has something to say. Among matters " +
         "of the same urgency, at 200 they are twice as likely to be picked as a kind at 100. 0 turns them off. A kind that waits still gets a turn " +
         "once a month. The default is 100, even.\n\n" +
         "Change it if you want to hear from your family more or less than from the rest.");

      /// <summary>Weight: Household: 0.</summary>
      public static readonly SetupLine InitInitiativeWeightHousehold0 = L("InitInitiativeWeightHousehold0", "Off.");

      /// <summary>Weight: Household: 50.</summary>
      public static readonly SetupLine InitInitiativeWeightHousehold50 = L("InitInitiativeWeightHousehold50", "Half as likely.");

      /// <summary>Weight: Household: 100.</summary>
      public static readonly SetupLine InitInitiativeWeightHousehold100 = L("InitInitiativeWeightHousehold100", "(default) Even.");

      /// <summary>Weight: Household: 200.</summary>
      public static readonly SetupLine InitInitiativeWeightHousehold200 = L("InitInitiativeWeightHousehold200", "Twice as likely.");

      /// <summary>Weight: Tales (%).</summary>
      public static readonly SetupLine InitInitiativeWeightTales = L("InitInitiativeWeightTales",
         "How often written tales are offered to you on the map, compared with the other kinds. Among matters of the same urgency, at 200 they are " +
         "twice as likely to be picked as a kind at 100. 0 turns them off. A kind that waits still gets a turn once a month. The default is 100, even.\n\n" +
         "Change it if you want to be offered tales more or less often than the rest.");

      /// <summary>Weight: Tales: 0.</summary>
      public static readonly SetupLine InitInitiativeWeightTales0 = L("InitInitiativeWeightTales0", "Off.");

      /// <summary>Weight: Tales: 50.</summary>
      public static readonly SetupLine InitInitiativeWeightTales50 = L("InitInitiativeWeightTales50", "Half as likely.");

      /// <summary>Weight: Tales: 100.</summary>
      public static readonly SetupLine InitInitiativeWeightTales100 = L("InitInitiativeWeightTales100", "(default) Even.");

      /// <summary>Weight: Tales: 200.</summary>
      public static readonly SetupLine InitInitiativeWeightTales200 = L("InitInitiativeWeightTales200", "Twice as likely.");

      /// <summary>Weight: War and Law (%).</summary>
      public static readonly SetupLine InitInitiativeWeightWarAndLaw = L("InitInitiativeWeightWarAndLaw",
         "How often matters of war and the law are picked, compared with the other kinds. It never touches the urgent ones (an arrest, a war summons, " +
         "an ambush, a short deadline): no weight switches them off. For the others, among matters of the same urgency, at 200 they are twice as " +
         "likely to be picked as a kind at 100. 0 turns them off. A kind that waits still gets a turn once a month. The default is 100, even.\n\n" +
         "Change it if you want to see more or less of war and the law than of the rest.");

      /// <summary>Weight: War and Law: 0.</summary>
      public static readonly SetupLine InitInitiativeWeightWarAndLaw0 = L("InitInitiativeWeightWarAndLaw0", "Off, but the urgent matters still come.");

      /// <summary>Weight: War and Law: 50.</summary>
      public static readonly SetupLine InitInitiativeWeightWarAndLaw50 = L("InitInitiativeWeightWarAndLaw50", "Half as likely.");

      /// <summary>Weight: War and Law: 100.</summary>
      public static readonly SetupLine InitInitiativeWeightWarAndLaw100 = L("InitInitiativeWeightWarAndLaw100", "(default) Even.");

      /// <summary>Weight: War and Law: 200.</summary>
      public static readonly SetupLine InitInitiativeWeightWarAndLaw200 = L("InitInitiativeWeightWarAndLaw200", "Twice as likely.");

      /// <summary>Weight: Lords' Aims (%).</summary>
      public static readonly SetupLine InitInitiativeWeightAims = L("InitInitiativeWeightAims",
         "How often lords putting a matter of their own to you are picked, compared with the other kinds. Among matters of the same urgency, at 200 " +
         "they are twice as likely to be picked as a kind at 100. 0 turns them off. A kind that waits still gets a turn once a month. The default is " +
         "100, even.\n\n" +
         "Change it if you want to be drawn into lords' own plans more or less often than the rest.");

      /// <summary>Weight: Lords' Aims: 0.</summary>
      public static readonly SetupLine InitInitiativeWeightAims0 = L("InitInitiativeWeightAims0", "Off.");

      /// <summary>Weight: Lords' Aims: 50.</summary>
      public static readonly SetupLine InitInitiativeWeightAims50 = L("InitInitiativeWeightAims50", "Half as likely.");

      /// <summary>Weight: Lords' Aims: 100.</summary>
      public static readonly SetupLine InitInitiativeWeightAims100 = L("InitInitiativeWeightAims100", "(default) Even.");

      /// <summary>Weight: Lords' Aims: 200.</summary>
      public static readonly SetupLine InitInitiativeWeightAims200 = L("InitInitiativeWeightAims200", "Twice as likely.");
   }
}
