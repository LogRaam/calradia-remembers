// Code written by Gabriel Mailhot, 04/12/2026.
// The status line of a companion's errand is shown by key (CompanionErrandJournalView, engine side) while CompanionErrandJournalText.BuildStatusLine (Logic) stays its English specification, pinned by its own tests.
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
using CalradiaRemembers.Logic.Companions;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class CompanionErrandJournalTextTranslationTests
    {
        private static Dictionary<string, string> _template;

        private const string Companion = "Selene";
        private const string Town = "Vlandia's Pravend";

        // STAKE: each purpose an errand rides out for is told in the whole sentence the specification writes.
        [TestCase(CompanionMissionType.Spy, "CR_ERRAND_OutboundSpy")]
        [TestCase(CompanionMissionType.Steal, "CR_ERRAND_OutboundSteal")]
        [TestCase(CompanionMissionType.Barter, "CR_ERRAND_OutboundBarter")]
        [TestCase(CompanionMissionType.Envoy, "CR_ERRAND_OutboundEnvoy")]
        public void GIVEN_an_outbound_key_WHEN_filled_THEN_it_is_the_status_the_journal_text_writes(CompanionMissionType type, string id)
            => Filled(id, ("NAME", Companion), ("TOWN", Town))
               .Should().Be(CompanionErrandJournalText.BuildStatusLine(type, CompanionErrandPhase.Outbound, Companion, Town));

        // STAKE: an errand of any other kind falls back to the same purpose in both copies.
        [Test]
        public void GIVEN_the_news_outbound_key_WHEN_filled_THEN_it_is_the_default_purpose_the_journal_text_writes()
        {
            string expected = CompanionErrandJournalText.BuildStatusLine(CompanionMissionType.Spy + 99, CompanionErrandPhase.Outbound, Companion, Town);

            Filled("CR_ERRAND_OutboundNews", ("NAME", Companion), ("TOWN", Town)).Should().Be(expected);
        }

        // STAKE: every later phase of the errand reads the same in both copies.
        [TestCase(CompanionErrandPhase.Lingering, "CR_ERRAND_Reached")]
        [TestCase(CompanionErrandPhase.Returning, "CR_ERRAND_Returning")]
        [TestCase(CompanionErrandPhase.AwaitingReunion, "CR_ERRAND_Waylaid")]
        public void GIVEN_a_phase_key_WHEN_filled_THEN_it_is_the_status_the_journal_text_writes(CompanionErrandPhase phase, string id)
            => Filled(id, ("NAME", Companion), ("TOWN", Town))
               .Should().Be(CompanionErrandJournalText.BuildStatusLine(CompanionMissionType.Spy, phase, Companion, Town));

        // STAKE: an unknown phase falls back to the same sentence in both copies.
        [Test]
        public void GIVEN_the_away_key_WHEN_filled_THEN_it_is_the_status_of_an_unknown_phase()
            => Filled("CR_ERRAND_Away", ("NAME", Companion))
               .Should().Be(CompanionErrandJournalText.BuildStatusLine(CompanionMissionType.Spy, CompanionErrandPhase.Returning + 99, Companion, Town));

        // STAKE: the fallback words for a missing name and a missing town are the ones the journal text writes.
        [Test]
        public void GIVEN_no_name_and_no_town_WHEN_the_fallback_keys_are_filled_THEN_they_are_what_the_journal_text_writes()
            => Filled("CR_ERRAND_Reached", ("NAME", Filled("CR_ERRAND_YourCompanion")), ("TOWN", Filled("CR_ERRAND_ATown")))
               .Should().Be(CompanionErrandJournalText.BuildStatusLine(CompanionMissionType.Spy, CompanionErrandPhase.Lingering, null, null));

        // STAKE: a key added to the view later must be guarded too, or the copies drift silently from that day.
        [Test]
        public void GIVEN_every_errand_key_in_the_template_WHEN_listed_THEN_each_is_checked_here()
        {
            var checkedHere = new HashSet<string> {
                "CR_ERRAND_OutboundSpy", "CR_ERRAND_OutboundSteal", "CR_ERRAND_OutboundBarter", "CR_ERRAND_OutboundEnvoy",
                "CR_ERRAND_OutboundNews", "CR_ERRAND_Reached", "CR_ERRAND_Returning", "CR_ERRAND_Waylaid", "CR_ERRAND_Away",
                "CR_ERRAND_YourCompanion", "CR_ERRAND_ATown"
            };

            Template().Keys.Where(k => k.StartsWith("CR_ERRAND_")).Should().BeEquivalentTo(checkedHere);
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
