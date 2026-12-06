// Code written by Gabriel Mailhot, 06/12/2026.
// QuestMenuStationPolicy decides which deeds of the grounded quest menu a giver of each station may ask for, and in what
// order. CatWithFourEyes (Discord, 04/12/2026) wanted notables with "local interests - like disperse a band or clear a hideout
// in their sight range, or bring them some products, not represented on market"; Gabriel (06/12/2026) ruled the lords' deeds
// off a commoner's menu: "les enlever". If this is wrong, a merchant asks the player to hunt an enemy lord or plead before the
// crown again, or a lord loses the deeds of his rank.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.Quests;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class QuestMenuStationPolicyTests
   {
      private static QuestMenuEntry E(string token, bool local = false) => new() {TypeToken = token, Cue = token, IsLocalNeed = local};

      private static List<QuestMenuEntry> LordsMenu() => new() {
         E("bandit_hideout"), E("bandit_clear"), E("attack_lord"), E("rescue_prisoner"), E("deliver_letter"), E("earn_regard"),
         E("plead_case"), E("reinforce_garrison"), E("provide_goods", true), E("provide_goods"), E("craft_weapon")
      };

      // THE RULING (Gabriel, 06/12/2026, "les enlever"): a merchant never asks the player to hunt an enemy lord, rescue a
      // captive lord, plead before the crown or man a garrison.
      [Test]
      public void GIVEN_a_menu_with_lords_deeds_WHEN_a_merchant_offers_it_THEN_only_the_deeds_of_her_own_ground_remain()
      {
         var tokens = QuestMenuStationPolicy.Shape("merchant", LordsMenu()).Select(e => e.TypeToken).ToList();

         tokens.Should().OnlyContain(t => t == "provide_goods" || t == "bandit_clear" || t == "bandit_hideout" || t == "deliver_letter");
      }

      // THE REPORT: "bring them some products, not represented on market": what her own town lacks comes first, and the
      // generic supply ask is not offered beside it.
      [Test]
      public void GIVEN_her_town_lacks_a_good_WHEN_a_merchant_offers_her_menu_THEN_that_need_comes_first_and_the_generic_ask_is_gone()
      {
         IReadOnlyList<QuestMenuEntry> menu = QuestMenuStationPolicy.Shape("merchant", LordsMenu());

         menu[0].IsLocalNeed.Should().BeTrue();
         menu.Count(e => e.TypeToken == "provide_goods").Should().Be(1);
      }

      // THE REPORT: "disperse a band or clear a hideout in their sight range" before a letter elsewhere; with no local need,
      // the generic supply ask comes last.
      [Test]
      public void GIVEN_no_local_need_WHEN_a_headman_offers_his_menu_THEN_the_bandits_come_first_and_the_supply_ask_last()
      {
         var menu = new List<QuestMenuEntry> {E("provide_goods"), E("deliver_letter"), E("bandit_hideout"), E("bandit_clear")};

         QuestMenuStationPolicy.Shape("headman", menu).Select(e => e.TypeToken).Should().Equal("bandit_clear", "bandit_hideout", "deliver_letter", "provide_goods");
      }

      // STAKE: a lord's menu is his rank's, untouched: the war, the court and the forge stay.
      [Test]
      public void GIVEN_a_lord_or_a_companion_WHEN_the_menu_is_shaped_THEN_it_is_unchanged()
      {
         QuestMenuStationPolicy.Shape("lord", LordsMenu()).Select(e => e.TypeToken).Should().Equal(LordsMenu().Select(e => e.TypeToken));
         QuestMenuStationPolicy.Shape("companion", LordsMenu()).Should().HaveCount(LordsMenu().Count);
         QuestMenuStationPolicy.Shape(null, LordsMenu()).Should().HaveCount(LordsMenu().Count);
      }

      // STAKE: a gang leader and a preacher are commoners too: no war, no court.
      [Test]
      public void GIVEN_a_gang_leader_or_a_preacher_WHEN_the_menu_is_shaped_THEN_the_lords_deeds_are_gone()
      {
         foreach (string station in new[] {"gangleader", "preacher", "artisan", "ruralnotable"})
            QuestMenuStationPolicy.Shape(station, LordsMenu()).Should().NotContain(e => e.TypeToken == "attack_lord" || e.TypeToken == "plead_case");
      }

      // THE RULING (Gabriel, 06/12/2026, a notable brings the ask himself): a merchant whose town lacks a good has that
      // trouble to raise; it is the very entry her menu offers first.
      [Test]
      public void GIVEN_her_town_lacks_a_good_WHEN_a_merchants_pressing_need_is_read_THEN_it_is_that_need()
      {
         var need = new QuestMenuEntry {TypeToken = "provide_goods", IsLocalNeed = true, Topic = "Pravend's want of salt", Cue = "c"};
         var menu = new List<QuestMenuEntry> {E("deliver_letter"), need, E("provide_goods")};

         QuestMenuStationPolicy.PressingLocalNeed("merchant", menu).Should().BeSameAs(need);
      }

      // STAKE: a notable with nothing of his own ground to ask (only a letter, or the generic supply) does not seek the
      // player out; and a lord never asks through this door.
      [Test]
      public void GIVEN_no_trouble_of_their_ground_or_a_lord_WHEN_the_pressing_need_is_read_THEN_there_is_none()
      {
         QuestMenuStationPolicy.PressingLocalNeed("headman", new List<QuestMenuEntry> {E("deliver_letter"), E("provide_goods")}).Should().BeNull();
         var bandits = new QuestMenuEntry {TypeToken = "bandit_clear", Topic = "bandits around Pravend", Cue = "c"};
         QuestMenuStationPolicy.PressingLocalNeed("lord", new List<QuestMenuEntry> {bandits}).Should().BeNull();
         QuestMenuStationPolicy.PressingLocalNeed("headman", new List<QuestMenuEntry> {bandits}).Should().BeSameAs(bandits);
      }

      // STAKE: the commoner's own words for the supply ask: no horses for a host they do not lead.
      [Test]
      public void GIVEN_the_commoners_supply_ask_WHEN_read_THEN_it_asks_no_horses_for_a_host()
      {
         QuestMenuStationPolicy.CommonerSupplyCue.Should().NotContain("horse").And.Contain("set category + required_count");
      }
   }
}
