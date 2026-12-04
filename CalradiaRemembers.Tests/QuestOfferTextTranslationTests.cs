// Code written by Gabriel Mailhot, 04/12/2026.
// The task offer is shown by key (QuestOfferView, engine side) while QuestOfferText (Logic) stays its English specification,
// pinned by QuestOfferTextTests. AdaletNamluda55 (Discord, 04/12/2026, Turkish, v2.9.1) met the offer in English after
// translating every file: it was composed outside the game's translation. This checks the two copies of the English
// cannot drift: each CR_QUEST_OFFER_ key's English, as the template ships it and filled with the same facts, must be a
// sentence QuestOfferText writes; and every such key is checked here, so a new one cannot slip in unguarded. If it fails,
// a translator translates a sentence the game no longer means, or an English player reads a different offer than the
// specification says.

#region

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using CalradiaRemembers.Logic.Quests;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class QuestOfferTextTranslationTests
    {
        private const string Giver = "Lord Aldric";
        private const string Deed = "ride close to Hvalvik and report what it holds";

        private static Dictionary<string, string> _template;

        // STAKE: the window's title, both ways, says what the specification says.
        [Test]
        public void GIVEN_the_title_keys_WHEN_filled_THEN_they_are_the_titles_the_offer_writes()
        {
            Filled("CR_QUEST_OFFER_TitleTask", ("GIVER", Giver)).Should().Be(QuestOfferText.Title(Task()));
            Filled("CR_QUEST_OFFER_TitleBargain", ("GIVER", Giver)).Should().Be(QuestOfferText.Title(Bargain(RewardGrant.GiveItem)));
        }

        // STAKE: every sentence of the body, each way it can be written, is a sentence of the English offer.
        [Test]
        public void GIVEN_the_body_keys_WHEN_filled_THEN_each_is_a_sentence_of_the_offer()
        {
            string task = QuestOfferText.Body(Task());
            string earns = Filled("CR_QUEST_OFFER_Gold", ("GOLD", "500")) + ", " + Filled("CR_QUEST_OFFER_Regard");

            task.Should().Contain(Filled("CR_QUEST_OFFER_AskTask", ("GIVER", Giver), ("DEED", Deed)));
            task.Should().Contain(Filled("CR_QUEST_OFFER_OnCompletion", ("EARNS", earns)));
            task.Should().Contain(Filled("CR_QUEST_OFFER_DeadlineMany", ("DAYS", "10")));
            task.Should().Contain(Filled("CR_QUEST_OFFER_Choice"));
            QuestOfferText.Body(Bargain(RewardGrant.GiveItem)).Should().Contain(Filled("CR_QUEST_OFFER_AskBargain", ("GIVER", Giver), ("DEED", Deed)));
            QuestOfferText.Body(new QuestOfferFacts {GiverName = Giver, Deed = Deed}).Should().Contain(Filled("CR_QUEST_OFFER_NoReward"));
            QuestOfferText.Body(new QuestOfferFacts {GiverName = Giver, Deed = Deed, RewardGold = 1, DeadlineDays = 1}).Should().Contain(Filled("CR_QUEST_OFFER_DeadlineOne"));
            QuestOfferText.Body(new QuestOfferFacts {GiverName = Giver, Deed = Deed, PeacefulRealm = "Vlandia", PeacefulRealmIsYours = true})
                .Should().Contain(Filled("CR_QUEST_OFFER_PeaceOwn", ("REALM", "Vlandia")));
            QuestOfferText.Body(new QuestOfferFacts {GiverName = Giver, Deed = Deed, PeacefulRealm = "Vlandia"})
                .Should().Contain(Filled("CR_QUEST_OFFER_PeaceOther", ("REALM", "Vlandia")));
        }

        // STAKE: each favour a bargain can pay is named the same way in both copies.
        [TestCase(RewardGrant.JoinParty, "CR_QUEST_OFFER_GrantJoinParty")]
        [TestCase(RewardGrant.GiveItem, "CR_QUEST_OFFER_GrantGiveItem")]
        [TestCase(RewardGrant.GiveTroops, "CR_QUEST_OFFER_GrantGiveTroops")]
        [TestCase(RewardGrant.MarriageConsent, "CR_QUEST_OFFER_GrantMarriageConsent")]
        [TestCase(RewardGrant.ReleasePrisoner, "CR_QUEST_OFFER_GrantReleasePrisoner")]
        [TestCase(RewardGrant.GrantFief, "CR_QUEST_OFFER_GrantFief")]
        [TestCase(RewardGrant.MarriageReward, "CR_QUEST_OFFER_GrantMarriageReward")]
        public void GIVEN_a_grant_key_WHEN_filled_THEN_it_names_the_favour_as_the_offer_does(RewardGrant grant, string id)
            => QuestOfferText.Body(Bargain(grant)).Should().Contain(Filled("CR_QUEST_OFFER_OnCompletion", ("EARNS", Filled(id))));

        // STAKE: the chat's waiting line is the one the specification writes.
        [Test]
        public void GIVEN_the_pending_key_WHEN_filled_THEN_it_is_the_chat_line_the_offer_writes()
            => Filled("CR_QUEST_OFFER_Pending", ("GIVER", Giver), ("DEED", Deed)).Should().Be(QuestOfferText.Pending(Task()));

        // STAKE: a key added to the offer later must be guarded too, or the two copies drift silently from that day.
        [Test]
        public void GIVEN_every_offer_key_in_the_template_WHEN_listed_THEN_each_is_checked_here()
        {
            var checkedHere = new HashSet<string> {
                "CR_QUEST_OFFER_TitleTask", "CR_QUEST_OFFER_TitleBargain", "CR_QUEST_OFFER_AskTask", "CR_QUEST_OFFER_AskBargain",
                "CR_QUEST_OFFER_Gold", "CR_QUEST_OFFER_Regard", "CR_QUEST_OFFER_NoReward", "CR_QUEST_OFFER_OnCompletion",
                "CR_QUEST_OFFER_DeadlineOne", "CR_QUEST_OFFER_DeadlineMany", "CR_QUEST_OFFER_PeaceOwn", "CR_QUEST_OFFER_PeaceOther",
                "CR_QUEST_OFFER_Choice", "CR_QUEST_OFFER_Pending", "CR_QUEST_OFFER_GrantJoinParty", "CR_QUEST_OFFER_GrantGiveItem",
                "CR_QUEST_OFFER_GrantGiveTroops", "CR_QUEST_OFFER_GrantMarriageConsent", "CR_QUEST_OFFER_GrantReleasePrisoner",
                "CR_QUEST_OFFER_GrantFief", "CR_QUEST_OFFER_GrantMarriageReward"
            };

            Template().Keys.Where(k => k.StartsWith("CR_QUEST_OFFER_")).Should().BeEquivalentTo(checkedHere);
        }

        private static QuestOfferFacts Task()
            => new() {GiverName = Giver, Deed = Deed, RewardGold = 500, RewardRelation = 3, DeadlineDays = 10};

        private static QuestOfferFacts Bargain(RewardGrant grant) => new() {GiverName = Giver, Deed = Deed, Grant = grant};

        private static string Filled(string id, params (string Name, string Value)[] variables)
        {
            Template().Should().ContainKey(id, "the English template ships every key the offer shows");
            string text = Template()[id];
            foreach ((string name, string value) in variables) text = text.Replace("{" + name + "}", value);

            return text;
        }

        private static Dictionary<string, string> Template()
        {
            if (_template != null) return _template;
            if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

            string path = Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "ModuleData", "Languages", "EN", "std_CalradiaRemembers_text.xml");
            _template = XDocument.Load(path).Descendants("string")
                                 .Where(s => s.Attribute("id") != null)
                                 .GroupBy(s => (string) s.Attribute("id"))
                                 .ToDictionary(g => g.Key, g => (string) g.First().Attribute("text"));

            return _template;
        }
    }
}
