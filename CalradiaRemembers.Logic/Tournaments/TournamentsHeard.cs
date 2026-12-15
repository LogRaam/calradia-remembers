// Code written by Gabriel Mailhot, 05/11/2026.
// Which tournaments under way a character knows of. 3chmidt (Nexus, 05/11/2026): "another idea would be that lords know in
// what town currently tournaments happen, at least in the same kingdom or a neighbouring one would make sense for them to
// know." Nothing in the prompt named a tournament being held. A character now knows those in towns of his own realm, and
// those near enough to be talked of on the roads (a neighbouring realm's, as the map has it), his own realm's first and
// then the nearest, a few at most. Pure; the host reads the game's tournaments.
// whiskeypatt (Discord, 09/12 and 14/12/2026): "Bug still there btw - 'blace they call the Scalpel' ... full helm is the prize";
// Coffee: "I have a feeling that it is talking about a random other tournament happening instead of the one being mentioned".
// Up to four tournaments were listed and none was marked as the one in the town of the talk. Gabriel (14/12/2026): yes,
// the town's own comes first, marked as here.
// whiskeypatt (Discord, 15/12/2026, on 3.0.2): "New version - tourney still showing wrong prizes". The town was right this
// time ("There is a tourney ... in this very town"); the prize was not. The game draws the prize again when the player opens
// the tournament menu (TournamentGame.UpdateTournamentPrize(includePlayer: true)) as soon as the count of heroes entering
// changes, and the player is one of them: what any town held before the player came is almost never what he finds. So only
// the town of the talk names a prize (the host settles it first as the menu would); every other town's is not told.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Tournaments
{
   /// <summary>A tournament being held, as a character might hear of it.</summary>
   public sealed class HeldTournament
   {
      /// <summary>The town holding it.</summary>
      public string Town { get; init; } = "";

      /// <summary>The realm the town belongs to; blank for none.</summary>
      public string Realm { get; init; } = "";

      /// <summary>The town is in the character's own realm.</summary>
      public bool InOwnRealm { get; init; }

      /// <summary>How far the town is from where the character speaks, in map units.</summary>
      public float Distance { get; init; }

      /// <summary>The prize offered, as the game names it; blank when unknown. Told only for the town of the talk.</summary>
      public string Prize { get; init; } = "";

      /// <summary>The town is the one the conversation takes place in: always told, first, and marked as here.</summary>
      public bool IsHere { get; init; }
   }

   /// <summary>The tournaments a character knows are being held, and the words for them.</summary>
   public static class TournamentsHeard
   {
      /// <summary>The most tournaments named in one turn.</summary>
      public const int MaxNamed = 4;

      /// <summary>TUNE: a town of another realm closer than this (map units) is near enough for its tournament to be talked of.</summary>
      public const float HeardWithin = 150f;

      /// <summary>
      ///   The lines to tell: the tournament of the town of the talk first, then his own realm's, then the nearest; only those
      ///   the character would know. Empty when none.
      /// </summary>
      public static List<string> Lines(IEnumerable<HeldTournament> held)
      {
         return (held ?? Enumerable.Empty<HeldTournament>())
               .Where(t => t != null && !string.IsNullOrWhiteSpace(t.Town) && (t.IsHere || t.InOwnRealm || t.Distance <= HeardWithin))
               .OrderByDescending(t => t.IsHere)
               .ThenByDescending(t => t.InOwnRealm)
               .ThenBy(t => t.Distance)
               .Take(MaxNamed)
               .Select(Describe)
               .ToList();
      }

      /// <summary>
      ///   "here at Pravend, the town you are in now, the prize a Noble Bow" / "at Pravend, in your own realm" / "at Sargot, in
      ///   Vlandia". Another town's prize is never named: the game draws it again when the player arrives.
      /// </summary>
      public static string Describe(HeldTournament t)
      {
         if (t.IsHere)
            return $"here at {t.Town.Trim()}, the town you are in now"
                   + (string.IsNullOrWhiteSpace(t.Prize) ? "" : $", the prize {Article(t.Prize.Trim())}");

         string where = t.InOwnRealm ? ", in your own realm" : string.IsNullOrWhiteSpace(t.Realm) ? "" : $", in {t.Realm.Trim()}";

         return $"at {t.Town.Trim()}{where}";
      }

      private static string Article(string noun)
         => "aeiouAEIOU".IndexOf(noun[0]) >= 0 ? $"an {noun}" : $"a {noun}";
   }
}
