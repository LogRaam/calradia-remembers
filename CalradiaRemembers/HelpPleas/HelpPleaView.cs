// Code written by Gabriel Mailhot, 04/12/2026.
// The notice of a relief reaching a besieged seat, in the player's language. AdaletNamluda55 (Discord, 04/12/2026, Turkish
// translation, v2.9.1) met English after translating every file: this notice was composed by a Logic formatter, out of reach
// of the game's translation, and the untranslated-text map could not see it until 82f22fa. This renders the same sentences
// by key, as QuestOfferView does for the task offer (batch J2).
//
// HelpPleaWording.ReliefNotice stays the English specification; HelpPleaWordingTranslationTests checks that every key's
// English, filled, is what it writes.

#region

using CalradiaRemembers.Foundation;

#endregion

namespace CalradiaRemembers.HelpPleas
{
   /// <summary>What the player is told when their arrival relieves a besieged seat.</summary>
   internal static class HelpPleaView
   {
      /// <summary>The banner: men and food when fresh men came, food alone otherwise.</summary>
      internal static string ReliefNotice(string place, bool freshMen)
         => freshMen
            ? CrText.T("{=CR_PLEA_ReliefHeart}Your arrival gives {PLACE} heart: men come to the walls, and your train brings food.", ("PLACE", place))
            : CrText.T("{=CR_PLEA_ReliefFood}Your train brings food into {PLACE}.", ("PLACE", place));
   }
}
