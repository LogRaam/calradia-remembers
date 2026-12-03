// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the Standing accords rows of a character's page (a tribute, a stipend, a pact, a
// hostage, a ward), in the player's language. CouncilAccordPanelText (Logic) writes the English and feeds the tests, so it
// stays as it is; its facts are plain numbers and names, so this edge words them directly with CrText.T. One id per
// sentence, with and without the term that remains: the term is a parenthesis of its own ("(5 days remain)"), a variable
// inside the sentence so a translator places it. Names, amounts and days stay as the page already tells them.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Assemblies;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The Standing accords rows as the player reads them, worded in the player's language.</summary>
   internal static class AccordText
   {
      /// <summary>A tribute this hero pays the player daily; the note that they have fallen behind when MissedDays is above zero.</summary>
      internal static string TributeOwed(CouncilAccordPanelText.TributeLine facts)
      {
         if (facts == null) return "";

         (string, object)[] vars = {("AMOUNT", facts.AmountPerDay), ("TERM", Term(facts.DaysRemaining))};
         string line = facts.DaysRemaining > 0
            ? CrText.T("{=CR_ENC_AccordTributeTerm}Owes you a tribute of {AMOUNT} denars a day, sworn at a parley {TERM}.", vars)
            : CrText.T("{=CR_ENC_AccordTribute}Owes you a tribute of {AMOUNT} denars a day, sworn at a parley.", vars);

         return facts.MissedDays > 0 ? line + " " + CrText.T("{=CR_ENC_AccordTributeBehind}They have fallen behind on it lately.") : line;
      }

      /// <summary>A stipend the player pays this hero daily.</summary>
      internal static string StipendReceived(int amountPerDay, int daysRemaining)
      {
         (string, object)[] vars = {("AMOUNT", amountPerDay), ("TERM", Term(daysRemaining))};

         return daysRemaining > 0
            ? CrText.T("{=CR_ENC_AccordStipendTerm}Receives a stipend of {AMOUNT} denars a day from you, settled at a council {TERM}.", vars)
            : CrText.T("{=CR_ENC_AccordStipend}Receives a stipend of {AMOUNT} denars a day from you, settled at a council.", vars);
      }

      /// <summary>A non-aggression pact binding this hero's realm and the player's.</summary>
      internal static string Pact(int daysRemaining)
         => daysRemaining > 0
            ? CrText.T("{=CR_ENC_AccordPactTerm}Bound to you by a non-aggression pact, sworn at a parley {TERM}.", ("TERM", Term(daysRemaining)))
            : CrText.T("{=CR_ENC_AccordPact}Bound to you by a non-aggression pact, sworn at a parley.");

      /// <summary>This hero is the hostage the player holds.</summary>
      internal static string HeldAsHostage(int daysRemaining)
         => daysRemaining > 0
            ? CrText.T("{=CR_ENC_AccordHeldTerm}Held by you as a hostage of their house's good faith, given at a parley {TERM}. If their house takes arms against you, they are forfeit to your dungeon.", ("TERM", Term(daysRemaining)))
            : CrText.T("{=CR_ENC_AccordHeld}Held by you as a hostage of their house's good faith, given at a parley. If their house takes arms against you, they are forfeit to your dungeon.");

      /// <summary>This hero's house gave a hostage to the player, named where known.</summary>
      internal static string HostageGiven(string hostageName, int daysRemaining)
      {
         (string, object)[] vars = {("HOSTAGE", string.IsNullOrWhiteSpace(hostageName) ? CrText.T("{=CR_ENC_AccordOneOfTheirKin}one of their kin") : hostageName.Trim()), ("TERM", Term(daysRemaining))};

         return daysRemaining > 0
            ? CrText.T("{=CR_ENC_AccordGivenTerm}Gave {HOSTAGE} to you as a hostage of good faith, sworn at a parley {TERM}. If their house breaks faith, {HOSTAGE} is forfeit to you.", vars)
            : CrText.T("{=CR_ENC_AccordGiven}Gave {HOSTAGE} to you as a hostage of good faith, sworn at a parley. If their house breaks faith, {HOSTAGE} is forfeit to you.", vars);
      }

      /// <summary>This hero is a ward the player's council sponsored, mentored by another clan member.</summary>
      internal static string WardAsProtege(string mentorName)
         => CrText.T("{=CR_ENC_AccordWardProtege}Fostered as a ward, mentored by {MENTOR}, sponsored at your council.",
                     ("MENTOR", string.IsNullOrWhiteSpace(mentorName) ? CrText.T("{=CR_ENC_AccordOneOfYourClan}one of your clan") : mentorName.Trim()));

      /// <summary>This hero mentors a ward the player's council sponsored.</summary>
      internal static string WardAsMentor(string protegeName)
         => CrText.T("{=CR_ENC_AccordWardMentor}Mentors {WARD} as a ward, sponsored at your council.",
                     ("WARD", string.IsNullOrWhiteSpace(protegeName) ? CrText.T("{=CR_ENC_AccordAYoungCompanion}a young companion") : protegeName.Trim()));

      // The parenthetical remaining term, singular-aware; empty when the term is spent or unknown (the frame without it is used).
      private static string Term(int daysRemaining)
      {
         if (daysRemaining <= 0) return "";

         return daysRemaining == 1
            ? CrText.T("{=CR_ENC_AccordTermOne}(1 day remains)")
            : CrText.T("{=CR_ENC_AccordTermMany}({DAYS} days remain)", ("DAYS", daysRemaining));
      }
   }
}
