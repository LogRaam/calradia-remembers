// Code written by Gabriel Mailhot, 04/12/2026.
// Why no task was recorded is shown by key (QuestRefusalView, engine side) while QuestRefusalText.ForThePlayer (Logic) stays its English specification, pinned by its own tests.
// AdaletNamluda55 (Discord, 04/12/2026, Turkish, v2.9.1) met English after translating every file: these sentences were
// composed by a Logic formatter, out of reach of the game's translation. This checks the two copies of the English cannot
// drift: each key's English, as the template ships it and filled with the same facts, must be what the Logic formatter writes;
// and every key of the view is checked here, so a new one cannot slip in unguarded. If it fails, a translator translates a
// sentence the game no longer means, or an English player reads something different from the specification.

#region

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using CalradiaRemembers.Logic.Quests;
using NpcMemoryService.Core.Models;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class QuestRefusalTextTranslationTests
    {
        private static Dictionary<string, string> _template;

        private const string Giver = "Lord Aldric";
        private const string Fief = "Pravend";

        private static QuestRefusalFacts Facts(QuestRefusal reason, RewardGrant grant = RewardGrant.None)
            => new() {Reason = reason, GiverName = Giver, Fief = Fief, Grant = grant};

        // STAKE: each reason a task was not recorded is told to the player in the sentence the specification writes.
        [TestCase(QuestRefusal.FiefRewardsOff, "CR_QUEST_REFUSAL_FiefRewardsOff")]
        [TestCase(QuestRefusal.MarriageRewardsOff, "CR_QUEST_REFUSAL_MarriageRewardsOff")]
        [TestCase(QuestRefusal.HandNotTheirs, "CR_QUEST_REFUSAL_HandNotTheirs")]
        [TestCase(QuestRefusal.NotHireable, "CR_QUEST_REFUSAL_NotHireable")]
        [TestCase(QuestRefusal.PactProtects, "CR_QUEST_REFUSAL_PactProtects")]
        [TestCase(QuestRefusal.OwnSide, "CR_QUEST_REFUSAL_OwnSide")]
        public void GIVEN_a_refusal_key_WHEN_filled_THEN_it_is_the_sentence_the_text_writes(QuestRefusal reason, string id)
            => Filled(id, ("GIVER", Giver)).Should().Be(QuestRefusalText.ForThePlayer(Facts(reason)));

        // STAKE: the fief the giver could not give is named in the sentence the specification writes.
        [Test]
        public void GIVEN_the_fief_not_theirs_key_WHEN_filled_THEN_it_is_the_sentence_the_text_writes()
            => Filled("CR_QUEST_REFUSAL_FiefNotTheirs", ("GIVER", Giver), ("FIEF", Fief)).Should().Be(QuestRefusalText.ForThePlayer(Facts(QuestRefusal.FiefNotTheirs)));

        // STAKE: an offer that could not be matched to the world is told in the specification's sentence.
        [Test]
        public void GIVEN_the_not_placed_key_WHEN_read_THEN_it_is_the_sentence_the_text_writes()
            => Filled("CR_QUEST_REFUSAL_NotPlaced").Should().Be(QuestRefusalText.ForThePlayer(Facts(QuestRefusal.NotPlaced)));

        // STAKE: each favour the game cannot pay is named as the specification names it.
        [TestCase(RewardGrant.GiveItem, "CR_QUEST_REFUSAL_GrantItem")]
        [TestCase(RewardGrant.GiveTroops, "CR_QUEST_REFUSAL_GrantTroops")]
        [TestCase(RewardGrant.ReleasePrisoner, "CR_QUEST_REFUSAL_GrantPrisoner")]
        [TestCase(RewardGrant.JoinParty, "CR_QUEST_REFUSAL_GrantFavour")]
        public void GIVEN_a_grant_key_WHEN_filled_THEN_the_unpayable_sentence_names_it_as_the_text_does(RewardGrant grant, string id)
            => Filled("CR_QUEST_REFUSAL_GrantNotPayable", ("GIVER", Giver), ("GRANT", Filled(id)))
               .Should().Be(QuestRefusalText.ForThePlayer(Facts(QuestRefusal.GrantNotPayable, grant)));

        // STAKE: the fallback words for a missing giver and a missing fief are the ones the specification writes.
        [Test]
        public void GIVEN_no_giver_and_no_fief_WHEN_the_fallback_keys_are_filled_THEN_they_are_what_the_text_writes()
        {
            var bare = new QuestRefusalFacts {Reason = QuestRefusal.FiefNotTheirs};

            Filled("CR_QUEST_REFUSAL_FiefNotTheirs", ("GIVER", Filled("CR_QUEST_REFUSAL_They")), ("FIEF", Filled("CR_QUEST_REFUSAL_AFief")))
                .Should().Be(QuestRefusalText.ForThePlayer(bare));
        }

        // STAKE: a key added to the view later must be guarded too, or the copies drift silently from that day.
        [Test]
        public void GIVEN_every_refusal_key_in_the_template_WHEN_listed_THEN_each_is_checked_here()
        {
            var checkedHere = new HashSet<string> {
                "CR_QUEST_REFUSAL_FiefRewardsOff", "CR_QUEST_REFUSAL_FiefNotTheirs", "CR_QUEST_REFUSAL_MarriageRewardsOff",
                "CR_QUEST_REFUSAL_HandNotTheirs", "CR_QUEST_REFUSAL_NotHireable", "CR_QUEST_REFUSAL_GrantNotPayable",
                "CR_QUEST_REFUSAL_PactProtects", "CR_QUEST_REFUSAL_OwnSide", "CR_QUEST_REFUSAL_NotPlaced", "CR_QUEST_REFUSAL_GrantItem", "CR_QUEST_REFUSAL_GrantTroops",
                "CR_QUEST_REFUSAL_GrantPrisoner", "CR_QUEST_REFUSAL_GrantFavour", "CR_QUEST_REFUSAL_They", "CR_QUEST_REFUSAL_AFief"
            };

            Template().Keys.Where(k => k.StartsWith("CR_QUEST_REFUSAL_")).Should().BeEquivalentTo(checkedHere);
        }

        private static string Filled(string id, params (string Name, string Value)[] variables)
        {
            Template().Should().ContainKey(id, "the English template ships every key the view shows");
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
