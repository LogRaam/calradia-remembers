// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the Trauma section of a character's page, in the player's language. TraumaPagePolicy
// (Logic) writes the English and feeds the tests, so it stays as it is; this edge words the key it exposes (TraumaSaying)
// with CrText.T. One id per sentence: who did it, a named or a faceless captor, the sex of the victim. The verb ("tortured",
// "beaten down") is its own text per sex, since a participle agrees with the victim in many languages; the date is part of
// the sentence. Names and years stay as the page already tells them.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Trauma;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The Trauma section as the player reads it: the key of the Logic policy, worded in the player's language.</summary>
   internal static class TraumaText
   {
      /// <summary>One line of the Trauma section of a character's page.</summary>
      internal static string Line(TraumaRecord r, bool victimIsFemale, string captorName) => Words(TraumaPagePolicy.Saying(r, victimIsFemale, captorName));

      /// <summary>One saying of the Trauma section in the player's language.</summary>
      internal static string Words(TraumaSaying s)
      {
         var vars = new (string, object)[] {("VERB", Verb(s.Kind, s.Female)), ("WHEN", HeartText.When(s.Day)), ("CAPTOR", s.Captor)};

         switch (s.Phrase)
         {
            case TraumaPhrase.ByYouAlone:
               return s.Female ? CrText.T("{=CR_ENC_TraumaByYouAloneShe}She was {VERB} by you, in {WHEN}.", vars) : CrText.T("{=CR_ENC_TraumaByYouAloneHe}He was {VERB} by you, in {WHEN}.", vars);
            case TraumaPhrase.ByYouWhilePrisoner:
               return s.Female ? CrText.T("{=CR_ENC_TraumaByYouWhilePrisonerShe}She was {VERB} by you while your prisoner, in {WHEN}.", vars) : CrText.T("{=CR_ENC_TraumaByYouWhilePrisonerHe}He was {VERB} by you while your prisoner, in {WHEN}.", vars);
            case TraumaPhrase.ByYourHandsForced:
               if (s.Captor != null) return s.Female ? CrText.T("{=CR_ENC_TraumaByYourHandsForcedNamedShe}She was {VERB} by your own hands, forced on you by {CAPTOR}, while you were both held captive, in {WHEN}.", vars) : CrText.T("{=CR_ENC_TraumaByYourHandsForcedNamedHe}He was {VERB} by your own hands, forced on you by {CAPTOR}, while you were both held captive, in {WHEN}.", vars);

               return s.Female ? CrText.T("{=CR_ENC_TraumaByYourHandsForcedFacelessShe}She was {VERB} by your own hands, forced on you by her captors, while you were both held captive, in {WHEN}.", vars) : CrText.T("{=CR_ENC_TraumaByYourHandsForcedFacelessHe}He was {VERB} by your own hands, forced on you by his captors, while you were both held captive, in {WHEN}.", vars);
            case TraumaPhrase.ByCaptor:
               if (s.Captor != null) return s.Female ? CrText.T("{=CR_ENC_TraumaByCaptorNamedShe}She was {VERB} by {CAPTOR} while held captive, before your eyes, in {WHEN}.", vars) : CrText.T("{=CR_ENC_TraumaByCaptorNamedHe}He was {VERB} by {CAPTOR} while held captive, before your eyes, in {WHEN}.", vars);

               return s.Female ? CrText.T("{=CR_ENC_TraumaByCaptorFacelessShe}She was {VERB} by her captors while held captive, before your eyes, in {WHEN}.", vars) : CrText.T("{=CR_ENC_TraumaByCaptorFacelessHe}He was {VERB} by his captors while held captive, before your eyes, in {WHEN}.", vars);
            case TraumaPhrase.ByCaptorsMen:
               if (s.Captor != null) return s.Female ? CrText.T("{=CR_ENC_TraumaByCaptorsMenNamedShe}She was {VERB} by the men of {CAPTOR} while held captive, before your eyes, in {WHEN}.", vars) : CrText.T("{=CR_ENC_TraumaByCaptorsMenNamedHe}He was {VERB} by the men of {CAPTOR} while held captive, before your eyes, in {WHEN}.", vars);

               return s.Female ? CrText.T("{=CR_ENC_TraumaByCaptorsMenFacelessShe}She was {VERB} by her captors' men while held captive, before your eyes, in {WHEN}.", vars) : CrText.T("{=CR_ENC_TraumaByCaptorsMenFacelessHe}He was {VERB} by his captors' men while held captive, before your eyes, in {WHEN}.", vars);
            default: return s.Phrase.ToString();
         }
      }

      /// <summary>What was done, in the player's language, by the sex of the victim.</summary>
      internal static string Verb(TraumaKind kind, bool female)
      {
         switch (kind)
         {
            case TraumaKind.Tortured: return female ? CrText.T("{=CR_ENC_TraumaVerbTorturedShe}tortured") : CrText.T("{=CR_ENC_TraumaVerbTorturedHe}tortured");
            case TraumaKind.Assaulted: return female ? CrText.T("{=CR_ENC_TraumaVerbAssaultedShe}assaulted") : CrText.T("{=CR_ENC_TraumaVerbAssaultedHe}assaulted");
            case TraumaKind.Interrogated: return female ? CrText.T("{=CR_ENC_TraumaVerbInterrogatedShe}harshly interrogated") : CrText.T("{=CR_ENC_TraumaVerbInterrogatedHe}harshly interrogated");
            case TraumaKind.Tormented: return female ? CrText.T("{=CR_ENC_TraumaVerbTormentedShe}tormented") : CrText.T("{=CR_ENC_TraumaVerbTormentedHe}tormented");
            case TraumaKind.Beaten: return female ? CrText.T("{=CR_ENC_TraumaVerbBeatenShe}beaten down") : CrText.T("{=CR_ENC_TraumaVerbBeatenHe}beaten down");
            case TraumaKind.Robbed: return female ? CrText.T("{=CR_ENC_TraumaVerbRobbedShe}robbed at swordpoint") : CrText.T("{=CR_ENC_TraumaVerbRobbedHe}robbed at swordpoint");
            default: return kind.ToString();
         }
      }
   }
}
