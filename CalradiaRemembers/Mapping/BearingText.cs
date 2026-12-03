// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the "Bearing:" row, in the player's language, for the encyclopedia and the chat's dossier.
// StanceBearingText (Logic) writes the English and feeds prompts, so it stays as it is; this edge words the KEYS it exposes.

#region

using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The Bearing row as the player reads it: the phrases StanceBearingText voices, by key, translated.</summary>
   internal static class BearingText
   {
      /// <summary>The row, joined as StanceBearingText.Compose joins it. Empty (never null) when every axis is neutral.</summary>
      internal static string Compose(StanceBearingText.BearingFacts facts)
         => string.Join(", ", StanceBearingText.Keys(facts).Select(Words));

      /// <summary>One phrase in the player's language.</summary>
      internal static string Words(BearingPhrase key)
      {
         switch (key)
         {
            case BearingPhrase.TrustsYourWord: return CrText.T("{=CR_ENC_BearingTrustsYourWord}trusts your word");
            case BearingPhrase.DoesNotTrustYourWord: return CrText.T("{=CR_ENC_BearingDoesNotTrustYourWord}does not trust your word");
            case BearingPhrase.RespectsYourStrength: return CrText.T("{=CR_ENC_BearingRespectsYourStrength}respects your strength");
            case BearingPhrase.HoldsYouInContempt: return CrText.T("{=CR_ENC_BearingHoldsYouInContempt}holds you in contempt");
            case BearingPhrase.FearsYou: return CrText.T("{=CR_ENC_BearingFearsYou}fears you");
            case BearingPhrase.IsWaryOfYou: return CrText.T("{=CR_ENC_BearingIsWaryOfYou}is wary of you");
            case BearingPhrase.IsUneasyAroundYou: return CrText.T("{=CR_ENC_BearingIsUneasyAroundYou}is uneasy around you");
            default: return key.ToString();
         }
      }
   }
}
