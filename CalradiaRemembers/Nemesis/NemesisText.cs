// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the Nemesis dossier of a character's page (and of the chat's dossier), in the player's
// language. NemesisDossierBuilder (Logic) writes the English and feeds the tests, so it stays as it is; this edge words the
// key it exposes (NemesisSaying) with CrText.T. It lives with NemesisDossierFactory, the one path the page, the chat dossier
// and cr.nemesis all read, so none of them can word it twice. One id per sentence. His name, culture and region, the
// counts and the stored history sentences stay as the page already tells them.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Nemesis;

#endregion

namespace CalradiaRemembers.Nemesis
{
    /// <summary>The Nemesis dossier as the player reads it: the key of the Logic builder, worded in the player's language.</summary>
    internal static class NemesisText
    {
        /// <summary>The cream header, or empty when this hero is not an encountered nemesis.</summary>
        internal static string Label(int timesEncountered)
            => NemesisDossierBuilder.BuildLabel(timesEncountered).Length == 0 ? "" : CrText.T("{=CR_ENC_NemesisLabel}Nemesis:");

        /// <summary>The bullet list, or empty when he is not an encountered nemesis.</summary>
        internal static string Items(NemesisDossierBuilder.NemesisDossierFacts facts)
        {
            IReadOnlyList<NemesisSaying> says = NemesisDossierBuilder.Sayings(facts);

            return says.Count == 0 ? "" : string.Join("\n", says.Select(s => "• " + Words(s)));
        }

        /// <summary>One saying of the dossier in the player's language.</summary>
        internal static string Words(NemesisSaying s)
        {
            var vars = new (string, object)[] {("NAME", s.Name), ("CULTURE", s.Culture), ("REGION", s.Region), ("COUNT", s.Count)};
            switch (s.Phrase)
            {
                case NemesisPhrase.IdentityCultureRegion: return CrText.T("{=CR_ENC_NemesisIdentityCultureRegion}{NAME} leads a band of {CULTURE}, haunting the country around {REGION}.", vars);
                case NemesisPhrase.IdentityCulture: return CrText.T("{=CR_ENC_NemesisIdentityCulture}{NAME} leads a band of {CULTURE}.", vars);
                case NemesisPhrase.IdentityRegion: return CrText.T("{=CR_ENC_NemesisIdentityRegion}{NAME} is a bandit boss haunting the country around {REGION}.", vars);
                case NemesisPhrase.IdentityBare: return CrText.T("{=CR_ENC_NemesisIdentityBare}{NAME} is a bandit boss you have crossed paths with.", vars);
                case NemesisPhrase.CrossedOnce: return CrText.T("{=CR_ENC_NemesisCrossedOnce}You have crossed his path once.");
                case NemesisPhrase.CrossedMany: return CrText.T("{=CR_ENC_NemesisCrossedMany}You have crossed his path {COUNT} times.", vars);
                case NemesisPhrase.RecapturedOnce: return CrText.T("{=CR_ENC_NemesisRecapturedOnce}He recaptured you once, after you had escaped his hold.");
                case NemesisPhrase.RecapturedMany: return CrText.T("{=CR_ENC_NemesisRecapturedMany}He has recaptured you {COUNT} times, after you had escaped his hold.", vars);
                default: return s.Text;
            }
        }

        /// <summary>The country he haunts when it is the open wilds, in the player's language.</summary>
        internal static string Wilds() => CrText.T("{=CR_ENC_NemesisWilds}the wilds");
    }
}
