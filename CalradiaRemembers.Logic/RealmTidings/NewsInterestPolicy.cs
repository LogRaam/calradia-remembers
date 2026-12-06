// Code written by Gabriel Mailhot, 06/12/2026.
// CatWithFourEyes (Discord, 04/12/2026, "Knowledge filtered by station"): "all NPC share the same access to the information -
// and both titled noble and town artisan care about similar things as first topics in talks ... it was strange to constantly
// having portuguese merchants, asking about 'Somebody beat Nobody in battle near Stockholm'." How MUCH news a character hears
// already followed their station (RealmNewsPack: a lord five tidings, a notable three, anyone else one), but WHICH news was the
// same ranking for everyone (recency, reach, faction, distance), so a merchant's three were the three greatest battles of lords.
// Now each station has its own interests: a ruler the fate of realms and nothing of a small skirmish abroad, a lord his own
// house and his realm's fighting, a notable what touches the town and lands they live in and what their trade feels, a gang
// leader the gallows and the scandals. Gabriel 06/12/2026: "go" on interests per station, the ruler a rung above the lord,
// own-house detail for a lord, and the realm's great news raised by those of standing only.
// Nothing here is made vaguer: an item is heard in full or not reached at all, and only a ruler drops anything outright.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.RealmTidings
{
   /// <summary>The kind of a piece of news, as a listener weighs it.</summary>
   public enum NewsKind
   {
      /// <summary>A battle in the field.</summary>
      Battle,

      /// <summary>A siege begun, lifted or ended.</summary>
      Siege,

      /// <summary>A town, castle or village taken.</summary>
      SettlementCaptured,

      /// <summary>A rising against a ruler.</summary>
      Rebellion,

      /// <summary>An execution.</summary>
      Execution,

      /// <summary>A marriage or a divorce.</summary>
      Marriage,

      /// <summary>A scandal, an affront, a rivalry: talk about people.</summary>
      Scandal,

      /// <summary>Hunger, want, a hard season, relief or hoarding of food.</summary>
      Hardship,

      /// <summary>War looming between realms.</summary>
      WarLooming,

      /// <summary>Anything else.</summary>
      Other
   }

   /// <summary>How much a listener cares to hear an item: the order news reaches them in.</summary>
   public enum NewsInterest
   {
      /// <summary>Does not reach them at all.</summary>
      NotHeard = 0,

      /// <summary>Heard only when nothing closer to them is going round.</summary>
      Low = 1,

      /// <summary>Ordinary talk.</summary>
      Ordinary = 2,

      /// <summary>What they listen for first.</summary>
      High = 3
   }

   /// <summary>One piece of news as it stands toward one listener.</summary>
   public sealed class NewsItemFacts
   {
      /// <summary>What kind of news it is.</summary>
      public NewsKind Kind { get; init; }

      /// <summary>How far the news carries, 0..100 (WorldEvent.Magnitude).</summary>
      public int Magnitude { get; init; }

      /// <summary>It happened at the listener's own place: the town or village they live in or hold, or the lands bound to it.</summary>
      public bool AtHome { get; init; }

      /// <summary>Someone of the listener's own house took part.</summary>
      public bool OwnHouse { get; init; }

      /// <summary>The listener's own realm was a party to it.</summary>
      public bool OwnRealm { get; init; }
   }

   /// <summary>What each station listens for, and the order the news reaches them in. Pure.</summary>
   public static class NewsInterestPolicy
   {
      /// <summary>
      ///   Below this reach a battle is a skirmish (BattleRecordText.Magnitude: a field battle 35, a skirmish 25), which a
      ///   ruler does not hear of unless his own house fought it, even in his own realm: "Not very interested in things like
      ///   mentioning small skirmish with bandits" (CatWithFourEyes).
      /// </summary>
      public const int RulerHearsBattlesFrom = 35;

      /// <summary>How much <paramref name="station" /> cares to hear <paramref name="item" />.</summary>
      public static NewsInterest InterestOf(string station, NewsItemFacts item)
      {
         if (item == null) return NewsInterest.NotHeard;

         switch (station)
         {
            case Social.SocialStationPolicy.Ruler:
               return Ruler(item);
            case Social.SocialStationPolicy.Lord:
            case Social.SocialStationPolicy.Noble:
               return Lord(item);
            case "merchant":
            case "artisan":
               return Trade(item);
            case "headman":
            case "ruralnotable":
               return Land(item);
            case Social.SocialStationPolicy.GangLeader:
               return Underworld(item);
            case "preacher":
               return Preacher(item);
            default:
               return NewsInterest.Ordinary; // a companion, a wanderer: no station to tilt the talk
         }
      }

      /// <summary>
      ///   The items in the order they reach <paramref name="station" />: what they listen for first, then ordinary talk, then
      ///   the rest; within one interest, the order given (best known first). Items that do not reach them are left out.
      /// </summary>
      public static IReadOnlyList<int> Order(string station, IReadOnlyList<NewsItemFacts> items)
      {
         if (items == null) return new List<int>();

         return items.Select((item, index) => (Interest: InterestOf(station, item), Index: index))
                     .Where(x => x.Interest != NewsInterest.NotHeard)
                     .OrderByDescending(x => (int) x.Interest)
                     .ThenBy(x => x.Index)
                     .Select(x => x.Index)
                     .ToList();
      }

      private static bool IsFighting(NewsKind kind) => kind == NewsKind.Battle || kind == NewsKind.Siege || kind == NewsKind.SettlementCaptured;

      private static NewsInterest Ruler(NewsItemFacts i)
      {
         if (i.OwnHouse) return NewsInterest.High;
         if (i.Kind == NewsKind.Battle && i.Magnitude < RulerHearsBattlesFrom) return NewsInterest.NotHeard;

         switch (i.Kind)
         {
            case NewsKind.SettlementCaptured:
            case NewsKind.Rebellion:
            case NewsKind.Execution:
            case NewsKind.WarLooming:
               return NewsInterest.High;
            case NewsKind.Battle:
            case NewsKind.Siege:
               return i.OwnRealm ? NewsInterest.High : NewsInterest.Ordinary;
            case NewsKind.Marriage:
               return NewsInterest.Ordinary;
            default:
               return NewsInterest.Low;
         }
      }

      private static NewsInterest Lord(NewsItemFacts i)
      {
         if (i.OwnHouse || i.AtHome) return NewsInterest.High;
         if (IsFighting(i.Kind)) return i.OwnRealm ? NewsInterest.High : NewsInterest.Ordinary;

         return i.Kind == NewsKind.Hardship || i.Kind == NewsKind.Other ? NewsInterest.Low : NewsInterest.Ordinary;
      }

      private static NewsInterest Trade(NewsItemFacts i)
      {
         if (i.AtHome || i.Kind == NewsKind.Hardship) return NewsInterest.High;

         switch (i.Kind)
         {
            case NewsKind.Siege:
            case NewsKind.SettlementCaptured:
            case NewsKind.WarLooming:
            case NewsKind.Scandal:
            case NewsKind.Marriage:
               return NewsInterest.Ordinary;
            default:
               return NewsInterest.Low;
         }
      }

      private static NewsInterest Land(NewsItemFacts i)
      {
         if (i.AtHome || i.Kind == NewsKind.Hardship) return NewsInterest.High;

         return i.Kind == NewsKind.Siege || i.Kind == NewsKind.SettlementCaptured || i.Kind == NewsKind.WarLooming ? NewsInterest.Ordinary : NewsInterest.Low;
      }

      private static NewsInterest Underworld(NewsItemFacts i)
      {
         if (i.AtHome || i.Kind == NewsKind.Scandal || i.Kind == NewsKind.Execution) return NewsInterest.High;

         return i.Kind == NewsKind.Hardship || i.Kind == NewsKind.SettlementCaptured ? NewsInterest.Ordinary : NewsInterest.Low;
      }

      private static NewsInterest Preacher(NewsItemFacts i)
      {
         if (i.AtHome) return NewsInterest.High;

         switch (i.Kind)
         {
            case NewsKind.Hardship:
            case NewsKind.Execution:
            case NewsKind.Marriage:
               return NewsInterest.High;
            case NewsKind.Scandal:
               return NewsInterest.Ordinary;
            default:
               return NewsInterest.Low;
         }
      }
   }
}
