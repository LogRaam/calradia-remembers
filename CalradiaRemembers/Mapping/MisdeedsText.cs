// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the Misdeeds section of the player's page, in the player's language. MisdeedsPagePolicy
// (Logic) writes the English and feeds the tests, so it stays as it is; this edge words the key it exposes (MisdeedSaying)
// with CrText.T. One id per deed and per sex of the victim where the words differ. The date is a {TAIL} inside the
// sentence ("in spring 1091", "twice, the first in ..., the last in ...", "four times, ..."), its own text, so a translator
// places it where the language wants it; names and years stay as the page already tells them.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Trauma;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The Misdeeds section as the player reads it: the key of the Logic policy, worded in the player's language.</summary>
   internal static class MisdeedsText
   {
      /// <summary>One line of the Misdeeds section.</summary>
      internal static string Line(MisdeedFacts deed, string victimName, bool victimIsFemale) => Words(MisdeedsPagePolicy.Saying(deed, victimName, victimIsFemale));

      /// <summary>One saying of the Misdeeds section in the player's language.</summary>
      internal static string Words(MisdeedSaying s)
      {
         switch (s.Kind)
         {
            case MisdeedKind.TookByForce:
               return Said(s, "{=CR_ENC_MisdeedTookByForceShe}You took {NAME} by force while she was your prisoner{TAIL}.", "{=CR_ENC_MisdeedTookByForceHe}You took {NAME} by force while he was your prisoner{TAIL}.");
            case MisdeedKind.Tortured:
               return Said(s, "{=CR_ENC_MisdeedTorturedShe}You tortured {NAME} while she was your prisoner{TAIL}.", "{=CR_ENC_MisdeedTorturedHe}You tortured {NAME} while he was your prisoner{TAIL}.");
            case MisdeedKind.Interrogated:
               return Said(s, "{=CR_ENC_MisdeedInterrogatedShe}You interrogated {NAME} under duress while she was your prisoner{TAIL}.", "{=CR_ENC_MisdeedInterrogatedHe}You interrogated {NAME} under duress while he was your prisoner{TAIL}.");
            case MisdeedKind.Beat:
               return Said(s, "{=CR_ENC_MisdeedBeat}You beat {NAME}{TAIL}.");
            case MisdeedKind.Robbed:
               return Said(s, "{=CR_ENC_MisdeedRobbed}You robbed {NAME} by force{TAIL}.");
            case MisdeedKind.Murdered:
               return Said(s, "{=CR_ENC_MisdeedMurdered}You killed {NAME} outside of battle{TAIL}.");
            case MisdeedKind.Executed:
               return Said(s, "{=CR_ENC_MisdeedExecuted}You had {NAME} put to death{TAIL}.");
            case MisdeedKind.BrokeWord:
               return Said(s, "{=CR_ENC_MisdeedBrokeWordShe}You broke your word to {NAME} on a task she gave you{TAIL}.", "{=CR_ENC_MisdeedBrokeWordHe}You broke your word to {NAME} on a task he gave you{TAIL}.");
            case MisdeedKind.HandedToEnemy:
               return Said(s, "{=CR_ENC_MisdeedHandedToEnemyShe}You handed {NAME} over to her enemies while she was your prisoner{TAIL}.", "{=CR_ENC_MisdeedHandedToEnemyHe}You handed {NAME} over to his enemies while he was your prisoner{TAIL}.");
            case MisdeedKind.Unfaithful:
               return Said(s, "{=CR_ENC_MisdeedUnfaithful}You were unfaithful to {NAME}{TAIL}.");
            case MisdeedKind.LayWithSpouseOf:
               return Said(s, "{=CR_ENC_MisdeedLayWithSpouseOfShe}You lay with {NAME}'s husband{TAIL}.", "{=CR_ENC_MisdeedLayWithSpouseOfHe}You lay with {NAME}'s wife{TAIL}.");
            case MisdeedKind.StoleSpouse:
               return Said(s, "{=CR_ENC_MisdeedStoleSpouseShe}You took {NAME}'s husband from her{TAIL}.", "{=CR_ENC_MisdeedStoleSpouseHe}You took {NAME}'s wife from him{TAIL}.");
            case MisdeedKind.ForsookRealm:
               return Said(s, "{=CR_ENC_MisdeedForsookRealm}You forsook your oath to {NAME}{TAIL}.");
            case MisdeedKind.RaidedInWar:
               return Said(s, "{=CR_ENC_MisdeedRaidedInWar}You raided {NAME} in a war against its realm{TAIL}.");
            case MisdeedKind.RaidedAtPeace:
               return Said(s, "{=CR_ENC_MisdeedRaidedAtPeace}You fell on {NAME} when it was at peace with you{TAIL}.");
            case MisdeedKind.Devastated:
               return Said(s, "{=CR_ENC_MisdeedDevastated}You devastated {NAME} after taking it{TAIL}.");
            case MisdeedKind.Pillaged:
               return Said(s, "{=CR_ENC_MisdeedPillaged}You gave {NAME} to your men to pillage after taking it{TAIL}.");
            case MisdeedKind.Extorted:
               return Said(s, "{=CR_ENC_MisdeedExtorted}You extorted {NAME}{TAIL}.");
            case MisdeedKind.BrokeExtortionBargain:
               return Said(s, "{=CR_ENC_MisdeedBrokeExtortionBargainShe}You took {NAME}'s coin to spare her lands, then raided them{TAIL}.", "{=CR_ENC_MisdeedBrokeExtortionBargainHe}You took {NAME}'s coin to spare his lands, then raided them{TAIL}.");
            case MisdeedKind.ExposedSecret:
               return Said(s, "{=CR_ENC_MisdeedExposedSecret}You told the world of {NAME}'s hidden affair{TAIL}.");
            case MisdeedKind.BrokeSecretBargain:
               return Said(s, "{=CR_ENC_MisdeedBrokeSecretBargainShe}You took {NAME}'s coin for your silence, then told her secret{TAIL}.", "{=CR_ENC_MisdeedBrokeSecretBargainHe}You took {NAME}'s coin for your silence, then told his secret{TAIL}.");
            case MisdeedKind.Tormented:
            default:
               return Said(s, "{=CR_ENC_MisdeedTormentedShe}You tormented {NAME} while she was your prisoner{TAIL}.", "{=CR_ENC_MisdeedTormentedHe}You tormented {NAME} while he was your prisoner{TAIL}.");
         }
      }

      #region private

      // The sentence picked by the sex of the victim, then worded with the date tail.
      private static string Said(MisdeedSaying s, string she, string he) => CrText.T(s.VictimIsFemale ? she : he, Vars(s));

      private static string Said(MisdeedSaying s, string text) => CrText.T(text, Vars(s));

      private static (string, object)[] Vars(MisdeedSaying s) => new (string, object)[] {("NAME", s.Victim), ("TAIL", Tail(s))};

      private static string Tail(MisdeedSaying s)
      {
         switch (s.When)
         {
            case MisdeedWhen.Once:
               return CrText.T("{=CR_ENC_MisdeedTailOnce}, in {WHEN}", ("WHEN", HeartText.When(s.Days[0])));
            case MisdeedWhen.Twice:
               return CrText.T("{=CR_ENC_MisdeedTailTwice}, twice, {SPAN}", ("SPAN", HeartText.Span(s.Days[0], s.Days[s.Days.Count - 1])));
            case MisdeedWhen.Many:
               return CrText.T("{=CR_ENC_MisdeedTailMany}, {COUNT} times, {SPAN}", ("COUNT", HeartText.CountWord(s.Days.Count)), ("SPAN", HeartText.Span(s.Days[0], s.Days[s.Days.Count - 1])));
            default:
               return "";
         }
      }

      #endregion
   }
}
