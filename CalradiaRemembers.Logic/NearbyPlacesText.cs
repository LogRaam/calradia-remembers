// Code written by Gabriel Mailhot, 15/12/2026.
// Nobody (Discord, 13/12/2026, on CamelThumb's port thread): "NPCs are just generally bad with geography because they
// don't really get that info unless you put it in the world.txt or somewhere else. I get doozies like Epicrotea being
// steppe adjacent or Hvalvik being a couple day ride from Vlandia." The lay of the land named only the place a
// character stands in and the places the player typed, so for everything else the model went by the Calradia it knew
// (before War Sails moved the coasts). A character now also knows the towns and castles nearest to where they stand,
// with the kind of place (port included) and a bearing, all read from the map.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic
{
    /// <summary>One town or castle near the speaker, as the map gives it.</summary>
    public sealed class NearbyPlace
    {
        /// <summary>The place's name on the map.</summary>
        public string Name { get; init; }

        /// <summary>"port town", "castle" and so on (SettlementKindWording).</summary>
        public string Kind { get; init; }

        /// <summary>Who holds it now: the realm or the clan's faction name; null when none.</summary>
        public string HeldBy { get; init; }

        /// <summary>From the speaker's place: "a short ride to the west" (GeographyDescriber.Bearing).</summary>
        public string Bearing { get; init; }
    }

    /// <summary>Pure: the line naming the towns and castles nearest the speaker.</summary>
    public static class NearbyPlacesText
    {
        /// <summary>How many neighbours are named: enough to place the speaker in a region, short enough for every turn.</summary>
        public const int Count = 3;

        /// <summary>
        ///   "Nearest towns and castles: Lageta, a port town held by the Northern Empire, a short ride to the west; ...".
        ///   Null when there is none, so a prompt without neighbours is what it was.
        /// </summary>
        public static string Line(IReadOnlyList<NearbyPlace> places)
        {
            List<string> parts = places?.Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name)).Take(Count).Select(Part).ToList();
            if (parts == null || parts.Count == 0) return null;

            return "Nearest towns and castles: " + string.Join("; ", parts) + ".";
        }

        private static string Part(NearbyPlace p)
        {
            string kind = string.IsNullOrWhiteSpace(p.Kind) ? "" : ", a " + p.Kind;
            string held = string.IsNullOrWhiteSpace(p.HeldBy) ? "" : " held by " + p.HeldBy;
            string bearing = string.IsNullOrWhiteSpace(p.Bearing) ? "" : ", " + p.Bearing;

            return p.Name.Trim() + kind + held + bearing;
        }
    }
}
