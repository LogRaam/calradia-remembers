// Code written by Gabriel Mailhot, 04/12/2026.
// The window and the notice of leaving one's house to wed a ruler, in the player's language. AdaletNamluda55 (Discord,
// 04/12/2026, Turkish translation, v2.9.1) met English after translating every file: these were composed by a Logic
// formatter, out of reach of the game's translation, and the untranslated-text map could not see them until 82f22fa. This
// renders the same sentences by key, as QuestOfferView does for the task offer (batch J2). The pronoun is chosen by key, not
// handed in as a variable, so a translator can inflect the whole sentence.
//
// LeaveHouseWording stays the English specification (LeaveHouseWordingTests pins what it says); LeaveHouseWordingTranslationTests
// checks that every key's English, filled, is what it writes.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Marriage;

#endregion

namespace CalradiaRemembers.Verbs
{
   /// <summary>The road-choice window's title and button, and the notice that a road was chosen.</summary>
   internal static class LeaveHouseView
   {
      /// <summary>The road-choice window's title.</summary>
      internal static string InquiryTitle(LeaveHouseWordingFacts f)
         => CrText.T("{=CR_LEAVEHOUSE_InquiryTitle}Wed {RULER}: choose your road", ("RULER", f.RulerName));

      /// <summary>The window's confirm button.</summary>
      internal static string ConfirmButton() => CrText.T("{=CR_LEAVEHOUSE_ConfirmButton}Take this road");

      /// <summary>The notice that the road was chosen and what will happen once the conversation is over.</summary>
      internal static string ChosenNotice(LeaveHouseRoad road, LeaveHouseWordingFacts f)
      {
         if (road == LeaveHouseRoad.ThroughTheHeir)
            return CrText.T("{=CR_LEAVEHOUSE_ChosenHeir}You will hand {HOUSE} to your heir and wed {RULER} once this conversation is over and you are back at the map or a town's menu.",
                            ("HOUSE", f.PlayerHouse), ("RULER", f.RulerName));

         return f.RulerIsFemale
            ? CrText.T("{=CR_LEAVEHOUSE_ChosenGiveAllHer}You will give {RULER} your lands and gold and wed her once this conversation is over and you are back at the map or a town's menu.", ("RULER", f.RulerName))
            : CrText.T("{=CR_LEAVEHOUSE_ChosenGiveAllHim}You will give {RULER} your lands and gold and wed him once this conversation is over and you are back at the map or a town's menu.", ("RULER", f.RulerName));
      }
   }
}
