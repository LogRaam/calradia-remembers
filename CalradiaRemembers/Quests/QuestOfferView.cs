// Code written by Gabriel Mailhot, 04/12/2026.
// The task offer in the player's language. AdaletNamluda55 (Discord, 04/12/2026, Turkish translation, v2.9.1): "he tried
// to give me a quest asking me to destroy the bandit hideout, and at that moment I came across some English text. Even
// though I've fully translated all the files." The offer was composed in English by the pure QuestOfferText (Logic), out of
// reach of the game's translation; this renders the same sentences by key, as the Heart page does (HeartText, batch E3).
//
// QuestOfferText stays the English specification (its tests pin what the offer says); QuestOfferTextTranslationTests
// checks that every key's English, filled, is a sentence QuestOfferText writes, so the two cannot drift apart.

#region

using System.Collections.Generic;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Quests;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Quests
{
   /// <summary>The offer a character puts to the player, in the player's language.</summary>
   internal static class QuestOfferView
   {
      /// <summary>The window's title: a bargain is the price of a favour, anything else a task asked.</summary>
      internal static string Title(QuestOfferFacts facts)
         => IsBargain(facts)
            ? CrText.T("{=CR_QUEST_OFFER_TitleBargain}{GIVER} names a price", ("GIVER", facts?.GiverName))
            : CrText.T("{=CR_QUEST_OFFER_TitleTask}{GIVER} asks a task of you", ("GIVER", facts?.GiverName));

      /// <summary>The window's body: the deed, what it earns, how long it runs, a war it would start, and the free choice.</summary>
      internal static string Body(QuestOfferFacts facts)
      {
         if (facts == null) return "";

         var sentences = new List<string> {
            IsBargain(facts)
               ? CrText.T("{=CR_QUEST_OFFER_AskBargain}In return for what you asked, {GIVER} would have you {DEED}.", ("GIVER", facts.GiverName), ("DEED", facts.Deed))
               : CrText.T("{=CR_QUEST_OFFER_AskTask}{GIVER} would have you {DEED}.", ("GIVER", facts.GiverName), ("DEED", facts.Deed))
         };

         var earns = new List<string>();
         string grant = GrantWords(facts.Grant);
         if (grant != null) earns.Add(grant);
         if (facts.RewardGold > 0) earns.Add(CrText.T("{=CR_QUEST_OFFER_Gold}{GOLD} denars", ("GOLD", facts.RewardGold.ToString("N0"))));
         if (facts.RewardRelation > 0) earns.Add(CrText.T("{=CR_QUEST_OFFER_Regard}their regard"));
         sentences.Add(earns.Count == 0
            ? CrText.T("{=CR_QUEST_OFFER_NoReward}No reward is promised.")
            : CrText.T("{=CR_QUEST_OFFER_OnCompletion}On completion: {EARNS}.", ("EARNS", string.Join(", ", earns))));

         if (facts.DeadlineDays > 0)
            sentences.Add(facts.DeadlineDays == 1
               ? CrText.T("{=CR_QUEST_OFFER_DeadlineOne}You would have 1 day.")
               : CrText.T("{=CR_QUEST_OFFER_DeadlineMany}You would have {DAYS} days.", ("DAYS", facts.DeadlineDays)));

         if (!string.IsNullOrWhiteSpace(facts.PeacefulRealm))
            sentences.Add(facts.PeacefulRealmIsYours
               ? CrText.T("{=CR_QUEST_OFFER_PeaceOwn}{REALM} is your own realm: carrying this out means attacking your own.", ("REALM", facts.PeacefulRealm))
               : CrText.T("{=CR_QUEST_OFFER_PeaceOther}You are at peace with {REALM}: carrying this out means attacking them.", ("REALM", facts.PeacefulRealm)));

         sentences.Add(CrText.T("{=CR_QUEST_OFFER_Choice}It becomes your task only if you accept; declining breaks no word."));

         return string.Join(" ", sentences);
      }

      /// <summary>The line the chat shows while the offer waits for the player's answer.</summary>
      internal static string Pending(QuestOfferFacts facts)
         => CrText.T("{=CR_QUEST_OFFER_Pending}{GIVER} puts a task to you: {DEED}. Accept or decline it.", ("GIVER", facts?.GiverName), ("DEED", facts?.Deed));

      #region private

      private static bool IsBargain(QuestOfferFacts facts) => facts != null && facts.Grant != RewardGrant.None;

      private static string GrantWords(RewardGrant grant)
      {
         switch (grant)
         {
            case RewardGrant.JoinParty: return CrText.T("{=CR_QUEST_OFFER_GrantJoinParty}they join your party");
            case RewardGrant.GiveItem: return CrText.T("{=CR_QUEST_OFFER_GrantGiveItem}the item you asked for");
            case RewardGrant.GiveTroops: return CrText.T("{=CR_QUEST_OFFER_GrantGiveTroops}the troops you asked for");
            case RewardGrant.MarriageConsent: return CrText.T("{=CR_QUEST_OFFER_GrantMarriageConsent}their consent to the match");
            case RewardGrant.ReleasePrisoner: return CrText.T("{=CR_QUEST_OFFER_GrantReleasePrisoner}the prisoner's release");
            case RewardGrant.GrantFief: return CrText.T("{=CR_QUEST_OFFER_GrantFief}the fief they promised");
            case RewardGrant.MarriageReward: return CrText.T("{=CR_QUEST_OFFER_GrantMarriageReward}the marriage they promised");
            default: return null;
         }
      }

      #endregion
   }
}
