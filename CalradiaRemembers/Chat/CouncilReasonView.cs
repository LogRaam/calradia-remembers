// Code written by Gabriel Mailhot, 04/12/2026.
// Why a council pledge could not be carried out, in the player's language. AdaletNamluda55 (Discord, 04/12/2026, Turkish
// translation, v2.9.1) met English after translating every file: the reason inside "{ACTOR}'s pledge ({DETAIL}) could not
// be carried out: {REASON}" was a plain English string. The reason has two lives. The council's record (the ledger's
// MarkFailed, a note a model reads) keeps the English where it is written, in CouncilLift and in the behaviors that refuse a
// pledge; the sentence put on screen passes the same reason through here. A reason this does not know (a message a service
// composed, a name it cannot place) is shown as it came, in English, never lost.
//
// CouncilReasonTranslationTests checks that every fixed English reason CouncilLift and the pledge behaviors write has its
// case here, and that each key's English is the very words of its case, so the two copies cannot drift apart.

#region

using System.Text.RegularExpressions;
using CalradiaRemembers.Foundation;

#endregion

namespace CalradiaRemembers.Chat
{
   /// <summary>The reasons a council pledge failed, in the player's language, for the screen only.</summary>
   internal static class CouncilReasonView
   {
      /// <summary>The reason as the player reads it: translated when it is one the council writes, else as it came (null stays null).</summary>
      internal static string Shown(string english)
      {
         if (string.IsNullOrWhiteSpace(english)) return english;

         switch (english)
         {
            case "they are already away on an errand.": return CrText.T("{=CR_COUNCIL_ReasonAlreadyAwayOnErrand}they are already away on an errand.");
            case "they already draw a stipend from your coffers.": return CrText.T("{=CR_COUNCIL_ReasonAlreadyDrawStipend}they already draw a stipend from your coffers.");
            case "they already govern another fief.": return CrText.T("{=CR_COUNCIL_ReasonAlreadyGovern}they already govern another fief.");
            case "they already ride in the player's own party.": return CrText.T("{=CR_COUNCIL_ReasonAlreadyInParty}they already ride in the player's own party.");
            case "your two houses are at war; you will not reinforce them now.": return CrText.T("{=CR_COUNCIL_ReasonAtWarNoReinforce}your two houses are at war; you will not reinforce them now.");
            case "your two houses are at war; they will not send you soldiers now.": return CrText.T("{=CR_COUNCIL_ReasonAtWarNoSoldiers}your two houses are at war; they will not send you soldiers now.");
            case "they are away on an errand.": return CrText.T("{=CR_COUNCIL_ReasonAwayOnErrand}they are away on an errand.");
            case "they are away on a mission right now.": return CrText.T("{=CR_COUNCIL_ReasonAwayOnMission}they are away on a mission right now.");
            case "they are away on an errand; recall them before casting them out.": return CrText.T("{=CR_COUNCIL_ReasonAwayRecallFirst}they are away on an errand; recall them before casting them out.");
            case "the player no longer leads a faction that can declare war.": return CrText.T("{=CR_COUNCIL_ReasonCannotDeclareWar}the player no longer leads a faction that can declare war.");
            case "the two named could not lawfully wed (age, kinship, or one is already promised elsewhere).": return CrText.T("{=CR_COUNCIL_ReasonCannotLawfullyWed}the two named could not lawfully wed (age, kinship, or one is already promised elsewhere).");
            case "the player no longer leads a faction that can make peace.": return CrText.T("{=CR_COUNCIL_ReasonCannotMakePeace}the player no longer leads a faction that can make peace.");
            case "their house cannot spare the influence just now.": return CrText.T("{=CR_COUNCIL_ReasonCannotSpareInfluence}their house cannot spare the influence just now.");
            case "the player no longer leads a faction that can strike this pact.": return CrText.T("{=CR_COUNCIL_ReasonCannotStrikePact}the player no longer leads a faction that can strike this pact.");
            case "the two named cannot be wed now: not across a war, nor from captivity.": return CrText.T("{=CR_COUNCIL_ReasonCannotWedNow}the two named cannot be wed now: not across a war, nor from captivity.");
            case "they are not an eligible companion to take on as a ward right now.": return CrText.T("{=CR_COUNCIL_ReasonCompanionNotEligible}they are not an eligible companion to take on as a ward right now.");
            case "the named companion could not be found.": return CrText.T("{=CR_COUNCIL_ReasonCompanionNotFound}the named companion could not be found.");
            case "they have since died.": return CrText.T("{=CR_COUNCIL_ReasonDied}they have since died.");
            case "no faction by that name could be found.": return CrText.T("{=CR_COUNCIL_ReasonFactionNotFound}no faction by that name could be found.");
            case "that fief already has a governor seated.": return CrText.T("{=CR_COUNCIL_ReasonFiefHasGovernor}that fief already has a governor seated.");
            case "one of the two fiefs is under siege and cannot change hands right now.": return CrText.T("{=CR_COUNCIL_ReasonFiefUnderSiege}one of the two fiefs is under siege and cannot change hands right now.");
            case "they are held prisoner and cannot travel.": return CrText.T("{=CR_COUNCIL_ReasonHeldPrisonerCannotTravel}they are held prisoner and cannot travel.");
            case "they are marching with an army right now.": return CrText.T("{=CR_COUNCIL_ReasonInArmy}they are marching with an army right now.");
            case "they are caught in a battle right now.": return CrText.T("{=CR_COUNCIL_ReasonInBattle}they are caught in a battle right now.");
            case "influence carries no weight outside a kingdom's court.": return CrText.T("{=CR_COUNCIL_ReasonInfluenceNeedsCourt}influence carries no weight outside a kingdom's court.");
            case "the kin named is already of the player's own clan.": return CrText.T("{=CR_COUNCIL_ReasonKinAlreadyOfClan}the kin named is already of the player's own clan.");
            case "they are not an eligible kinsman to give as a hostage right now.": return CrText.T("{=CR_COUNCIL_ReasonKinsmanNotEligible}they are not an eligible kinsman to give as a hostage right now.");
            case "the named kinsman could not be found.": return CrText.T("{=CR_COUNCIL_ReasonKinsmanNotFound}the named kinsman could not be found.");
            case "they lead their own company; disband it first.": return CrText.T("{=CR_COUNCIL_ReasonLeadOwnCompany}they lead their own company; disband it first.");
            case "an arranged match weds one of the player's kin, never the player.": return CrText.T("{=CR_COUNCIL_ReasonMatchNeverThePlayer}an arranged match weds one of the player's kin, never the player.");
            case "the match could not be arranged.": return CrText.T("{=CR_COUNCIL_ReasonMatchNotArranged}the match could not be arranged.");
            case "their own house is the player's own; there is no backing to lend.": return CrText.T("{=CR_COUNCIL_ReasonNoBackingToLend}their own house is the player's own; there is no backing to lend.");
            case "no commitment ledger is available right now.": return CrText.T("{=CR_COUNCIL_ReasonNoCommitmentLedger}no commitment ledger is available right now.");
            case "no eligible young companion by that name is known to take on as a ward.": return CrText.T("{=CR_COUNCIL_ReasonNoCompanionToWard}no eligible young companion by that name is known to take on as a ward.");
            case "there is no crown fief of ours by that name left to grant.": return CrText.T("{=CR_COUNCIL_ReasonNoCrownFiefToGrant}there is no crown fief of ours by that name left to grant.");
            case "no valid errand was named.": return CrText.T("{=CR_COUNCIL_ReasonNoErrandNamed}no valid errand was named.");
            case "they do not lead a faction of their own to swear peace for.": return CrText.T("{=CR_COUNCIL_ReasonNoFactionToSwearFor}they do not lead a faction of their own to swear peace for.");
            case "there is no fief of ours by that name left to govern.": return CrText.T("{=CR_COUNCIL_ReasonNoFiefToGovern}there is no fief of ours by that name left to govern.");
            case "there is no fief of ours by that name left to offer.": return CrText.T("{=CR_COUNCIL_ReasonNoFiefToOffer}there is no fief of ours by that name left to offer.");
            case "no two fiefs were named plainly enough to swap.": return CrText.T("{=CR_COUNCIL_ReasonNoFiefsNamedToSwap}no two fiefs were named plainly enough to swap.");
            case "they hold no gold to give.": return CrText.T("{=CR_COUNCIL_ReasonNoGoldToGive}they hold no gold to give.");
            case "no hostage ledger is available right now.": return CrText.T("{=CR_COUNCIL_ReasonNoHostageLedger}no hostage ledger is available right now.");
            case "they lead no house distinct from the player's own to give a kinsman from.": return CrText.T("{=CR_COUNCIL_ReasonNoHouseForKinsman}they lead no house distinct from the player's own to give a kinsman from.");
            case "they lead no house distinct from the player's own to pay tribute from.": return CrText.T("{=CR_COUNCIL_ReasonNoHouseForTribute}they lead no house distinct from the player's own to pay tribute from.");
            case "their own house is the player's own; there is no influence to lend.": return CrText.T("{=CR_COUNCIL_ReasonNoInfluenceToLend}their own house is the player's own; there is no influence to lend.");
            case "no item was named.": return CrText.T("{=CR_COUNCIL_ReasonNoItemNamed}no item was named.");
            case "no two kin were named plainly enough to arrange a match.": return CrText.T("{=CR_COUNCIL_ReasonNoKinNamedToMatch}no two kin were named plainly enough to arrange a match.");
            case "the player no longer rules a kingdom to grant a crown fief from.": return CrText.T("{=CR_COUNCIL_ReasonNoKingdomToGrant}the player no longer rules a kingdom to grant a crown fief from.");
            case "the player no longer rules a kingdom to revoke a fief in its name.": return CrText.T("{=CR_COUNCIL_ReasonNoKingdomToRevoke}the player no longer rules a kingdom to revoke a fief in its name.");
            case "the player no longer rules a kingdom to broker a fief swap in its name.": return CrText.T("{=CR_COUNCIL_ReasonNoKingdomToSwap}the player no longer rules a kingdom to broker a fief swap in its name.");
            case "no eligible kinsman by that name is known to give as a hostage.": return CrText.T("{=CR_COUNCIL_ReasonNoKinsmanToGive}no eligible kinsman by that name is known to give as a hostage.");
            case "they are no longer available.": return CrText.T("{=CR_COUNCIL_ReasonNoLongerAvailable}they are no longer available.");
            case "they no longer ride in the player's own party.": return CrText.T("{=CR_COUNCIL_ReasonNoLongerInParty}they no longer ride in the player's own party.");
            case "they no longer lead a party of their own.": return CrText.T("{=CR_COUNCIL_ReasonNoLongerLeadParty}they no longer lead a party of their own.");
            case "the player no longer leads the clan.": return CrText.T("{=CR_COUNCIL_ReasonNoLongerLeadsClan}the player no longer leads the clan.");
            case "no mission system is available right now.": return CrText.T("{=CR_COUNCIL_ReasonNoMissionSystem}no mission system is available right now.");
            case "no oath kind was named.": return CrText.T("{=CR_COUNCIL_ReasonNoOathNamed}no oath kind was named.");
            case "no pact ledger is available right now.": return CrText.T("{=CR_COUNCIL_ReasonNoPactLedger}no pact ledger is available right now.");
            case "they lead no party of their own to draw a gift from.": return CrText.T("{=CR_COUNCIL_ReasonNoPartyForGift}they lead no party of their own to draw a gift from.");
            case "no rival by that name is known to pledge against.": return CrText.T("{=CR_COUNCIL_ReasonNoRivalKnown}no rival by that name is known to pledge against.");
            case "no valid party role was named.": return CrText.T("{=CR_COUNCIL_ReasonNoRoleNamed}no valid party role was named.");
            case "the player has nowhere to stow the gift.": return CrText.T("{=CR_COUNCIL_ReasonNoRoomForGift}the player has nowhere to stow the gift.");
            case "their house holds no seat in your own kingdom's court.": return CrText.T("{=CR_COUNCIL_ReasonNoSeatInCourt}their house holds no seat in your own kingdom's court.");
            case "they hold no separate house whose fief could be revoked.": return CrText.T("{=CR_COUNCIL_ReasonNoSeparateHouse}they hold no separate house whose fief could be revoked.");
            case "no valid stipend amount was named.": return CrText.T("{=CR_COUNCIL_ReasonNoStipendAmount}no valid stipend amount was named.");
            case "no stipend ledger is available right now.": return CrText.T("{=CR_COUNCIL_ReasonNoStipendLedger}no stipend ledger is available right now.");
            case "you hold no such captive to free.": return CrText.T("{=CR_COUNCIL_ReasonNoSuchCaptive}you hold no such captive to free.");
            case "no valid sum was named.": return CrText.T("{=CR_COUNCIL_ReasonNoSumNamed}no valid sum was named.");
            case "no valid tribute amount was named.": return CrText.T("{=CR_COUNCIL_ReasonNoTributeAmount}no valid tribute amount was named.");
            case "no tribute ledger is available right now.": return CrText.T("{=CR_COUNCIL_ReasonNoTributeLedger}no tribute ledger is available right now.");
            case "they have no troops left to spare.": return CrText.T("{=CR_COUNCIL_ReasonNoTroopsToSpare}they have no troops left to spare.");
            case "they have no troops left to spare right now.": return CrText.T("{=CR_COUNCIL_ReasonNoTroopsToSpareNow}they have no troops left to spare right now.");
            case "no unwed kin of the player's own house could be named to this match.": return CrText.T("{=CR_COUNCIL_ReasonNoUnwedKin}no unwed kin of the player's own house could be named to this match.");
            case "no ward ledger is available right now.": return CrText.T("{=CR_COUNCIL_ReasonNoWardLedger}no ward ledger is available right now.");
            case "they no longer belong to the player's clan as a companion.": return CrText.T("{=CR_COUNCIL_ReasonNotACompanionAnymore}they no longer belong to the player's clan as a companion.");
            case "This could not be carried out.": return CrText.T("{=CR_COUNCIL_ReasonNotCarriedOut}This could not be carried out.");
            case "they could not be found.": return CrText.T("{=CR_COUNCIL_ReasonNotFound}they could not be found.");
            case "they no longer belong to the player's own clan to sponsor a ward from.": return CrText.T("{=CR_COUNCIL_ReasonNotOfClanToSponsor}they no longer belong to the player's own clan to sponsor a ward from.");
            case "they no longer belong to this house.": return CrText.T("{=CR_COUNCIL_ReasonNotOfThisHouse}they no longer belong to this house.");
            case "they are not a vassal of the player's kingdom; a crown fief passes only to a lord sworn to the realm.": return CrText.T("{=CR_COUNCIL_ReasonNotVassalToGrant}they are not a vassal of the player's kingdom; a crown fief passes only to a lord sworn to the realm.");
            case "they are not a vassal of the player's kingdom; a fief outside the realm cannot be revoked in its name.": return CrText.T("{=CR_COUNCIL_ReasonNotVassalToRevoke}they are not a vassal of the player's kingdom; a fief outside the realm cannot be revoked in its name.");
            case "their party had nothing left to send by the time the pledge was carried out.": return CrText.T("{=CR_COUNCIL_ReasonNothingLeftAtPledge}their party had nothing left to send by the time the pledge was carried out.");
            case "their party had nothing left to send by the time the delegation could set out.": return CrText.T("{=CR_COUNCIL_ReasonNothingLeftForDelegation}their party had nothing left to send by the time the delegation could set out.");
            case "they are now held prisoner.": return CrText.T("{=CR_COUNCIL_ReasonNowPrisoner}they are now held prisoner.");
            case "there is nowhere to send them right now.": return CrText.T("{=CR_COUNCIL_ReasonNowhereToSend}there is nowhere to send them right now.");
            case "that is not an oath the table can hold anyone to.": return CrText.T("{=CR_COUNCIL_ReasonOathNotHoldable}that is not an oath the table can hold anyone to.");
            case "that is the player's own faction.": return CrText.T("{=CR_COUNCIL_ReasonOwnFactionNamed}that is the player's own faction.");
            case "that is their own house.": return CrText.T("{=CR_COUNCIL_ReasonOwnHouseNamed}that is their own house.");
            case "they belong to the player's own house; there is no fief to grant across houses.": return CrText.T("{=CR_COUNCIL_ReasonOwnHouseNoGrant}they belong to the player's own house; there is no fief to grant across houses.");
            case "they belong to the player's own house; there is no cross-clan match to arrange.": return CrText.T("{=CR_COUNCIL_ReasonOwnHouseNoMatch}they belong to the player's own house; there is no cross-clan match to arrange.");
            case "they belong to the player's own house; there is no cross-clan swap to make.": return CrText.T("{=CR_COUNCIL_ReasonOwnHouseNoSwap}they belong to the player's own house; there is no cross-clan swap to make.");
            case "they are the player's own spouse; that bond can only be ended another way.": return CrText.T("{=CR_COUNCIL_ReasonOwnSpouse}they are the player's own spouse; that bond can only be ended another way.");
            case "a pact against one's own house makes no sense.": return CrText.T("{=CR_COUNCIL_ReasonPactAgainstOwnHouse}a pact against one's own house makes no sense.");
            case "the two houses are already bound by such a pact.": return CrText.T("{=CR_COUNCIL_ReasonPactAlreadyBound}the two houses are already bound by such a pact.");
            case "their party has no room left for more troops.": return CrText.T("{=CR_COUNCIL_ReasonPartyHasNoRoom}their party has no room left for more troops.");
            case "the patrol named no real place to watch.": return CrText.T("{=CR_COUNCIL_ReasonPatrolNoPlace}the patrol named no real place to watch.");
            case "the player belongs to no faction.": return CrText.T("{=CR_COUNCIL_ReasonPlayerNoFaction}the player belongs to no faction.");
            case "the pledge could not be carried out.": return CrText.T("{=CR_COUNCIL_ReasonPledgeNotCarriedOut}the pledge could not be carried out.");
            case "they already have a pledge outstanding, one vow at a time.": return CrText.T("{=CR_COUNCIL_ReasonPledgeOutstanding}they already have a pledge outstanding, one vow at a time.");
            case "they no longer hold the player in high enough regard.": return CrText.T("{=CR_COUNCIL_ReasonRegardTooLow}they no longer hold the player in high enough regard.");
            case "the rival named sits at this very council; that treachery is refused at this table.": return CrText.T("{=CR_COUNCIL_ReasonRivalAtTable}the rival named sits at this very council; that treachery is refused at this table.");
            case "that would just be your own troops changing hands with themselves.": return CrText.T("{=CR_COUNCIL_ReasonTroopsToYourself}that would just be your own troops changing hands with themselves.");
            case "they will not move against their own kin.": return CrText.T("{=CR_COUNCIL_ReasonWillNotMoveAgainstKin}they will not move against their own kin.");
            case "you had no troops left to spare right now.": return CrText.T("{=CR_COUNCIL_ReasonYouHadNoTroops}you had no troops left to spare right now.");
            case "you have no party of your own right now.": return CrText.T("{=CR_COUNCIL_ReasonYouHaveNoParty}you have no party of your own right now.");
            case "you have no troops to spare right now.": return CrText.T("{=CR_COUNCIL_ReasonYouHaveNoTroops}you have no troops to spare right now.");
            default: return Interpolated(english);
         }
      }

      #region private

      /// <summary>The reasons that carry a name or a figure: matched on their English shape, then rebuilt by key with the same facts.</summary>
      private static string Interpolated(string english)
      {
         Match m;

         if ((m = new Regex("^the table named a deed \\((?<DEED>.+)\\) the game cannot set as a task\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonDeedUnknown}the table named a deed ({DEED}) the game cannot set as a task.", ("DEED", m.Groups["DEED"].Value));
         if ((m = new Regex("^(?<ACTOR>.+) has no such item to give \\('(?<ITEM>.*)'\\)\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonNoSuchItem}{ACTOR} has no such item to give ('{ITEM}').", ("ACTOR", m.Groups["ACTOR"].Value), ("ITEM", m.Groups["ITEM"].Value));
         if ((m = new Regex("^(?<ACTOR>.+) holds no fief of that name to revoke\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonNoFiefToRevoke}{ACTOR} holds no fief of that name to revoke.", ("ACTOR", m.Groups["ACTOR"].Value));
         if ((m = new Regex("^(?<ACTOR>.+) holds no fief of that name to offer in exchange\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonNoFiefInExchange}{ACTOR} holds no fief of that name to offer in exchange.", ("ACTOR", m.Groups["ACTOR"].Value));
         if ((m = new Regex("^(?<PRISONER>.+) does not belong to (?<ACTOR>.+)'s own faction; freeing them would be no concession to this table\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonCaptiveNotTheirs}{PRISONER} does not belong to {ACTOR}'s own faction; freeing them would be no concession to this table.", ("PRISONER", m.Groups["PRISONER"].Value), ("ACTOR", m.Groups["ACTOR"].Value));
         if ((m = new Regex("^the player is already at war with (?<TARGET>.+)\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonAlreadyAtWar}the player is already at war with {TARGET}.", ("TARGET", m.Groups["TARGET"].Value));
         if ((m = new Regex("^the player is not at war with (?<TARGET>.+)\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonNotAtWar}the player is not at war with {TARGET}.", ("TARGET", m.Groups["TARGET"].Value));
         if ((m = new Regex("^(?<ACTOR>.+) names no one of their house to give\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonMarriageNoTargetKin}{ACTOR} names no one of their house to give.", ("ACTOR", m.Groups["ACTOR"].Value));
         if ((m = new Regex("^(?<ACTOR>.+) has no authority to promise that kin in marriage\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonMarriageNoAuthority}{ACTOR} has no authority to promise that kin in marriage.", ("ACTOR", m.Groups["ACTOR"].Value));
         if ((m = new Regex("^(?<ACTOR>.+)'s house will not give their kin to the player's house on its present standing\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonMarriageStanding}{ACTOR}'s house will not give their kin to the player's house on its present standing.", ("ACTOR", m.Groups["ACTOR"].Value));
         if ((m = new Regex("^the player's coffers cannot cover the full (?<COST>.+)-denar tranche\\.$").Match(english)).Success)
            return CrText.T("{=CR_COUNCIL_ReasonCoffersShort}the player's coffers cannot cover the full {COST}-denar tranche.", ("COST", m.Groups["COST"].Value));

         return english;
      }

      #endregion
   }
}
