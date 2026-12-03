// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the reasons the encyclopedia gives under "Friends and enemies, and why" and in the
// houses list, as PairRegardReader builds them from this mod's own ledgers, in the player's language. The Line each trace
// carries (the speaker's side, for the prompt) stays English; this edge words the PageLine. A trace another mod feeds
// through CrPairRegard brings its own page line, which is that mod's text and is left untouched. One id per sentence, the
// woman's and the man's forms apart, dated and undated apart; the kinsman's word, the age ("9 years ago") and the stored
// cause or summary are the pieces inside.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The page lines of the pair regard reasons this mod builds, worded in the player's language.</summary>
   internal static class PairRegardText
   {
      /// <summary>"had her father Garios executed (9 years ago)": a kinsman the other had executed, from the speaker's side.</summary>
      internal static string KinExecuted(bool speakerIsFemale, PairKin kin, string kinName, int? yearsAgo)
      {
         (string, object)[] vars = {("KIN", Kin(kin)), ("NAME", kinName), ("AGE", yearsAgo == null ? "" : Age(yearsAgo.Value))};
         if (yearsAgo == null)
            return speakerIsFemale ? CrText.T("{=CR_ENC_PairExecutedShe}had her {KIN} {NAME} executed", vars) : CrText.T("{=CR_ENC_PairExecutedHe}had his {KIN} {NAME} executed", vars);

         return speakerIsFemale ? CrText.T("{=CR_ENC_PairExecutedDatedShe}had her {KIN} {NAME} executed ({AGE})", vars) : CrText.T("{=CR_ENC_PairExecutedDatedHe}had his {KIN} {NAME} executed ({AGE})", vars);
      }

      /// <summary>"killed her father Garios (9 years ago)": a kinsman the other killed, from the speaker's side.</summary>
      internal static string KinKilled(bool speakerIsFemale, PairKin kin, string kinName, int? yearsAgo)
      {
         (string, object)[] vars = {("KIN", Kin(kin)), ("NAME", kinName), ("AGE", yearsAgo == null ? "" : Age(yearsAgo.Value))};
         if (yearsAgo == null)
            return speakerIsFemale ? CrText.T("{=CR_ENC_PairKilledShe}killed her {KIN} {NAME}", vars) : CrText.T("{=CR_ENC_PairKilledHe}killed his {KIN} {NAME}", vars);

         return speakerIsFemale ? CrText.T("{=CR_ENC_PairKilledDatedShe}killed her {KIN} {NAME} ({AGE})", vars) : CrText.T("{=CR_ENC_PairKilledDatedHe}killed his {KIN} {NAME} ({AGE})", vars);
      }

      /// <summary>The speaker's own grudge against the other: the stored cause follows.</summary>
      internal static string Grudge(string cause) => CrText.T("{=CR_ENC_PairGrudge}a grudge: {CAUSE}", ("CAUSE", cause));

      /// <summary>What the speaker owes the other: the stored cause follows.</summary>
      internal static string Debt(string cause) => CrText.T("{=CR_ENC_PairDebt}a debt of gratitude: {CAUSE}", ("CAUSE", cause));

      /// <summary>A stored sentence of the world's past, dated.</summary>
      internal static string Past(string summary, int yearsAgo) => CrText.T("{=CR_ENC_PairPast}{SUMMARY} ({AGE})", ("SUMMARY", summary), ("AGE", Age(yearsAgo)));

      /// <summary>How long ago, in the player's language: "within the past year", "a year ago", "9 years ago".</summary>
      internal static string Age(int yearsAgo)
         => yearsAgo <= 0 ? CrText.T("{=CR_ENC_PairAgeWithinYear}within the past year")
            : yearsAgo == 1 ? CrText.T("{=CR_ENC_PairAgeOneYear}a year ago")
            : CrText.T("{=CR_ENC_PairAgeYears}{YEARS} years ago", ("YEARS", yearsAgo));

      /// <summary>A kinsman's word in the player's language.</summary>
      internal static string Kin(PairKin kin)
      {
         switch (kin)
         {
            case PairKin.Father: return CrText.T("{=CR_ENC_PairKinFather}father");
            case PairKin.Mother: return CrText.T("{=CR_ENC_PairKinMother}mother");
            case PairKin.Wife: return CrText.T("{=CR_ENC_PairKinWife}wife");
            case PairKin.Husband: return CrText.T("{=CR_ENC_PairKinHusband}husband");
            case PairKin.Daughter: return CrText.T("{=CR_ENC_PairKinDaughter}daughter");
            case PairKin.Son: return CrText.T("{=CR_ENC_PairKinSon}son");
            case PairKin.Sister: return CrText.T("{=CR_ENC_PairKinSister}sister");
            case PairKin.Brother: return CrText.T("{=CR_ENC_PairKinBrother}brother");
            default: return kin.ToString();
         }
      }
   }
}
