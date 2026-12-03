// Code written by Gabriel Mailhot, 11/07/2026.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.GameState;
using CalradiaRemembers.Items;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Character;
using CalradiaRemembers.Quests;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

#endregion

namespace CalradiaRemembers.Chat
{
   /// <summary>
   ///   Owns the offer ("give") flow so it no longer threads through the shared ChatViewModel partials (which
   ///   forced a surgical-commit dance every release), mirroring <see cref="RoundTableController" /> and
   ///   <see cref="ActionConfirmationController" />. The bag is the one "what do you offer?" control: it settles an
   ///   outstanding bargain or supply quest, or pre-fills the chat input with a gift of an item, gold, or a held
   ///   prisoner. Where the click routes is the pure, testable <see cref="OfferFlowGate" />; the engine glue
   ///   (pickers, inquiries, the bridge settle calls) is a straight lift of the former ChatViewModel members and
   ///   drives the view model through the <see cref="IOfferHost" /> seam, so runtime behaviour is identical. The
   ///   controller also owns <see cref="OfferedItemId" />, which the exchange loop reads when building its
   ///   ActionContext and clears once the offering turn completes.
   /// </summary>
   internal sealed class OfferController
   {
      // StringId of the item the player picked from the bag this turn: give_item transfers exactly
      // this, so a freely-given gift never depends on the LLM echoing the item's display name back.
      private string _offeredItemId;

      /// <summary>The item id the player picked from the bag this turn, or null; read when building the ActionContext.</summary>
      public string OfferedItemId => _offeredItemId;

      /// <summary>
      ///   Clears the picked item so a later, unrelated give_item never re-transfers it. Called from the exchange
      ///   loop's finally, once the offering turn has been sent.
      /// </summary>
      public void ClearOfferedItem()
      {
         _offeredItemId = null;
         _offeredBundle = null;
      }

      private GiftBundle _offeredBundle;
      private string _bundleLine;

      /// <summary>
      ///   Called with the line the player sends. Edited away from what the bag wrote, the bag's amounts no longer decide:
      ///   a single good stays bound to the line (his words give the count, as before the bag asked for one), several
      ///   goods become a gift in words, resolved and confirmed one by one. Never more leaves than the line he sent says.
      /// </summary>
      public void ReconcileWithSent(string sent)
      {
         if (_offeredBundle == null || GiftBundlePolicy.BagStillDecides(sent, _bundleLine)) return;

         bool several = _offeredBundle.Items.Count > 1;
         _offeredBundle = null;
         if (several) _offeredItemId = null;
         ModLog.Info($"[OFFER] the handover line was edited before sending: {(several ? "the goods are a gift in words now" : "the amount is his words'")}.");
      }

      /// <summary>Holds a bundle and the line the bag wrote, as a pick would. For cr.test.</summary>
      internal void HoldForDiagnostics(GiftBundle bundle, string line)
      {
         _offeredBundle = bundle;
         _offeredItemId = bundle?.Items.Count > 0 ? bundle.Items[0].ItemId : null;
         _bundleLine = line;
      }

      /// <summary>The goods chosen in the bag this turn with their amounts, handed over by the first give_item; null when none.</summary>
      public GiftBundle OfferedBundle => _offeredBundle;

      // The item last held out with the bag in this conversation: kept past its turn for a sale haggled over several
      // replies (3chmidt, 13/10/2026). This controller lives as long as the chat, so it ends with the conversation.
      private string _itemOnTheTable;

      /// <summary>The item last held out with the bag in this conversation, or null; only a sale reads it.</summary>
      public string ItemOnTheTable => _itemOnTheTable;

      /// <summary>
      ///   The bag: the ONE "what do you offer?" control. It gives an item, gold, OR (when the player holds hero
      ///   captives) a prisoner, so no separate prisoner button clutters the row. A bargain awaiting payment-in-kind
      ///   is settled directly; otherwise, when captives are held, the player first picks a category, else it goes
      ///   straight to the item/gold picker. The pick pre-fills the chat input, which the player edits and sends as
      ///   usual. Where the click routes is decided by <see cref="OfferFlowGate.Route" />.
      /// </summary>
      public void Execute(IOfferHost host)
      {
         if (!host.CanOffer) return;

         // A bargain awaiting goods: the bag settles it (multi-select, bridge enforces the value).
         InformalQuest bargain = FindOutstandingItemBargain(host);

         // A supply task (ProvideGoods) awaiting delivery: the bag hands over the matching goods by count.
         InformalQuest supply = FindOutstandingSupplyQuest(host);

         List<Hero> prisoners = Verbs.BuyPrisonerVerb.PlayerHeldHeroPrisoners();

         // Goods a tale asks this person to be handed (tashmetu, 20/10/2026): the same picker as a supply task, once the
         // party carries the whole count; until then the bag gives as it always did (a gift, gold, a captive he asked for).
         string taleKey = null;
         var taleCount = 0;
         bool taleAsks = AuthoredQuestBehavior.Instance?.TryDeliveryFor(host.Npc, out taleKey, out taleCount) == true
                         && AuthoredQuestBehavior.PartyHolds(taleKey) >= taleCount;

         switch (OfferFlowGate.WithTale(OfferFlowGate.Route(bargain != null, supply != null, prisoners.Count), taleAsks))
         {
            case OfferRoute.TaleDelivery:
               ItemPickerService.ShowSupplyPicker(taleKey, taleCount, offers => HandOverForTale(host, offers));

               return;

            case OfferRoute.ItemBargain:
               ItemPickerService.ShowBargainPicker(
                  bargain.RequiredItemValue, offers => SettleItemBargain(host, bargain, offers));

               return;

            case OfferRoute.SupplyQuest:
               ItemPickerService.ShowSupplyPicker(
                  supply.RequiredItemCategory, supply.RequiredItemCount, offers => SettleSupply(host, supply, offers));

               return;

            case OfferRoute.InventoryDirect:
               ShowInventoryOffer(host);

               return;

            default: // OfferRoute.CategoryChoice (the player holds hero captives)
               var choices = new List<InquiryElement> {
                  new InquiryElement("goods", CrText.T("{=CR_OFFER_GoodsOrGold}Goods or gold"), null),
                  new InquiryElement("prisoner", CrText.T("{=CR_OFFER_APrisoner}A prisoner"), null)
               };
               MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                  CrText.T("{=CR_OFFER_WhatOffer}What do you offer?"),
                  "",
                  choices, true, 1, 1, CrText.T("{=CR_COMMON_Choose}Choose"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
                  picked =>
                  {
                     if ((picked?.FirstOrDefault()?.Identifier as string) == "prisoner") OfferHeldPrisoner(host, prisoners);
                     else ShowInventoryOffer(host);
                  },
                  null));

               return;
         }
      }

      /// <summary>
      ///   The legacy "Give Gold" entry: opens the gold-amount prompt directly, bypassing the item/prisoner
      ///   routing. Kept public for ChatViewModel.ExecuteOfferGold, whose old button binding survives in the prefab.
      /// </summary>
      public void PromptGold(IOfferHost host) => PromptGoldOffer(host);

      /// <summary>
      ///   Opens the gift bag (several goods, each in a chosen amount, or gold) and pre-fills the handover into the input
      ///   (fearente, Nexus, 29/10/2026: grain, fish and meat had to be given one by one, one unit each).
      /// </summary>
      private void ShowInventoryOffer(IOfferHost host)
      {
         // Remember the exact items and amounts so give_item transfers THOSE, not whatever the LLM echoes back.
         ItemPickerService.ShowGiftPicker(
            offers =>
            {
               // The very stack picked, quality included (avalanche24, 05/11/2026: "Masterwork Noble Bow", not "Noble Bow").
               List<(EquipmentElement Goods, int Count)> goods = offers
                  .Select(o => (Goods: Items.RosterGoods.Find(TaleWorlds.CampaignSystem.Party.MobileParty.MainParty?.ItemRoster, o.ItemId).EquipmentElement, o.Count))
                  .Where(g => g.Goods.Item != null)
                  .ToList();
               if (goods.Count == 0) return;

               string named = GiftBundlePolicy.Describe(goods.Select(g => new GiftLine {Name = Items.RosterGoods.NameOf(g.Goods), Count = g.Count}).ToList());
               int value = goods.Sum(g => Items.RosterGoods.ValueOf(g.Goods) * g.Count);

               // froggyluv (Nexus, 04/11/2026): "ill hit the Bag icon and choose the amount of Food to sell but... they dont
               // register the money that was demanded and think its a gift": the bag only ever wrote a gift. The goods,
               // one kind or several (Gabriel, 09/11/2026), may now be held out for one price the player names.
               AskGiveOrSell(host, offers, named, value);
            },
            () => PromptGoldOffer(host));
      }

      /// <summary>Asks whether one kind of good is given or sold, and for a sale the price asked; pre-fills the line.</summary>
      private void AskGiveOrSell(IOfferHost host, IReadOnlyList<ItemOffer> offers, string named, int value)
      {
         bool several = offers.Count > 1;
         var choices = new List<InquiryElement> {
            new InquiryElement("give", several ? CrText.T("{=CR_OFFER_GiveThem}Give them") : CrText.T("{=CR_OFFER_GiveIt}Give it"), null),
            new InquiryElement("sell", several ? CrText.T("{=CR_OFFER_SellThem}Sell them for one price") : CrText.T("{=CR_OFFER_SellIt}Sell it for a price"), null)
         };
         MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
            CrText.T("{=CR_OFFER_GiveOrSell}Give or sell?"),
            CrText.T("{=CR_OFFER_NamedWorth}{NAMED} (worth {VALUE} denars)", ("NAMED", named), ("VALUE", value.ToString("N0"))),
            choices, true, 1, 1, CrText.T("{=CR_COMMON_Choose}Choose"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
            picked =>
            {
               if ((picked?.FirstOrDefault()?.Identifier as string) != "sell")
               {
                  // Framed as a COMPLETED handover, so the character reacts once, to receiving it, and give_item fires the same turn.
                  HoldTheBag(host, new GiftBundle {Items = offers}, $"*I hand you {named} (worth {value:N0} denars).*");
                  ModLog.Info($"[OFFER] player pre-filled gift: {named} ({value} denars, {offers.Count} kind(s)).");

                  return;
               }

               InformationManager.ShowTextInquiry(new TextInquiryData(
                  CrText.T("{=CR_OFFER_YourPrice}Your price"),
                  CrText.T("{=CR_OFFER_AskHowMany}How many denars do you ask for {NAMED}? (Worth {VALUE}.)", ("NAMED", named), ("VALUE", value.ToString("N0"))),
                  true, true,
                  CrText.T("{=CR_OFFER_Ask}Ask"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
                  priceText =>
                  {
                     if (!int.TryParse(priceText?.Trim().Replace(",", ""), out int price) || price <= 0) return;
                     HoldTheBag(host, new GiftBundle {Items = offers, AskingPrice = price},
                        $"*I lay out {named} (worth {value:N0} denars).* I will sell you {(several ? "these" : "this")} for {price:N0} denars.");
                     ModLog.Info($"[OFFER] player pre-filled a sale: {named} for {price} denars (worth {value}).");
                  },
                  null));
            },
            null));
      }

      private void HoldTheBag(IOfferHost host, GiftBundle bundle, string line)
      {
         _offeredBundle = bundle;
         _offeredItemId = bundle.Items[0].ItemId;
         _itemOnTheTable = bundle.Items[0].ItemId;
         _bundleLine = line;
         host.SetInputText(line);
      }

      /// <summary>Opens a picker of the held hero captives so the player can offer to sell one; the pick pre-fills the chat input.</summary>
      private void OfferHeldPrisoner(IOfferHost host, List<Hero> held)
      {
         var options = held.Select(h => new InquiryElement(h, h.Name?.ToString() ?? CrText.T("{=CR_OFFER_ACaptive}a captive"), null)).ToList();
         MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
            CrText.T("{=CR_OFFER_PrisonerTitle}Offer a Prisoner"),
            CrText.T("{=CR_OFFER_PrisonerText}Which captive do you hand over?"),
            options, true, 1, 1, CrText.T("{=CR_ITEM_Offer}Offer"), CrText.T("{=CR_COMMON_Cancel}Cancel"),
            picked =>
            {
               if (picked?.FirstOrDefault()?.Identifier is not Hero captive) return;

               // THE ONLY PRISONER OPTION ANYWHERE WAS WORDED AS A SALE, so a player bringing a lord the captive
               // he had asked for was steered straight to the one verb that never keeps a bargain (Lordfadooboo,
               // 18/09/2026: "i didnt see the button to do that action"). When this captive settles something
               // this person asked for, the line is the handover itself, framed as done, like a gift, so it
               // lands in one turn.
               NpcProfile profile = host.Npc == null
                  ? null
                  : NpcMemoryCampaignBehavior.Instance?.Store?.Get(host.Npc.StringId);
               bool owed = DeliveryQuestMatcher.QuestSettledBy(
                  profile?.ActiveQuests,
                  new HeldCaptive {Id = captive.StringId, FactionId = captive.MapFaction?.StringId}) != null;

               host.SetInputText(owed
                  ? $"*I hand {captive.Name} over to you in chains, as you asked.*"
                  : $"I have {captive.Name} in my custody. Would you buy this prisoner from me?");
               ModLog.Info($"[OFFER PRISONER] pre-filled {(owed ? "a DELIVERY" : "a sale")}: {captive.Name}.");
            },
            null));
      }

      /// <summary>
      ///   Asks the player how many denars to give, then pre-fills the chat input so the NPC can respond with
      ///   take_gold, which transfers the gold and stamps any outstanding ProvideGold quest as satisfied (any
      ///   amount counts).
      /// </summary>
      private void PromptGoldOffer(IOfferHost host)
      {
         int carried = Hero.MainHero?.Gold ?? 0;
         // Aporo (Discord, 14/11/2026) took the character's words for the payment and declined the [Y/n] that was it. The
         // window says the purse writes an offer; "Learn more" opens how a transaction works (Gabriel, same day). The engine's
         // text window has two buttons, so Cancel lives in the Info window (Close), which Back returns from.
         InformationManager.ShowTextInquiry(new TextInquiryData(
            CrText.T("{=CR_OFFER_GiveGoldTitle}Give Gold"),
            CrText.T("{=CR_OFFER_GiveGoldPrompt}How many denars? (You carry {CARRIED}.)\n\nThis writes your offer into the conversation: no coin moves yet. If they accept, you are asked to confirm, "
                     + "and the coin changes hands only then.", ("CARRIED", carried.ToString("N0", System.Globalization.CultureInfo.InvariantCulture))),
            true, true,
            CrText.T("{=CR_ITEM_Give}Give"), CrText.T("{=CR_OFFER_LearnMore}Learn more..."),
            amountText =>
            {
               if (!int.TryParse(amountText?.Trim(), out int amount) || amount <= 0) return;
               amount = Math.Min(amount, carried);
               host.SetInputText($"I would like to give you {amount:N0} denars.");
               ModLog.Info($"[OFFER GOLD] pre-filled: {amount} denars.");
            },
            () => ShowGivingInfo(host)));
      }

      /// <summary>How a transaction with a character works, and how to tell a refusal from a bug; Back reopens the purse.</summary>
      private void ShowGivingInfo(IOfferHost host)
         => InformationManager.ShowInquiry(new InquiryData(
            CrText.T("{=CR_OFFER_LearnMoreTitle}Giving to a character"),
            CrText.T("{=CR_OFFER_LearnMoreText}HOW IT WORKS\n"
                     + "1. The purse (or your own words) makes the offer in the conversation. Nothing has changed hands yet, even if the "
                     + "character's words already say they took it.\n"
                     + "2. The character answers as themself: they may accept, refuse or ask for something else.\n"
                     + "3. When they accept, a line asks you to confirm, such as \"Give Lady Arwa 1000 coins? [Y/n]\". Answering yes is the "
                     + "payment. Answering no keeps your coin, and the line says it was not carried out.\n\n"
                     + "Offering an item or a captive from the bag works the same way: the bag writes the offer, the character decides.\n\n"
                     + "DID IT WORK?\n"
                     + "- Done: a notice names what changed hands, and your purse or inventory shows it.\n"
                     + "- Declined: you answered no at the confirmation. Offer again if you meant yes.\n"
                     + "- Refused: a line in brackets names what the game would not allow, and why.\n"
                     + "- Only words: the character spoke of it, but no confirmation came and nothing changed. Make the offer again, plainly.\n\n"
                     + "LOOKS LIKE A BUG?\n"
                     + "If a confirmation you accepted changed nothing, or one came for something already paid: turn on logging in the mod "
                     + "options, then send the lines marked [ACTION] and [CONFIRM] from that conversation (Documents\\Mount and Blade II "
                     + "Bannerlord\\Logs\\CalradiaRemembers.log) with a screenshot."),
            true, true,
            CrText.T("{=CR_OFFER_BackToPurse}Back to the purse"), CrText.T("{=CR_COMMON_Close}Close"),
            () => PromptGoldOffer(host),
            null));

      /// <summary>
      ///   The current NPC's outstanding item-barter bargain (deliver goods for a favor), or null when there is
      ///   none. Read from the live conversation profile.
      /// </summary>
      private InformalQuest FindOutstandingItemBargain(IOfferHost host)
      {
         try
         {
            NpcProfile giver = host.Profile;

            if (giver == null || host.Npc == null) return null;

            return giver.ActiveQuests.FirstOrDefault(q =>
               q.Type == QuestType.DeliverItems && q.IsOutstanding);
         }
         catch
         {
            return null;
         }
      }

      /// <summary>The outstanding ProvideGoods supply task of the current conversation partner, or null.</summary>
      private InformalQuest FindOutstandingSupplyQuest(IOfferHost host)
      {
         try
         {
            NpcProfile giver = host.Profile;

            if (giver == null || host.Npc == null) return null;

            return giver.ActiveQuests.FirstOrDefault(q =>
               (q.Type == QuestType.ProvideGoods || q.Type == QuestType.CraftWeapon) && q.IsOutstanding);
         }
         catch
         {
            return null;
         }
      }

      /// <summary>
      ///   Hands the chosen goods over for the tale and says what happened, as a supply task does. No line is put in the
      ///   player's mouth: a worded hand-over would read as a give_item of the leftover goods.
      /// </summary>
      private void HandOverForTale(IOfferHost host, List<ItemOffer> offers)
      {
         try
         {
            string message = null, shown = null;
            bool done = AuthoredQuestBehavior.Instance != null && AuthoredQuestBehavior.Instance.HandOver(host.Npc, offers, out message, out shown);
            if (message == null) return;
            host.AppendSystemMessageLine(shown ?? message, done);
            if (done) host.NotifyOfferItemVisibilityChanged();
         }
         catch (Exception ex) { ModLog.Error($"[TALE] HandOverForTale failed: {ex.Message}"); }
      }

      /// <summary>
      ///   Hands the chosen goods to the bridge for a ProvideGoods supply task. The bridge tallies the count, and on
      ///   a full delivery completes the quest (reward paid, journal closed) there; here we only surface the outcome
      ///   line and refresh the bag's visibility.
      /// </summary>
      private void SettleSupply(IOfferHost host, InformalQuest supply, List<ItemOffer> offers)
      {
         try
         {
            var behavior = NpcMemoryCampaignBehavior.Instance;
            NpcProfile giver = host.Profile;

            if (behavior?.GameStateBridge == null || giver == null) return;

            ActionOutcome outcome = behavior.GameStateBridge.SettleSupplyQuest(giver, host.Npc, supply, offers);
            if (outcome == null) return;

            host.AppendSystemMessageLine(outcome.Shown ?? outcome.Message, outcome.IsPositive);
            if (outcome.IsPositive) host.NotifyOfferItemVisibilityChanged();
         }
         catch (Exception ex) { ModLog.Error($"[QUEST] SettleSupply failed: {ex.Message}"); }
      }

      /// <summary>
      ///   Hands the chosen goods to the bridge, which enforces the value floor and, if met, removes them and
      ///   honors the bargain's favor. On success the quest is closed and the NPC accepts the goods in their own
      ///   voice (one LLM turn, written to the story log) rather than a bare mechanical line, falling back to the
      ///   plain confirmation when the LLM is unavailable. A short offer keeps the plain refusal line.
      /// </summary>
      private void SettleItemBargain(IOfferHost host, InformalQuest bargain, List<ItemOffer> offers)
      {
         try
         {
            var behavior = NpcMemoryCampaignBehavior.Instance;
            NpcProfile giver = host.Profile;

            if (behavior?.GameStateBridge == null || giver == null) return;

            // Resolve the goods' display names BEFORE the bridge removes them from the
            // roster, so the NPC's acceptance line can name what it was paid with.
            string goods = ItemBargainText.DescribeOfferedGoods(offers);

            ActionOutcome outcome = behavior.GameStateBridge
                                            .SettleItemBargain(giver, host.Npc, bargain, offers);

            if (outcome == null) return;

            // Short offer: the deal didn't close; nothing was removed. Keep the plain line.
            if (!outcome.IsPositive)
            {
               host.AppendSystemMessageLine(outcome.Shown ?? outcome.Message, false);

               return;
            }

            // Deal closed: stamp the bargain settled and drop the bag button.
            int day = behavior.GameStateBridge.GetCurrentGameDay();
            QuestService.MarkBargainSettled(giver, bargain, host.Npc, day, behavior.Store);
            host.NotifyOfferItemVisibilityChanged();

            // Narrative beat instead of a bare green line: the NPC accepts the goods in
            // their own voice (shown under their portrait, written to the story log) via
            // one LLM turn driven by a synthetic stage cue. Fall back to the mechanical
            // confirmation when the LLM is unavailable so the player still sees the result.
            if (behavior.LlmServices is not {IsAvailable: true})
            {
               host.AppendSystemMessageLine(outcome.Shown ?? outcome.Message, true);

               return;
            }

            host.BeginBargainAcceptanceTurn(ItemBargainText.BuildBargainAcceptanceStimulus(goods));
         }
         catch (Exception ex)
         {
            ModLog.Error($"[OFFER] SettleItemBargain failed: {ex.GetType().Name}: {ex.Message}");
         }
      }
   }
}
