// Code written by Gabriel Mailhot, 06/12/2026.
// A task done for a notable rewards as the game's own notable quests do (Gabriel, 06/12/2026, asked how a commoner's task
// should pay: "comme les quetes"), after CatWithFourEyes (Discord, 04/12/2026) asked for notables with local interests. A
// CR task paid only gold from the giver's purse and the mod's own regard; the game's notable quests (SandBox issues, read in
// the decompiled 1.4.8 tree, Hero.AddPower confirmed in 1.5.7) move the vanilla relation with the giver by 5
// (RelationshipChangeWithQuestGiver = 5, the commonest success value) and the giver's power by 10 (AddPower(10f)), and on a
// failure by -5 and -10 (the commonest failure values). So a notable's task now does the same on top of the gold and regard,
// and a broken word costs the same; a no-fault lapse (a bandit lair that hid) costs nothing here.

namespace CalradiaRemembers.Logic.Quests
{
   /// <summary>How a task ended, as the vanilla standing of its giver weighs it.</summary>
   public sealed class NotableTaskFacts
   {
      /// <summary>The giver is a settlement notable (merchant, artisan, headman, rural notable, gang leader, preacher).</summary>
      public bool GiverIsNotable { get; init; }

      /// <summary>The task was done.</summary>
      public bool Succeeded { get; init; }

      /// <summary>The task failed as a broken word (abandoned or let lapse), not as a lapse nobody could help.</summary>
      public bool BrokenWord { get; init; }
   }

   /// <summary>What a task changes in the vanilla standing of a notable who gave it.</summary>
   public sealed class NotableTaskStanding
   {
      /// <summary>The change to the player's vanilla relation with the giver.</summary>
      public int RelationChange { get; init; }

      /// <summary>The change to the giver's power among the notables of their place.</summary>
      public int PowerChange { get; init; }

      /// <summary>Nothing changes.</summary>
      public bool IsNone => RelationChange == 0 && PowerChange == 0;
   }

   /// <summary>The vanilla standing a notable's task moves, as the game's own notable quests move it. Pure.</summary>
   public static class NotableTaskStandingPolicy
   {
      /// <summary>Relation with the giver on success (vanilla RelationshipChangeWithQuestGiver = 5).</summary>
      public const int RelationChangeOnSuccess = 5;

      /// <summary>The giver's power on success (vanilla AddPower(10f)).</summary>
      public const int PowerChangeOnSuccess = 10;

      /// <summary>Relation with the giver on a broken word (vanilla RelationshipChangeWithQuestGiver = -5).</summary>
      public const int RelationChangeOnFailure = -5;

      /// <summary>The giver's power on a broken word (vanilla AddPower(-10f)).</summary>
      public const int PowerChangeOnFailure = -10;

      /// <summary>What this ending changes; nothing for a lord, nor for a failure that was no broken word.</summary>
      public static NotableTaskStanding For(NotableTaskFacts f)
      {
         if (f == null || !f.GiverIsNotable) return new NotableTaskStanding();
         if (f.Succeeded) return new NotableTaskStanding {RelationChange = RelationChangeOnSuccess, PowerChange = PowerChangeOnSuccess};

         return f.BrokenWord ? new NotableTaskStanding {RelationChange = RelationChangeOnFailure, PowerChange = PowerChangeOnFailure} : new NotableTaskStanding();
      }
   }
}
