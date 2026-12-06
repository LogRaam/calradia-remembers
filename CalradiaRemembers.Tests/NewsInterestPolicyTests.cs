// Code written by Gabriel Mailhot, 06/12/2026.
// NewsInterestPolicy decides which news reaches a character first, by their station: a ruler the fate of realms, a lord his
// house and his realm's fighting, a merchant or headman what touches their own town and lands and what hunger does, a gang
// leader the gallows and the scandals. CatWithFourEyes (Discord, 04/12/2026): "it was strange to constantly having portuguese
// merchants, asking about 'Somebody beat Nobody in battle near Stockholm'." If this is wrong, every station opens on the same
// battles of lords again, or a ruler is told of a bandit skirmish, or news is dropped that a character should have heard.

#region

using System.Collections.Generic;
using CalradiaRemembers.Logic.RealmTidings;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class NewsInterestPolicyTests
   {
      private static readonly NewsItemFacts DistantBattle = new() {Kind = NewsKind.Battle, Magnitude = 45};
      private static readonly NewsItemFacts HomeHardship = new() {Kind = NewsKind.Hardship, Magnitude = 30, AtHome = true};
      private static readonly NewsItemFacts BanditSkirmish = new() {Kind = NewsKind.Battle, Magnitude = 25, OwnRealm = true};

      // THE REPORT: a merchant's few pieces of news were lords' battles far away. What touches her own town comes first.
      [Test]
      public void GIVEN_a_distant_battle_and_hunger_in_her_own_town_WHEN_a_merchant_hears_the_news_THEN_the_town_comes_first()
      {
         NewsInterestPolicy.Order("merchant", new List<NewsItemFacts> {DistantBattle, HomeHardship}).Should().Equal(1, 0);
      }

      // STAKE: fewer facts, never vaguer: a merchant with nothing closer still hears of the battle rather than nothing.
      [Test]
      public void GIVEN_only_a_distant_battle_WHEN_a_merchant_hears_the_news_THEN_she_still_hears_it()
      {
         NewsInterestPolicy.InterestOf("merchant", DistantBattle).Should().Be(NewsInterest.Low);
         NewsInterestPolicy.Order("merchant", new List<NewsItemFacts> {DistantBattle}).Should().Equal(0);
      }

      // THE REPORT: rulers are "not very interested in things like mentioning small skirmish with bandits", even in their own
      // realm; a battle their own house fought still reaches them whatever its size.
      [Test]
      public void GIVEN_a_skirmish_WHEN_a_ruler_hears_the_news_THEN_it_does_not_reach_him_unless_his_house_fought_it()
      {
         NewsInterestPolicy.InterestOf("ruler", BanditSkirmish).Should().Be(NewsInterest.NotHeard);
         NewsInterestPolicy.InterestOf("ruler", new NewsItemFacts {Kind = NewsKind.Battle, Magnitude = 25, OwnHouse = true}).Should().Be(NewsInterest.High);
      }

      // THE REPORT: a ruler has "full access to things happening in the world": a town taken, a rising, an execution come first.
      [Test]
      public void GIVEN_a_town_taken_abroad_and_a_marriage_WHEN_a_ruler_hears_the_news_THEN_the_town_comes_first()
      {
         var marriage = new NewsItemFacts {Kind = NewsKind.Marriage, Magnitude = 40};
         var captured = new NewsItemFacts {Kind = NewsKind.SettlementCaptured, Magnitude = 50};

         NewsInterestPolicy.Order("ruler", new List<NewsItemFacts> {marriage, captured}).Should().Equal(1, 0);
      }

      // THE REPORT: an ordinary lord hears "more detailed info for their clan", and his realm's fighting before a war abroad.
      [Test]
      public void GIVEN_his_house_in_a_skirmish_and_a_battle_abroad_WHEN_a_lord_hears_the_news_THEN_his_house_comes_first()
      {
         var ownHouseSkirmish = new NewsItemFacts {Kind = NewsKind.Battle, Magnitude = 25, OwnHouse = true};

         NewsInterestPolicy.Order("lord", new List<NewsItemFacts> {DistantBattle, ownHouseSkirmish}).Should().Equal(1, 0);
         NewsInterestPolicy.InterestOf("lord", new NewsItemFacts {Kind = NewsKind.Battle, Magnitude = 45, OwnRealm = true}).Should().Be(NewsInterest.High);
      }

      // STAKE: a gang leader cares for the gallows and the gossip, not for who won a field battle far away.
      [Test]
      public void GIVEN_an_execution_and_a_distant_battle_WHEN_a_gang_leader_hears_the_news_THEN_the_execution_comes_first()
      {
         var execution = new NewsItemFacts {Kind = NewsKind.Execution, Magnitude = 50};

         NewsInterestPolicy.Order("gangleader", new List<NewsItemFacts> {DistantBattle, execution}).Should().Equal(1, 0);
      }

      // STAKE: a companion or a wanderer has no station to tilt the talk: the news keeps the order the world gave it.
      [Test]
      public void GIVEN_a_wanderer_WHEN_he_hears_the_news_THEN_the_order_is_unchanged()
      {
         NewsInterestPolicy.Order("wanderer", new List<NewsItemFacts> {DistantBattle, HomeHardship, BanditSkirmish}).Should().Equal(0, 1, 2);
         NewsInterestPolicy.Order(null, new List<NewsItemFacts> {DistantBattle, HomeHardship}).Should().Equal(0, 1);
      }

      // STAKE: within one interest the best-known item stays first, or the ranking by recency and reach is thrown away.
      [Test]
      public void GIVEN_two_items_of_the_same_interest_WHEN_ordered_THEN_the_given_order_is_kept()
      {
         var hunger = new NewsItemFacts {Kind = NewsKind.Hardship, Magnitude = 30};

         NewsInterestPolicy.Order("headman", new List<NewsItemFacts> {hunger, HomeHardship}).Should().Equal(0, 1);
      }
   }
}
