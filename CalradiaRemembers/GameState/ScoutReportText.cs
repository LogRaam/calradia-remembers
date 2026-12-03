// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): what the gang leader tells of a town (share_intel), in the player's language.
// ScoutTownPolicy (Logic) writes the English report the lord reads back and the tests check, so it stays as it is; this
// edge words the KEYS it exposes (ScoutFinding) with CrText.T. A finding is one phrase; the trend of the granary is its
// own phrase after the stores, the way the English joins them.

#region

using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using NpcMemoryService.Core.Knowledge;

#endregion

namespace CalradiaRemembers.GameState
{
   /// <summary>The scout report as the player reads it: the keys of ScoutTownPolicy, worded in the player's language.</summary>
   internal static class ScoutReportText
   {
      /// <summary>What the town truly is, band by band, without the "Learned from" frame the lord's record carries.</summary>
      internal static string What(SeatFacts town)
      {
         var parts = ScoutTownPolicy.Parts(town);

         return parts.Count == 0
            ? CrText.T("{=CR_OUTCOME_NothingWorthCarryingBack}little worth carrying back")
            : string.Join("; ", parts.Select(part => string.Concat(part.Select(Words))));
      }

      /// <summary>One finding in the player's language.</summary>
      internal static string Words(ScoutFinding f)
      {
         switch (f)
         {
            case ScoutFinding.SkeletonGarrison: return CrText.T("{=CR_SCOUT_SkeletonGarrison}a skeleton garrison, a handful of men on the walls");
            case ScoutFinding.GarrisonUnderStrength: return CrText.T("{=CR_SCOUT_GarrisonUnderStrength}a garrison under strength");
            case ScoutFinding.GarrisonAdequate: return CrText.T("{=CR_SCOUT_GarrisonAdequate}a garrison adequate to hold");
            case ScoutFinding.StrongGarrison: return CrText.T("{=CR_SCOUT_StrongGarrison}a strong garrison");
            case ScoutFinding.GranaryNearlyEmpty: return CrText.T("{=CR_SCOUT_GranaryNearlyEmpty}its granary nearly empty");
            case ScoutFinding.ThinStores: return CrText.T("{=CR_SCOUT_ThinStores}thin stores");
            case ScoutFinding.AdequateStores: return CrText.T("{=CR_SCOUT_AdequateStores}adequate stores");
            case ScoutFinding.FullGranaries: return CrText.T("{=CR_SCOUT_FullGranaries}full granaries");
            case ScoutFinding.AndFalling: return CrText.T("{=CR_SCOUT_AndFalling}, and falling");
            case ScoutFinding.AndRising: return CrText.T("{=CR_SCOUT_AndRising}, and rising");
            case ScoutFinding.PeopleOnTheEdgeOfRevolt: return CrText.T("{=CR_SCOUT_PeopleOnTheEdgeOfRevolt}its people on the edge of revolt");
            case ScoutFinding.PeopleRestless: return CrText.T("{=CR_SCOUT_PeopleRestless}its people restless");
            case ScoutFinding.PeopleContent: return CrText.T("{=CR_SCOUT_PeopleContent}its people content");
            case ScoutFinding.PeopleDevoted: return CrText.T("{=CR_SCOUT_PeopleDevoted}its people devoted to their lord");
            case ScoutFinding.LawlessStreets: return CrText.T("{=CR_SCOUT_LawlessStreets}lawless streets");
            case ScoutFinding.UneasyStreets: return CrText.T("{=CR_SCOUT_UneasyStreets}uneasy streets");
            case ScoutFinding.WellKeptStreets: return CrText.T("{=CR_SCOUT_WellKeptStreets}well-kept streets");
            default: return ScoutTownPolicy.English(f);
         }
      }
   }
}
