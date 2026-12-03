// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the line of a house standing on the vanilla number alone ("Hertogi and Ulfhild trust each
// other deeply (+42); their realms are at war"), in the player's language. ClanRegardListPolicy (Logic) writes the English and
// feeds the tests, so it stays as it is; this edge words the key it exposes (ClanRegardHeads).

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The houses list's own words, by key, in the player's language.</summary>
   internal static class HousesText
   {
      /// <summary>The line of a house standing on the vanilla number alone, the war on the same line.</summary>
      internal static string Heads(ClanRegardHeads k)
      {
         (string, object)[] vars = {("LORD", k.Lord), ("OTHER", k.OtherLord), ("RELATION", k.Relation.ToString("+#;-#;0"))};
         string line = k.Named ? Named(k.How, vars) : Unnamed(k.How, vars);

         return k.AtWar ? CrText.T("{=CR_ENC_HeadsAtWar}{LINE}; their realms are at war", ("LINE", line)) : line;
      }

      private static string Named(HeadsHow how, (string, object)[] vars)
      {
         switch (how)
         {
            case HeadsHow.TrustDeeply: return CrText.T("{=CR_ENC_HeadsNamedTrustDeeply}{LORD} and {OTHER} trust each other deeply ({RELATION})", vars);
            case HeadsHow.GoodRegard: return CrText.T("{=CR_ENC_HeadsNamedGoodRegard}{LORD} and {OTHER} hold each other in good regard ({RELATION})", vars);
            case HeadsHow.QuietlyDistrust: return CrText.T("{=CR_ENC_HeadsNamedQuietlyDistrust}{LORD} and {OTHER} quietly distrust each other ({RELATION})", vars);
            case HeadsHow.Resent: return CrText.T("{=CR_ENC_HeadsNamedResent}{LORD} and {OTHER} resent each other ({RELATION})", vars);
            default: return how.ToString();
         }
      }

      private static string Unnamed(HeadsHow how, (string, object)[] vars)
      {
         switch (how)
         {
            case HeadsHow.TrustDeeply: return CrText.T("{=CR_ENC_HeadsUnnamedTrustDeeply}Their heads of house trust each other deeply ({RELATION})", vars);
            case HeadsHow.GoodRegard: return CrText.T("{=CR_ENC_HeadsUnnamedGoodRegard}Their heads of house hold each other in good regard ({RELATION})", vars);
            case HeadsHow.QuietlyDistrust: return CrText.T("{=CR_ENC_HeadsUnnamedQuietlyDistrust}Their heads of house quietly distrust each other ({RELATION})", vars);
            case HeadsHow.Resent: return CrText.T("{=CR_ENC_HeadsUnnamedResent}Their heads of house resent each other ({RELATION})", vars);
            default: return how.ToString();
         }
      }
   }
}
