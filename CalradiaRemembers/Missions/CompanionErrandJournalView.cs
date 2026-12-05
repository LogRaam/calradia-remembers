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

      /// <summary>The journal entry's title, e.g. "Errand: Martira".</summary>
      internal static string Title(string companionName)
         => CrText.T("{=CR_ERRAND_Title}Errand: {NAME}", ("NAME", NameOrFallback(companionName)));

      /// <summary>Closing line when the companion made it home and reported in.</summary>
      internal static string ReturnedLine(string companionName)
         => CrText.T("{=CR_ERRAND_Returned}{NAME} has returned and reported in.", ("NAME", NameOrFallback(companionName)));

      /// <summary>
      ///   Closing line when the companion was recalled and abandoned the errand. <paramref name="reason" /> is one of the fixed
      ///   English reasons the callers give (see <see cref="Reason" />); none, or a blank one, reads as a clean single sentence.
      /// </summary>
      internal static string RecalledLine(string companionName, string reason)
      {
         string name = NameOrFallback(companionName);

         return string.IsNullOrWhiteSpace(reason)
            ? CrText.T("{=CR_ERRAND_Recalled}{NAME} abandoned the errand and returned to you.", ("NAME", name))
            : CrText.T("{=CR_ERRAND_RecalledWhy}{NAME} abandoned the errand and returned to you ({REASON}).", ("NAME", name), ("REASON", Reason(reason.Trim())));
      }

      /// <summary>The closing note of a mirror whose errand is no longer tracked (found stale at a session launch).</summary>
      internal static string NotTracked() => CrText.T("{=CR_ERRAND_NotTracked}The errand is no longer tracked.");

      #region private

      /// <summary>
      ///   A recall reason in the player's language. The callers give a small fixed set of English reasons (the same words the
      ///   Logic formatter appends); one never seen here is shown as it came.
      /// </summary>
      private static string Reason(string english)
      {
         switch (english)
         {
            case "as your letter ordered": return CrText.T("{=CR_ERRAND_ReasonLetter}as your letter ordered");
            case "no longer of your clan": return CrText.T("{=CR_ERRAND_ReasonNotOfClan}no longer of your clan");
            case "made their own way back": return CrText.T("{=CR_ERRAND_ReasonOwnWay}made their own way back");
            default: return english;
         }
      }

      private static string NameOrFallback(string companionName)
         => string.IsNullOrWhiteSpace(companionName) ? CrText.T("{=CR_ERRAND_YourCompanion}Your companion") : companionName;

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
