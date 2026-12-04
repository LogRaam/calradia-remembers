// Code written by Gabriel Mailhot, 04/12/2026.
// The status line of a companion's errand, in the player's language. AdaletNamluda55 (Discord, 04/12/2026, Turkish
// translation, v2.9.1) met English after translating every file: this line was composed by a Logic formatter, out of reach
// of the game's translation, and the untranslated-text map could not see it until 82f22fa. This renders the same sentences
// by key, as QuestOfferView does for the task offer (batch J2). Each purpose has its own whole sentence, so a translator is
// never handed a verb phrase to graft onto another sentence.
//
// CompanionErrandJournalText.BuildStatusLine stays the English specification (its tests pin what it says);
// CompanionErrandJournalTextTranslationTests checks that every key's English, filled, is what it writes.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Companions;

#endregion

namespace CalradiaRemembers.Missions
{
   /// <summary>The journal line telling where a companion's errand stands, in the player's language.</summary>
   internal static class CompanionErrandJournalView
   {
      /// <summary>Where the errand stands: riding out, arrived, riding back, or waylaid.</summary>
      internal static string StatusLine(CompanionMissionType type, CompanionErrandPhase phase, string companionName, string destinationName)
      {
         string name = string.IsNullOrWhiteSpace(companionName) ? CrText.T("{=CR_ERRAND_YourCompanion}Your companion") : companionName;
         string town = string.IsNullOrWhiteSpace(destinationName) ? CrText.T("{=CR_ERRAND_ATown}a town") : destinationName;

         switch (phase)
         {
            case CompanionErrandPhase.Outbound: return Outbound(type, name, town);
            case CompanionErrandPhase.Lingering: return CrText.T("{=CR_ERRAND_Reached}{NAME} has reached {TOWN}.", ("NAME", name), ("TOWN", town));
            case CompanionErrandPhase.Returning: return CrText.T("{=CR_ERRAND_Returning}{NAME} is on the way back to you.", ("NAME", name));
            case CompanionErrandPhase.AwaitingReunion: return CrText.T("{=CR_ERRAND_Waylaid}{NAME} was waylaid and taken captive; the errand waits until they are freed.", ("NAME", name));
            default: return CrText.T("{=CR_ERRAND_Away}{NAME} is away on an errand.", ("NAME", name));
         }
      }

      #region private

      private static string Outbound(CompanionMissionType type, string name, string town)
      {
         switch (type)
         {
            case CompanionMissionType.Spy: return CrText.T("{=CR_ERRAND_OutboundSpy}{NAME} rides for {TOWN} to scout it.", ("NAME", name), ("TOWN", town));
            case CompanionMissionType.Steal: return CrText.T("{=CR_ERRAND_OutboundSteal}{NAME} rides for {TOWN} to steal something worth bringing home.", ("NAME", name), ("TOWN", town));
            case CompanionMissionType.Barter: return CrText.T("{=CR_ERRAND_OutboundBarter}{NAME} rides for {TOWN} to trade for a profit.", ("NAME", name), ("TOWN", town));
            case CompanionMissionType.Envoy: return CrText.T("{=CR_ERRAND_OutboundEnvoy}{NAME} rides for {TOWN} to carry your word as an envoy.", ("NAME", name), ("TOWN", town));
            default: return CrText.T("{=CR_ERRAND_OutboundNews}{NAME} rides for {TOWN} to bring back news.", ("NAME", name), ("TOWN", town));
         }
      }

      #endregion
   }
}
