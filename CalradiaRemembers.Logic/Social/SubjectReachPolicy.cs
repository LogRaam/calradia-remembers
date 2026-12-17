// Code written by Gabriel Mailhot, 17/12/2026.
// tashmetu (Nexus, 17/12/2026), from EvilPoptart1987 and Nobody on Discord: "why would a sixteen-year-old Vlandian girl know a
// notable from a rural village in Nordvyg? She'd likely never have heard of the village at all. [...] A sheltered young noble
// should know her family, her town and its neighbours, the great lords of her realm and a few famous names from abroad. A lord
// who travels and fights would know much more." The knowledge packs already weigh a character's station (realm news by
// ruler, lord, notable), but the two blocks that answer what the PLAYER names (the people, ContextualNameResolver; the places,
// SettlementContextResolver) were older and gave every speaker the same facts. Gabriel (17/12/2026): "il faut effectivement
// regrouper ça pour être plus cohérent"; the coming of age (18 by the game's default) ends a sheltered noble's youth; on by
// default.
//
// This decides, for one speaker and one person or place the player named, whether the speaker knows them, knows them only by
// name and hearsay, or has never heard of them; and words the last two. A tie (kin, house, a bond, the same place, their own
// home) always knows. NPCs never lie: a character who has never heard of someone says so; the line gives them that way out
// (a bare prohibition is obeyed by silence or filled in by invention, the knowledge packs' rule).
// Not the reach of NEWS (RumorAwareness, FedEventReach: how far an event carries) nor of WHEREABOUTS (ThirdPartyDescriptor.
// KnowledgeOf: whether a known person can be placed). This is whether the name means anything at all.

namespace CalradiaRemembers.Logic.Social
{
   /// <summary>How much a person or place named by the player means to a speaker.</summary>
   public enum SubjectReach
   {
      /// <summary>Never heard of them.</summary>
      Unknown,

      /// <summary>Known by name and hearsay only: what they are, roughly where, nothing of their own life.</summary>
      ByName,

      /// <summary>Known: told as before this rule.</summary>
      Known
   }

   /// <summary>What the player named.</summary>
   public enum SubjectKind
   {
      /// <summary>The ruler of a realm.</summary>
      Ruler,

      /// <summary>A member of a noble house who does not rule.</summary>
      Noble,

      /// <summary>Anyone else: a notable, a wanderer, a gang leader.</summary>
      Commoner,

      /// <summary>A town.</summary>
      Town,

      /// <summary>A castle.</summary>
      Castle,

      /// <summary>A village.</summary>
      Village
   }

   /// <summary>How wide a speaker's world is.</summary>
   public enum SpeakerBreadth
   {
      /// <summary>Their own corner: a commoner who stays home, a young noble who has not yet ridden out.</summary>
      Local,

      /// <summary>An adult of a noble house who stays at home: the great names of the realm and its towns.</summary>
      Court,

      /// <summary>A ruler, or someone who travels (leads or rides with a party, a wanderer): what CR has always told.</summary>
      Wide
   }

   /// <summary>The speaker's facts that decide their breadth.</summary>
   public sealed class SpeakerBreadthFacts
   {
      /// <summary>They rule a realm.</summary>
      public bool IsRuler { get; init; }

      /// <summary>They belong to a noble house (the game's lord occupation, children included).</summary>
      public bool IsNoble { get; init; }

      /// <summary>They are on the roads: in a party (their own, an army's, the player's) or a wanderer by trade.</summary>
      public bool Travels { get; init; }

      /// <summary>Their age in years.</summary>
      public int Age { get; init; }

      /// <summary>The game's coming of age (AgeModel.HeroComesOfAge, ComingOfAge.EngineDefault when unread).</summary>
      public int ComingOfAge { get; init; } = Conditions.ComingOfAge.EngineDefault;
   }

   /// <summary>One person or place the player named, as one speaker stands to it.</summary>
   public sealed class SubjectReachFacts
   {
      /// <summary>How wide the speaker's world is (<see cref="SubjectReachPolicy.BreadthOf" />).</summary>
      public SpeakerBreadth Breadth { get; init; }

      /// <summary>What was named.</summary>
      public SubjectKind Kind { get; init; }

      /// <summary>
      ///   Something ties them: kin, the same house, a bond either way, the same place now, the speaker's own home or the place
      ///   they stand in. A tie always knows.
      /// </summary>
      public bool Tied { get; init; }

      /// <summary>Within a short ride of where the speaker is (GeographyDescriber.ShortRideMax): their own neighbourhood.</summary>
      public bool Near { get; init; }

      /// <summary>The subject belongs to the speaker's own realm (a person's house serves it, a place is held by it).</summary>
      public bool SameRealm { get; init; }
   }

   /// <summary>What a place known only by name keeps.</summary>
   public sealed class NamedPlaceFacts
   {
      /// <summary>Its name.</summary>
      public string Name { get; init; }

      /// <summary>Its culture ("Imperial"); blank says none.</summary>
      public string Culture { get; init; }

      /// <summary>Its kind, a port included ("port town", "castle", "village").</summary>
      public string Kind { get; init; }

      /// <summary>Where it lies from the speaker ("a few days' ride to the north"); blank when it cannot be placed.</summary>
      public string Bearing { get; init; }
   }

   /// <summary>Whether a speaker knows a person or place the player named, and how that is said.</summary>
   public static class SubjectReachPolicy
   {
      /// <summary>
      ///   A ruler and anyone who travels are <see cref="SpeakerBreadth.Wide" />; an adult of a noble house who stays home is
      ///   <see cref="SpeakerBreadth.Court" />; a commoner who stays home, and a noble under the coming of age who has not ridden
      ///   out, are <see cref="SpeakerBreadth.Local" />.
      /// </summary>
      public static SpeakerBreadth BreadthOf(SpeakerBreadthFacts f)
      {
         if (f == null) return SpeakerBreadth.Wide;
         if (f.IsRuler || f.Travels) return SpeakerBreadth.Wide;
         if (f.IsNoble && f.Age >= f.ComingOfAge) return SpeakerBreadth.Court;

         return SpeakerBreadth.Local;
      }

      /// <summary>
      ///   A tie, or the speaker's own neighbourhood, always knows. Beyond it: a ruler is known at court and on the roads, and
      ///   by name to anyone abroad; a noble of the realm is known at court, by name to its commoners; a commoner far away is
      ///   known by name to a traveller only; a town is known to the travelled and the court of its realm, by name to everyone;
      ///   a castle likewise, unknown to a stay-at-home of another realm; a village far away is known to a traveller, by name
      ///   to the court of its realm, unknown to anyone else.
      /// </summary>
      public static SubjectReach Decide(SubjectReachFacts f)
      {
         if (f == null || f.Tied || f.Near) return SubjectReach.Known;

         SpeakerBreadth b = f.Breadth;
         switch (f.Kind)
         {
            case SubjectKind.Ruler:
               return b != SpeakerBreadth.Local || f.SameRealm ? SubjectReach.Known : SubjectReach.ByName;
            case SubjectKind.Noble:
               if (b == SpeakerBreadth.Wide) return SubjectReach.Known;
               if (b == SpeakerBreadth.Court) return f.SameRealm ? SubjectReach.Known : SubjectReach.ByName;
               return f.SameRealm ? SubjectReach.ByName : SubjectReach.Unknown;
            case SubjectKind.Commoner:
               if (b == SpeakerBreadth.Wide) return SubjectReach.ByName;
               return b == SpeakerBreadth.Court && f.SameRealm ? SubjectReach.ByName : SubjectReach.Unknown;
            case SubjectKind.Town:
               if (b == SpeakerBreadth.Wide) return SubjectReach.Known;
               return b == SpeakerBreadth.Court && f.SameRealm ? SubjectReach.Known : SubjectReach.ByName;
            case SubjectKind.Castle:
               if (b == SpeakerBreadth.Wide) return SubjectReach.Known;
               if (b == SpeakerBreadth.Court) return f.SameRealm ? SubjectReach.Known : SubjectReach.ByName;
               return f.SameRealm ? SubjectReach.ByName : SubjectReach.Unknown;
            case SubjectKind.Village:
               if (b == SpeakerBreadth.Wide) return SubjectReach.Known;
               return b == SpeakerBreadth.Court && f.SameRealm ? SubjectReach.ByName : SubjectReach.Unknown;
            default:
               return SubjectReach.Known;
         }
      }

      /// <summary>How a person known only by name is said to stand to the speaker, in place of "not personally known to you".</summary>
      public const string ByNameLabel = "known to you only by name and hearsay, never met";

      /// <summary>How a person never heard of is said to stand to the speaker; only their own name is given, not their house.</summary>
      public const string UnknownLabel = "someone you have never heard of";

      /// <summary>
      ///   A place known by name: its kind (a port included, CamelThumb 11/12/2026) and its bearing stay, so its whereabouts
      ///   are never invented (SuperGraham339, 10/07/2026); its holder and its own description go.
      /// </summary>
      public static string ByNamePlaceLine(NamedPlaceFacts f)
      {
         if (f == null) return null;

         string what = string.IsNullOrWhiteSpace(f.Culture) ? $"a {f.Kind}" : $"a {f.Culture.Trim()} {f.Kind}";
         string where = string.IsNullOrWhiteSpace(f.Bearing) ? "" : $", {f.Bearing.Trim()}";

         return $"{Clean(f.Name)}: {what}{where}. You know it only by name and hearsay and have never been there.";
      }

      /// <summary>"Ezbiran: you have never heard of this place."</summary>
      public static string UnknownPlaceLine(string name) => $"{Clean(name)}: you have never heard of this place.";

      /// <summary>Said once under the names when any is unknown: the way out, and the line not to cross.</summary>
      public const string UnknownWayOut =
         "Of anyone or anywhere you have never heard of: say so plainly, and you may ask the player about them. Never invent who they are, what they do or where they lie.";

      private static string Clean(string s) => (s ?? "").Trim();
   }
}
