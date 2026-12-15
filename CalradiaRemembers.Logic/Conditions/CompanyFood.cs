// Code written by Gabriel Mailhot, 15/12/2026.
// EvilPoptart1987 (Nexus, 14/12/2026, on 3.0.1): "If you manage to get food consumption to 0 through mod / unlimited
// levelling / automatic provisioning, the AI treats it as if you have no food at all and complain about having no food."
// The engine counts a company's days of food as stores / (100 * -FoodChange) (MobileParty.GetNumDaysForFoodToLast, 1.5.7):
// with nothing eaten it divides by zero, and with more gained than eaten it goes negative; either way the int read as
// "no days left", so the company "starved", the council said "food for 0 days", and a patrolling companion turned back
// for food. Whether the food runs down at all is read first, from FoodChange itself; the day count only matters when it does.

#region

using System;
using NpcMemoryService.Core.Knowledge;

#endregion

namespace CalradiaRemembers.Logic.Conditions
{
   /// <summary>What the game says of a company's food, read by the host.</summary>
   public sealed class CompanyFoodFacts
   {
      /// <summary>The engine's own count of days (GetNumDaysForFoodToLast): meaningless unless the food runs down.</summary>
      public int EngineDays { get; init; }

      /// <summary>The engine's daily food balance: negative when the company eats more than it gains.</summary>
      public float FoodChange { get; init; }
   }

   /// <summary>Pure: how long a company's food lasts, when it runs down at all.</summary>
   public static class CompanyFood
   {
      /// <summary>True when the company eats more than it gains, the only case where a count of days means anything.</summary>
      public static bool RunsDown(CompanyFoodFacts f) => f != null && f.FoodChange < 0f;

      /// <summary>The provisions band: the engine's days when the food runs down, "well found" when it does not.</summary>
      public static ProvisionBand Band(CompanyFoodFacts f)
         => f == null ? ProvisionBand.Unknown : RunsDown(f) ? ConditionBands.Provisions(f.EngineDays) : ProvisionBand.Plentiful;

      /// <summary>The days left, never negative, when the food runs down; null when it does not.</summary>
      public static int? DaysLeft(CompanyFoodFacts f) => RunsDown(f) ? Math.Max(0, f.EngineDays) : (int?) null;

      /// <summary>True when the food runs down and lasts fewer than <paramref name="days" />.</summary>
      public static bool LastsUnder(CompanyFoodFacts f, int days) => RunsDown(f) && f.EngineDays < days;
   }
}
