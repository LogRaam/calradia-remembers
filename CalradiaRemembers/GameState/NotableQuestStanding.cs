// Code written by Gabriel Mailhot, 06/12/2026.
// The one engine road for what a task does to a notable's standing (NotableTaskStandingPolicy: "comme les quetes", Gabriel,
// 06/12/2026). Every completion of a CR task (GrantQuestReward and the paid ProvideGold close) and every broken word (a lapsed
// deadline, an abandoned task) comes here, so a success and a failure can never move the vanilla relation and the giver's
// power by two different rules. Negative values are safe on both calls: vanilla's own failed quests use them
// (ChangeRelationAction.ApplyPlayerRelation(giver, -5), AddPower(-10f)), unlike GainRenownAction (see RenownPenalty).

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Quests;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;

#endregion

namespace CalradiaRemembers.GameState
{
   /// <summary>Applies what a task changes in the vanilla standing of the notable who gave it.</summary>
   internal static class NotableQuestStanding
   {
      /// <summary>
      ///   Moves the player's vanilla relation with <paramref name="giver" /> and the giver's power as the policy says; does
      ///   nothing for a lord, or for a failure that was no broken word. Never throws.
      /// </summary>
      internal static NotableTaskStanding Apply(Hero giver, bool succeeded, bool brokenWord)
      {
         if (giver == null || Hero.MainHero == null) return new NotableTaskStanding();

         NotableTaskStanding s = NotableTaskStandingPolicy.For(new NotableTaskFacts {GiverIsNotable = giver.IsNotable, Succeeded = succeeded, BrokenWord = brokenWord});
         if (s.IsNone) return s;

         try
         {
            if (s.RelationChange != 0) ChangeRelationAction.ApplyPlayerRelation(giver, s.RelationChange, false, true);
            if (s.PowerChange != 0) giver.AddPower(s.PowerChange);
            ModLog.Info($"[QUEST] notable standing: {giver.Name} relation {s.RelationChange:+#;-#;0}, power {s.PowerChange:+#;-#;0} ({(succeeded ? "done" : "broken word")}).");
         }
         catch (System.Exception ex)
         {
            ModLog.Error($"[QUEST] notable standing failed for {giver.Name}: {ex.GetType().Name}: {ex.Message}");
         }

         return s;
      }
   }
}
