// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the encyclopedia shows words the pure formatters of the SDK and of Logic write in
// English (they also feed prompts, and their tests assert the English). They stay as they are; the page translates at its
// own edge, here.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using NpcMemoryService.Core.Prompts;

#endregion

namespace CalradiaRemembers.Encyclopedia
{
   /// <summary>
   ///   The words of Logic and SDK formatters, as the encyclopedia shows them. Matched by the formatter's English because the
   ///   band is not exposed (RegardBands.Describe): a reworded band falls back to its English, and
   ///   TranslatableTextTests walks every regard value from -100 to 100 to prove each band has its case here.
   /// </summary>
   internal static class EncyclopediaLogicText
   {
      /// <summary>RegardBands.Describe(value), in the player's language.</summary>
      internal static string RegardBand(int value)
      {
         string english = RegardBands.Describe(value);
         switch (english)
         {
            case "oathbound devotion": return CrText.T("{=CR_ENC_BandOathboundDevotion}oathbound devotion");
            case "unshakable devotion": return CrText.T("{=CR_ENC_BandUnshakableDevotion}unshakable devotion");
            case "most cherished ally": return CrText.T("{=CR_ENC_BandMostCherishedAlly}most cherished ally");
            case "profound admiration": return CrText.T("{=CR_ENC_BandProfoundAdmiration}profound admiration");
            case "deep affection": return CrText.T("{=CR_ENC_BandDeepAffection}deep affection");
            case "genuine regard": return CrText.T("{=CR_ENC_BandGenuineRegard}genuine regard");
            case "friendly regard": return CrText.T("{=CR_ENC_BandFriendlyRegard}friendly regard");
            case "cordial regard": return CrText.T("{=CR_ENC_BandCordialRegard}cordial regard");
            case "neutral": return CrText.T("{=CR_ENC_BandNeutral}neutral");
            case "wary": return CrText.T("{=CR_ENC_BandWary}wary");
            case "quiet distrust": return CrText.T("{=CR_ENC_BandQuietDistrust}quiet distrust");
            case "ill-disposed": return CrText.T("{=CR_ENC_BandIllDisposed}ill-disposed");
            case "bitter grudge": return CrText.T("{=CR_ENC_BandBitterGrudge}bitter grudge");
            case "open enmity": return CrText.T("{=CR_ENC_BandOpenEnmity}open enmity");
            case "mortal foe": return CrText.T("{=CR_ENC_BandMortalFoe}mortal foe");
            case "implacable hatred": return CrText.T("{=CR_ENC_BandImplacableHatred}implacable hatred");
            default: return english;
         }
      }

      /// <summary>CompanionHappiness.Describe(score), mapped from the band the game decides on rather than from its English.</summary>
      internal static string Happiness(int score)
      {
         switch (CompanionHappiness.Band(score))
         {
            case HappinessBand.Devoted: return CrText.T("{=CR_ENC_HappinessDevoted}devoted to your service");
            case HappinessBand.Content: return CrText.T("{=CR_ENC_HappinessContent}content in your service");
            case HappinessBand.Restless: return CrText.T("{=CR_ENC_HappinessRestless}restless, their patience thinning");
            default:
               return CompanionHappiness.WantsToLeave(score)
                  ? CrText.T("{=CR_ENC_HappinessLeaving}bitterly unhappy, they mean to leave you")
                  : CrText.T("{=CR_ENC_HappinessDisgruntled}disgruntled, and speaking of leaving");
         }
      }
   }
}
