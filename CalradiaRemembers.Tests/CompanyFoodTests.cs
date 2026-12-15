// Code written by Gabriel Mailhot, 15/12/2026.
// What CompanyFood decides: whether a company's food runs down at all, and only then how long it lasts. The engine's
// day count divides the stores by the daily loss, so a company that eats nothing (a mod, a perk, provisioning) or gains
// more than it eats gets a nonsense count that read as "no days left". If this is wrong, the characters and the war
// council say the men are starving with full waggons (EvilPoptart1987, Nexus, 14/12/2026), or a patrolling companion
// turns back for food it does not need.

#region

using CalradiaRemembers.Logic.Conditions;
using FluentAssertions;
using NpcMemoryService.Core.Knowledge;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class CompanyFoodTests
   {
      // STAKE (EvilPoptart1987): consumption brought to zero; the engine divides by zero and the int comes out at its
      // minimum. "the AI treats it as if you have no food at all".
      [Test]
      public void GIVEN_a_company_that_eats_nothing_WHEN_banded_THEN_it_is_well_found_not_starving()
      {
         var f = new CompanyFoodFacts {EngineDays = int.MinValue, FoodChange = 0f};

         CompanyFood.Band(f).Should().Be(ProvisionBand.Plentiful);
         CompanyFood.DaysLeft(f).Should().BeNull();
         CompanyFood.LastsUnder(f, 3).Should().BeFalse();
      }

      // STAKE: automatic provisioning that gains more than the men eat gives a negative count; still no hunger.
      [Test]
      public void GIVEN_a_company_that_gains_more_than_it_eats_WHEN_banded_THEN_it_is_well_found()
      {
         var f = new CompanyFoodFacts {EngineDays = -40, FoodChange = 2.5f};

         CompanyFood.Band(f).Should().Be(ProvisionBand.Plentiful);
         CompanyFood.RunsDown(f).Should().BeFalse();
      }

      // STAKE: zero stores and zero consumption is not hunger either: nobody eats, nobody starves.
      [Test]
      public void GIVEN_no_stores_and_no_consumption_WHEN_banded_THEN_no_one_is_starving()
      {
         CompanyFood.Band(new CompanyFoodFacts {EngineDays = int.MinValue, FoodChange = 0f}).Should().NotBe(ProvisionBand.Starving);
      }

      // STAKE: the ordinary case must read exactly as before (bdionysis80's council fix, 10/11/2026, rests on it).
      [TestCase(0, ProvisionBand.Starving)]
      [TestCase(3, ProvisionBand.Short)]
      [TestCase(12, ProvisionBand.Sufficient)]
      [TestCase(60, ProvisionBand.Plentiful)]
      public void GIVEN_a_company_eating_its_stores_WHEN_banded_THEN_the_engine_days_decide(int days, ProvisionBand expected)
      {
         var f = new CompanyFoodFacts {EngineDays = days, FoodChange = -4f};

         CompanyFood.Band(f).Should().Be(expected);
         CompanyFood.DaysLeft(f).Should().Be(days);
      }

      // STAKE: a patrolling companion short of food still turns back for it.
      [Test]
      public void GIVEN_a_party_eating_its_last_days_WHEN_asked_if_it_lasts_under_the_mark_THEN_yes()
      {
         CompanyFood.LastsUnder(new CompanyFoodFacts {EngineDays = 1, FoodChange = -3f}, 3).Should().BeTrue();
      }
   }
}
