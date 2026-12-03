// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the clauses an action outcome adds after its main sentence (a price that was not the
// one agreed, a grudge eased, a piece put on, the levy still owed), in the player's language. The English clauses are what
// the model's transcript note and the story archive record, and Logic keeps writing them; each one is built from a key
// (ItemSalePolicy.Difference, PrisonerTradePolicy.PriceDifference, GoldTransferLimit.IsCapped) or from a constant of its own
// producer, and this edge words the same key with CrText.T. Used only for ActionOutcome.Showing, never recorded.

#region

using System.Collections.Generic;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Grudges;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Character;
using CalradiaRemembers.Logic.Items;
using CalradiaRemembers.Logic.Prisoners;

#endregion

namespace CalradiaRemembers.GameState
{
   /// <summary>The clauses an outcome adds, worded in the player's language (the chat copy; the recorded English stays as it is).</summary>
   internal static class OutcomeFragmentText
   {
      /// <summary>The ceiling note of a gold transfer ("...the most that can change hands at once").</summary>
      internal static string Capped(int asked, int given)
         => GoldTransferLimit.IsCapped(asked, given) ? CrText.T("{=CR_OUTCOME_CappedMostAtOnce}, the most that can change hands at once") : "";

      /// <summary>The note of an item sale that paid less than agreed.</summary>
      internal static string SaleDifference(ItemSaleDecision deal, int agreed)
      {
         switch (ItemSalePolicy.Difference(deal, agreed))
         {
            case ItemSaleDifference.AllTheyHold:
               return " " + CrText.T("{=CR_OUTCOME_NotTheAgreedAllTheyHold}(not the {AGREED} agreed: that is all they hold)", ("AGREED", agreed));
            case ItemSaleDifference.MostItFetches:
               return " " + CrText.T("{=CR_OUTCOME_NotTheAgreedMostSuchAThing}(not the {AGREED} agreed: that is the most such a thing fetches)", ("AGREED", agreed));
            default:
               return "";
         }
      }

      /// <summary>The note of a captive's sale that went for another sum than the one named.</summary>
      internal static string PriceDifference(int named, int paid, bool limitedByPurse, string buyerName)
      {
         switch (PrisonerTradePolicy.PriceDifference(named, paid, limitedByPurse))
         {
            case PriceDifferenceKind.LeastItFetches:
               return " " + CrText.T("{=CR_OUTCOME_NotTheNamedLeastCaptive}(not the {NAMED} named: that is the least such a captive fetches)", ("NAMED", named));
            case PriceDifferenceKind.AllBuyerCouldRaise:
               return " " + CrText.T("{=CR_OUTCOME_NotTheNamedAllBuyerRaise}(not the {NAMED} named: that is all {BUYER} could raise)", ("NAMED", named), ("BUYER", buyerName));
            case PriceDifferenceKind.MostItFetches:
               return " " + CrText.T("{=CR_OUTCOME_NotTheNamedMostCaptive}(not the {NAMED} named: that is the most such a captive fetches)", ("NAMED", named));
            default:
               return "";
         }
      }

      /// <summary>What a levy hand-over adds: paid in full, or still owed.</summary>
      internal static string AfterLevyPayment(int stillOwed)
         => stillOwed <= 0
            ? " " + CrText.T("{=CR_OUTCOME_LevyPaidInFull}The levy is paid in full.")
            : " " + CrText.T("{=CR_OUTCOME_LevyStillOwed}{OWED} denars of the levy are still owed.", ("OWED", stillOwed));

      /// <summary>The clause a verified favour adds when it moved a grudge: <paramref name="tail" /> is the English the producer returned.</summary>
      internal static string GrudgeTail(string tail)
      {
         if (tail == GrudgeResolutionService.MendsTail) return " " + CrText.T("{=CR_OUTCOME_GrudgeMended}It also mends an old grievance between you.");
         if (tail == GrudgeResolutionService.SoftensTail) return " " + CrText.T("{=CR_OUTCOME_GrudgeSoftened}It also softens an old grievance between you.");

         return "";
      }

      /// <summary>The note that someone put a gift on, by why they did.</summary>
      internal static string Equipped(string who, string item, GiftEquipReason reason)
      {
         switch (reason)
         {
            case GiftEquipReason.Imposed:
               return CrText.T("{=CR_OUTCOME_EquipImposed}({NAME}, your prisoner, is now dressed in {ITEM} at your command.)", ("NAME", who), ("ITEM", item));
            case GiftEquipReason.Affection:
               return CrText.T("{=CR_OUTCOME_EquipAffection}({NAME} wears {ITEM} gladly, for your sake.)", ("NAME", who), ("ITEM", item));
            default:
               return CrText.T("{=CR_OUTCOME_EquipPutsOn}({NAME} puts {ITEM} on at once.)", ("NAME", who), ("ITEM", item));
         }
      }

      /// <summary>The refusal when someone released is still held (PrisonerReleaseCheck.RefusalWhenStillHeld, English).</summary>
      internal static string StillHeld(string name)
         => CrText.T("{=CR_OUTCOME_StillHeldNothingCarriedOut}({WHO} could not be set free from here, and is still held. Nothing of the bargain was carried out.)",
            ("WHO", string.IsNullOrWhiteSpace(name) ? CrText.T("{=CR_OUTCOME_ThePrisoner}The prisoner") : name.Trim()));

      /// <summary>What the player reads when a trade just made is named again (BuyPrisonerVerb.EchoRefusal, English).</summary>
      internal static string EchoRefusal(string counterpart, string captive)
         => CrText.T("{=CR_OUTCOME_JustSettledBargainDone}(You and {NAME} have just settled {CAPTIVE}; that bargain is done, and nothing changes hands again.)", ("NAME", counterpart), ("CAPTIVE", captive));

      /// <summary>A giver who will give no more coin (GiftCeilingPolicy.WillNotGiveNote, English).</summary>
      internal static string WillNotGive(string giver, bool taskRewardAwaitsTheDeed, int alreadyGiven)
      {
         string awaits = taskRewardAwaitsTheDeed ? CrText.T("{=CR_OUTCOME_RewardPaidOnceTaskDone}; the reward agreed for a task is paid in full once the task is recorded done") : "";

         return alreadyGiven > 0
            ? CrText.T("{=CR_OUTCOME_AlreadyGaveYouThatStands}({NAME} already gave you {GIVEN} denars, and that stands; no more coin is given freely for now, so nothing more changed hands this time{AWAITS}.)",
               ("NAME", giver), ("GIVEN", alreadyGiven), ("AWAITS", awaits))
            : CrText.T("{=CR_OUTCOME_WillPartWithNoMoreCoin}({NAME} will part with no more coin freely for now, so none changed hands{AWAITS}.)", ("NAME", giver), ("AWAITS", awaits));
      }

      /// <summary>Why a secret bond cannot be taken (SecretBondEligibility.Describe, English).</summary>
      internal static string SecretBond(SecretBondVerdict verdict, string npcName)
      {
         string who = string.IsNullOrWhiteSpace(npcName) ? CrText.T("{=CR_OUTCOME_TheyWord}They") : npcName.Trim();

         switch (verdict)
         {
            case SecretBondVerdict.AdultContentOff:
               return CrText.T("{=CR_OUTCOME_NotAPathCampaignAllows}(That is not a path this campaign allows. Raise the Adult Content Level to open it.)");
            case SecretBondVerdict.NoRomanticProfile:
               return CrText.T("{=CR_OUTCOME_NoRomanticConnection}({WHO} has no romantic connection to build upon.)", ("WHO", who));
            case SecretBondVerdict.NoSpark:
               return CrText.T("{=CR_OUTCOME_NoSuchSpark}(There is no such spark between you and {WHO}.)", ("WHO", who));
            case SecretBondVerdict.AlreadyBound:
               return CrText.T("{=CR_OUTCOME_YouAndAreAlreadyBound2}(You and {WHO} are already bound.)", ("WHO", who));
            case SecretBondVerdict.RomanceEnded:
               return CrText.T("{=CR_OUTCOME_WhatThereWasIsOver}(What there was between you and {WHO} is over.)", ("WHO", who));
            case SecretBondVerdict.BondTooShallow:
               return CrText.T("{=CR_OUTCOME_NotYetCloseEnough}({WHO} is not yet close enough to you for this.)", ("WHO", who));
            default:
               return "";
         }
      }

      /// <summary>The refusal of a sale by someone who does not hold the captive (PrisonerTradePolicy.NotHisToSellNote, English).</summary>
      internal static string NotHisToSell(NotHisToSellFacts f)
      {
         string held = f == null || string.IsNullOrWhiteSpace(f.PlaceName) ? "" : CrText.T("{=CR_OUTCOME_HeldAtPlace}, at {PLACE}", ("PLACE", f.PlaceName));

         switch (PrisonerTradePolicy.NotHisToSellWording(f))
         {
            case NotHisToSellKind.IsPlayersOwn:
               return CrText.T("{=CR_OUTCOME_OneOfYourOwnNotForSale}({CAPTIVE} is one of your own, and not for sale. Ask for their release, or offer an exchange.)", ("CAPTIVE", f.CaptiveName));
            case NotHisToSellKind.PlayerHoldsNoSuchCaptive:
               return CrText.T("{=CR_OUTCOME_YouHoldNoCaptiveCalled}(You hold no captive called {CAPTIVE} for {SELLER} to buy. Nothing is paid.)", ("CAPTIVE", f.CaptiveName), ("SELLER", f.SellerName));
            case NotHisToSellKind.NotInPlayersKeeping:
               return CrText.T("{=CR_OUTCOME_NotInYourKeeping}({CAPTIVE} is not in your keeping: {HOLDER} holds them{HELD}. Nothing is paid.)", ("CAPTIVE", f.CaptiveName), ("HOLDER", f.HolderName), ("HELD", held));
            case NotHisToSellKind.SellerHoldsNoSuchCaptive:
               return CrText.T("{=CR_OUTCOME_SellerHoldsNoCaptiveCalled}({SELLER} holds no captive called {CAPTIVE}. Nothing is paid.)", ("SELLER", f.SellerName), ("CAPTIVE", f.CaptiveName));
            case NotHisToSellKind.SellerDoesNotHold:
               return CrText.T("{=CR_OUTCOME_DoesNotHoldHolderDoes}({SELLER} does not hold {CAPTIVE}: {HOLDER} does{HELD}. Nothing is paid; treat with whoever holds them.)",
                  ("SELLER", f.SellerName), ("CAPTIVE", f.CaptiveName), ("HOLDER", f.HolderName), ("HELD", held));
            default:
               return CrText.T("{=CR_OUTCOME_NoSuchCaptiveToTrade}(There is no such captive to trade.)");
         }
      }

      /// <summary>"20 Fish, 10 Meat and Grain" in the player's language.</summary>
      internal static string GoodsList(IReadOnlyList<GiftLine> lines) => GiftBundlePolicy.Describe(lines, CrText.T("{=CR_OUTCOME_AndWord}and"));
   }
}
