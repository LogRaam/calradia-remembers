// Code written by Gabriel Mailhot, 04/12/2026.
// The banner that shows a grudge forming, in the player's language. AdaletNamluda55 (Discord, 04/12/2026, Turkish
// translation, v2.9.1) met English after translating every file: this banner was composed by a Logic formatter, out of reach
// of the game's translation, and the untranslated-text map could not see it until 82f22fa. This renders the same sentences
// by key, as QuestOfferView does for the task offer (batch J2).
//
// GrudgeBannerText.Compose stays the English specification (its tests pin what it says); GrudgeBannerTextTranslationTests
// checks that every key's English, filled, is what it writes.

#region

using CalradiaRemembers.Foundation;

#endregion

namespace CalradiaRemembers.Grudges
{
   /// <summary>The quick-info banner naming who now holds a grievance, and against whom.</summary>
   internal static class GrudgeBannerView
   {
      /// <summary>"X now holds a grievance against you" when the target is the player or unnamed, else against the named target.</summary>
      internal static string Compose(string holderName, string targetName, bool targetIsPlayer)
         => targetIsPlayer || string.IsNullOrWhiteSpace(targetName)
            ? CrText.T("{=CR_GRUDGE_FormedAgainstYou}{HOLDER} now holds a grievance against you.", ("HOLDER", holderName))
            : CrText.T("{=CR_GRUDGE_FormedAgainstOther}{HOLDER} now holds a grievance against {TARGET}.", ("HOLDER", holderName), ("TARGET", targetName));
   }
}
