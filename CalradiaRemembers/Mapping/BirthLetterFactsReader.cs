// Code written by Gabriel Mailhot, 14/12/2026.
// The host side of BirthLetterFacts. whiskeypatt (Discord, 12/12/2026): high regard and max attraction, then "our son thrives,
// pay 750 for upkeep". Gabriel (14/12/2026): a mother who holds the player dear sends no demand, tells him first of the child
// (born or on the way), and asks for help with no sum. Read in one place for the letters AND her prompt line, so the mother
// who writes him the child is his is the same who knows it in talk. Lives in Mapping, not Letters, so the prompt builder can
// read it without Mapping and Letters using each other.

#region

using CalradiaRemembers.Logic;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>Reads what a birth's (or a pregnancy's) letters are decided from.</summary>
   internal static class BirthLetterFactsReader
   {
      /// <summary>
      ///   Where the mother is, whether she is the player's wife, and whether she holds him dear (a romance under way, or her
      ///   regard on the mod's own ledger).
      /// </summary>
      internal static BirthLetterFacts For(Hero mother, NpcProfile profile, bool motherWithPlayer)
         => new() {
            MotherIsWithPlayer = motherWithPlayer,
            IsLegitimate = mother != null && mother == Hero.MainHero?.Spouse,
            InRomanceWithPlayer = mother != null && global::CalradiaRemembers.Stance.StanceConsequenceBehavior.BondOf(mother, profile).InRomance,
            MotherRegardForPlayer = profile?.ReputationWithPlayer ?? 0
         };
   }
}
