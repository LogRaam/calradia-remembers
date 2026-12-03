// Code written by Gabriel Mailhot, 01/10/2026.
// fkasad (Nexus, 01/10/2026): "Go scout a city (actually entering the city not like the vanilla where you just have to
// spend some time nearby). Make contact with local gang leader, negotiate with him for intel." A lord at war sends the
// player into an enemy town; the deed is the gang leader agreeing, in his own conversation, to tell what he knows, and
// what he knows is the town's true state, read off the game in the same bands the seat-standing pack already gives him.
// The report is the task's evidence, so the lord who sent the player reads it when he reports back.
//
// Lowering the town's security through the gang leader (fkasad's second half) is deliberately NOT here: it changes
// the world, and is kept for later.

#region

using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Knowledge;

#endregion

namespace CalradiaRemembers.Logic
{
    /// <summary>Whether a town may be named for a scout_town task.</summary>
    public sealed class ScoutTownFacts
    {
        /// <summary>A town: a castle has no streets and no gang to buy intel from.</summary>
        public bool IsTown { get; set; }

        /// <summary>The giver's realm is at war with the town's: nobody scouts a friend's walls.</summary>
        public bool GiverAtWarWithIt { get; set; }

        /// <summary>A gang leader in the world lives there: the man the deed depends on.</summary>
        public bool HasGangLeader { get; set; }
    }

    /// <summary>One thing the gang leader says of a town (the key the mod's edge words in the player's language).</summary>
    public enum ScoutFinding
    {
        SkeletonGarrison, GarrisonUnderStrength, GarrisonAdequate, StrongGarrison,
        GranaryNearlyEmpty, ThinStores, AdequateStores, FullGranaries, AndFalling, AndRising,
        PeopleOnTheEdgeOfRevolt, PeopleRestless, PeopleContent, PeopleDevoted,
        LawlessStreets, UneasyStreets, WellKeptStreets
    }

    /// <summary>The rules of a scout_town task, and the report the gang leader gives. Pure.</summary>
    public static class ScoutTownPolicy
    {
        /// <summary>Whether this town may be named.</summary>
        public static bool MayAsk(ScoutTownFacts f) => f != null && f.IsTown && f.GiverAtWarWithIt && f.HasGangLeader;

        /// <summary>
        ///   The report, from what the town truly is: what its walls hold, what its granary holds and which way it
        ///   goes, how its people feel, how safe its streets are. A band the game could not read is left out.
        /// </summary>
        public static string Report(SeatFacts town, string informant, int day)
        {
            IReadOnlyList<ScoutFinding[]> parts = Parts(town);
            string what = parts.Count == 0 ? NothingWorthCarrying : string.Join("; ", parts.Select(Say));

            return $"Learned from {informant}, inside {town?.PlaceName}, on day {day}: {what}";
        }

        /// <summary>The English of the report when the gang leader knew nothing worth carrying back.</summary>
        public const string NothingWorthCarrying = "little worth carrying back";

        /// <summary>
        ///   What the report says, part by part, as keys (a part is one or two findings that read as one phrase): the English
        ///   <see cref="Report" /> is built from them, and the mod's edge words the same keys in the player's language.
        /// </summary>
        public static IReadOnlyList<ScoutFinding[]> Parts(SeatFacts town)
        {
            var parts = new List<ScoutFinding[]>();
            AddIf(parts, Garrison(town?.Garrison ?? GarrisonBand.Unknown));
            AddIf(parts, Food(town?.FoodStores ?? FoodBand.Unknown, town?.FoodDirection ?? FoodTrend.Unknown));
            AddIf(parts, Loyalty(town?.Loyalty ?? LoyaltyBand.Unknown));
            AddIf(parts, Security(town?.Security ?? SecurityBand.Unknown));

            return parts;
        }

        /// <summary>The English of one part.</summary>
        public static string Say(ScoutFinding[] part) => string.Concat(part.Select(English));

        /// <summary>The English of one finding.</summary>
        public static string English(ScoutFinding f) => f switch {
            ScoutFinding.SkeletonGarrison => "a skeleton garrison, a handful of men on the walls",
            ScoutFinding.GarrisonUnderStrength => "a garrison under strength",
            ScoutFinding.GarrisonAdequate => "a garrison adequate to hold",
            ScoutFinding.StrongGarrison => "a strong garrison",
            ScoutFinding.GranaryNearlyEmpty => "its granary nearly empty",
            ScoutFinding.ThinStores => "thin stores",
            ScoutFinding.AdequateStores => "adequate stores",
            ScoutFinding.FullGranaries => "full granaries",
            ScoutFinding.AndFalling => ", and falling",
            ScoutFinding.AndRising => ", and rising",
            ScoutFinding.PeopleOnTheEdgeOfRevolt => "its people on the edge of revolt",
            ScoutFinding.PeopleRestless => "its people restless",
            ScoutFinding.PeopleContent => "its people content",
            ScoutFinding.PeopleDevoted => "its people devoted to their lord",
            ScoutFinding.LawlessStreets => "lawless streets",
            ScoutFinding.UneasyStreets => "uneasy streets",
            ScoutFinding.WellKeptStreets => "well-kept streets",
            _ => ""
        };

        private static void AddIf(List<ScoutFinding[]> parts, ScoutFinding[] part)
        {
            if (part != null) parts.Add(part);
        }

        private static ScoutFinding[] Garrison(GarrisonBand b) => b switch {
            GarrisonBand.Skeleton => new[] {ScoutFinding.SkeletonGarrison},
            GarrisonBand.UnderStrength => new[] {ScoutFinding.GarrisonUnderStrength},
            GarrisonBand.Adequate => new[] {ScoutFinding.GarrisonAdequate},
            GarrisonBand.Strong => new[] {ScoutFinding.StrongGarrison},
            _ => null
        };

        private static ScoutFinding[] Food(FoodBand b, FoodTrend t)
        {
            ScoutFinding? stores = b switch {
                FoodBand.Empty => ScoutFinding.GranaryNearlyEmpty,
                FoodBand.Thin => ScoutFinding.ThinStores,
                FoodBand.Adequate => ScoutFinding.AdequateStores,
                FoodBand.Full => ScoutFinding.FullGranaries,
                _ => null
            };
            if (stores == null) return null;

            return t switch {
                FoodTrend.Falling => new[] {stores.Value, ScoutFinding.AndFalling},
                FoodTrend.Rising => new[] {stores.Value, ScoutFinding.AndRising},
                _ => new[] {stores.Value}
            };
        }

        private static ScoutFinding[] Loyalty(LoyaltyBand b) => b switch {
            LoyaltyBand.Rebellious => new[] {ScoutFinding.PeopleOnTheEdgeOfRevolt},
            LoyaltyBand.Restless => new[] {ScoutFinding.PeopleRestless},
            LoyaltyBand.Content => new[] {ScoutFinding.PeopleContent},
            LoyaltyBand.Devoted => new[] {ScoutFinding.PeopleDevoted},
            _ => null
        };

        private static ScoutFinding[] Security(SecurityBand b) => b switch {
            SecurityBand.Lawless => new[] {ScoutFinding.LawlessStreets},
            SecurityBand.Uneasy => new[] {ScoutFinding.UneasyStreets},
            SecurityBand.Settled => new[] {ScoutFinding.WellKeptStreets},
            _ => null
        };
    }
}
