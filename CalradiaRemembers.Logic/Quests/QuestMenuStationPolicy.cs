// Code written by Gabriel Mailhot, 06/12/2026.
// CatWithFourEyes (Discord, 04/12/2026, "Knowledge filtered by station"): notables, village notables and gang leaders should
// have "local interests - like disperse a band or clear a hideout in their sight range, or bring them some products, not
// represented on market". The grounded quest menu (ViableQuestScanner) already held those deeds, but it was one menu for
// everyone in one order, so a merchant also offered to hunt enemy lords, rescue a captive lord, plead before the crown and
// fetch "horses for the cavalry". Gabriel 06/12/2026, asked whether those should stay at the end of a commoner's list or go:
// "les enlever". So a commoner's menu keeps only the deeds of their own ground: what their town lacks first, then the bandits
// and the lair near it, then a letter; a lord's menu is untouched.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Quests
{
   /// <summary>Which deeds of the grounded quest menu a giver of each station may ask for, and in what order. Pure.</summary>
   public static class QuestMenuStationPolicy
   {
      /// <summary>The deeds a commoner may ask for, in the order they ask: their own ground first.</summary>
      private static readonly string[] CommonerDeeds = {"provide_goods", "bandit_clear", "bandit_hideout", "deliver_letter"};

      /// <summary>
      ///   The generic supply ask, as a commoner words it: grain or livestock for their house and trade, not horses for a host
      ///   they do not lead.
      /// </summary>
      public const string CommonerSupplyCue = "have the player bring you a supply of grain or livestock for your house and trade (set category + required_count)";

      /// <summary>A station with no lands, host or seat at court: a merchant, artisan, headman, rural notable, gang leader or preacher.</summary>
      public static bool IsCommoner(string station)
         => station is "merchant" or "artisan" or "headman" or "ruralnotable" or "preacher" or Social.SocialStationPolicy.GangLeader;

      /// <summary>
      ///   The trouble a commoner would raise unprompted: the first entry of their shaped menu when it is a deed of their own
      ///   ground (their place's need, the bandits near it, the lair in its hills) and names it (<see cref="QuestMenuEntry.Topic" />);
      ///   null for anyone else, or when their menu opens on nothing of the kind (Gabriel, 06/12/2026: a notable brings the ask
      ///   himself). Read from the shaped menu itself, so he never asks for a task the menu cannot give.
      /// </summary>
      public static QuestMenuEntry PressingLocalNeed(string station, IReadOnlyList<QuestMenuEntry> entries)
      {
         if (!IsCommoner(station)) return null;

         QuestMenuEntry first = Shape(station, entries).FirstOrDefault();
         bool ofTheirGround = first != null && (first.IsLocalNeed || first.TypeToken == "bandit_clear" || first.TypeToken == "bandit_hideout");

         return ofTheirGround && !string.IsNullOrWhiteSpace(first.Topic) ? first : null;
      }

      /// <summary>
      ///   The menu as <paramref name="station" /> would offer it. A commoner keeps only the deeds of their own ground, the need
      ///   of their own place first and a generic supply ask only when there is no such need; anyone else keeps the menu as
      ///   scanned.
      /// </summary>
      public static IReadOnlyList<QuestMenuEntry> Shape(string station, IReadOnlyList<QuestMenuEntry> entries)
      {
         List<QuestMenuEntry> all = (entries ?? new List<QuestMenuEntry>()).Where(e => e != null).ToList();
         if (!IsCommoner(station)) return all;

         bool hasLocalNeed = all.Any(e => e.IsLocalNeed);

         return all.Where(e => CommonerDeeds.Contains(e.TypeToken))
                   .Where(e => !(e.TypeToken == "provide_goods" && !e.IsLocalNeed && hasLocalNeed))
                   .Select((e, index) => (Entry: e, Index: index))
                   .OrderBy(x => x.Entry.IsLocalNeed ? -1 : System.Array.IndexOf(CommonerDeeds, x.Entry.TypeToken) + (x.Entry.TypeToken == "provide_goods" ? CommonerDeeds.Length : 0))
                   .ThenBy(x => x.Index)
                   .Select(x => x.Entry)
                   .ToList();
      }
   }
}
