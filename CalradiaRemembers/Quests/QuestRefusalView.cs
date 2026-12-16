// Code written by Gabriel Mailhot, 04/12/2026.
// Why no task was recorded, told to the player in the player's language. AdaletNamluda55 (Discord, 04/12/2026, Turkish
// translation, v2.9.1) met English after translating every file: these sentences were composed by a Logic formatter, out of
// reach of the game's translation, and the untranslated-text map could not see them until 82f22fa. This renders the same
// sentences by key, as QuestOfferView does for the task offer (batch J2). Only the line the player reads is here: the note
// handed to the character (QuestRefusalText.ForTheCharacter) goes into the prompt and stays English.
//
// QuestRefusalText stays the English specification (QuestRefusalTextTests pins what it says); QuestRefusalTextTranslationTests
// checks that every key's English, filled, is what ForThePlayer writes.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Quests;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Quests
{
   /// <summary>The refusal notice the player reads when an offered task could not be recorded.</summary>
   internal static class QuestRefusalView
   {
      /// <summary>The sentence naming why the offer was not recorded.</summary>
      internal static string ForThePlayer(QuestRefusalFacts facts)
      {
         string who = string.IsNullOrWhiteSpace(facts?.GiverName) ? CrText.T("{=CR_QUEST_REFUSAL_They}they") : facts.GiverName;
         string fief = string.IsNullOrWhiteSpace(facts?.Fief) ? CrText.T("{=CR_QUEST_REFUSAL_AFief}a fief") : facts.Fief;

         switch (facts?.Reason ?? QuestRefusal.NotPlaced)
         {
            case QuestRefusal.FiefRewardsOff:
               return CrText.T("{=CR_QUEST_REFUSAL_FiefRewardsOff}No task was recorded: {GIVER} offered a fief as its price, and fiefs are not quest rewards in your settings (\"Allow Fief And Marriage Quest Rewards\"). Ask for another reward.", ("GIVER", who));
            case QuestRefusal.FiefNotTheirs:
               return CrText.T("{=CR_QUEST_REFUSAL_FiefNotTheirs}No task was recorded: {GIVER} offered {FIEF} as its price, which is not theirs to give (only a fief their own clan holds, given by its head).", ("GIVER", who), ("FIEF", fief));
            case QuestRefusal.MarriageRewardsOff:
               return CrText.T("{=CR_QUEST_REFUSAL_MarriageRewardsOff}No task was recorded: {GIVER} offered a marriage as its price, and marriages are not quest rewards in your settings (\"Allow Fief And Marriage Quest Rewards\"). Ask for another reward.", ("GIVER", who));
            case QuestRefusal.HandNotTheirs:
               return CrText.T("{=CR_QUEST_REFUSAL_HandNotTheirs}No task was recorded: {GIVER} offered a hand in marriage that is not theirs to give.", ("GIVER", who));
            case QuestRefusal.NotHireable:
               return CrText.T("{=CR_QUEST_REFUSAL_NotHireable}No task was recorded: {GIVER} offered their service as its price, but they are not free to take service.", ("GIVER", who));
            case QuestRefusal.GrantNotPayable:
               return CrText.T("{=CR_QUEST_REFUSAL_GrantNotPayable}No task was recorded: {GIVER} offered {GRANT} as its price, which the game cannot pay yet. Ask for coin or their favour instead.", ("GIVER", who), ("GRANT", GrantWords(facts.Grant)));
            case QuestRefusal.PactProtects:
               return CrText.T("{=CR_QUEST_REFUSAL_PactProtects}No task was recorded: {GIVER} asked a deed against a realm your realm is bound to by a non-aggression pact.", ("GIVER", who));
            case QuestRefusal.OwnSide:
               return CrText.T("{=CR_QUEST_REFUSAL_OwnSide}No task was recorded: {GIVER} asked a deed against your own realm or house.", ("GIVER", who));
            default:
               return CrText.T("{=CR_QUEST_REFUSAL_NotPlaced}No task was recorded: what they offered could not be matched to the world. Ask them to restate it.");
         }
      }

      #region private

      private static string GrantWords(RewardGrant grant)
      {
         switch (grant)
         {
            case RewardGrant.GiveItem: return CrText.T("{=CR_QUEST_REFUSAL_GrantItem}an item");
            case RewardGrant.GiveTroops: return CrText.T("{=CR_QUEST_REFUSAL_GrantTroops}troops");
            case RewardGrant.ReleasePrisoner: return CrText.T("{=CR_QUEST_REFUSAL_GrantPrisoner}a prisoner");
            default: return CrText.T("{=CR_QUEST_REFUSAL_GrantFavour}a favour");
         }
      }

      #endregion
   }
}
