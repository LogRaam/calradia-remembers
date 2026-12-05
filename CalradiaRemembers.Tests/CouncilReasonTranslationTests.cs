// Code written by Gabriel Mailhot, 04/12/2026.
// Why a council pledge failed is shown by key (CouncilReasonView, engine side) while the English reason stays where it is
// written (CouncilLift and the pledge behaviors), because that English is also the council's record: the ledger's MarkFailed
// and the note a model reads. AdaletNamluda55 (Discord, 04/12/2026, Turkish, v2.9.1) met English in every "could not be carried
// out: ..." line. The view cannot be run in a test (it needs the game's text engine), so this reads the sources: every fixed
// reason the council writes must have its case in the view, each case must carry a key whose English is its own words, and each
// reason that holds a name or a figure must match its key's shape. If it fails, a reason reaches the player in English again, or a
// translator is handed a sentence the council no longer writes.

#region

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class CouncilReasonTranslationTests
    {
        private static Dictionary<string, string> _template;

        private static readonly string[] PledgeBehaviors = {"Hostage", "Pact", "Stipend", "Tribute", "TroopDelivery", "Ward"};

        // STAKE: each case of the view carries a key whose English, as the template ships it, is the very words of the case, so
        // what a translator is handed is what the council writes in its record.
        [Test]
        public void GIVEN_each_case_of_the_reason_view_WHEN_its_key_is_read_THEN_the_english_is_the_words_of_the_case()
        {
            List<(string English, string Id, string Tagged)> cases = ViewCases();

            cases.Should().HaveCountGreaterThan(80, "the view must translate the whole fixed set of reasons");
            foreach ((string english, string id, string tagged) in cases)
            {
                tagged.Should().Be(english, $"the key {id} must say the words of the reason it stands for");
                Template().Should().ContainKey(id);
                Template()[id].Should().Be(english);
            }

            cases.Select(c => c.Id).Should().OnlyHaveUniqueItems("one id is one text");
        }

        // STAKE: every fixed reason the council or a pledge behavior writes has its case in the view, so none reaches the player in
        // English. A new reason written in CouncilLift without its case fails here, on the day it is added.
        [Test]
        public void GIVEN_the_fixed_reasons_the_council_writes_WHEN_listed_THEN_the_view_has_a_case_for_each()
        {
            if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");
            HashSet<string> translated = ViewCases().Select(c => c.English).ToHashSet();
            var written = new HashSet<string>();

            string lift = Source("CalradiaRemembers", "Chat", "CouncilLift.cs");
            foreach (Match m in Regex.Matches(lift, "const string reason = \"([^\"]+)\";")) written.Add(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(lift, "(?:return|=>|\\?|:|=) \"([a-z][^\"]*\\.)\"")) written.Add(m.Groups[1].Value);
            foreach (string behavior in PledgeBehaviors)
                foreach (Match m in Regex.Matches(Source("CalradiaRemembers", "Assemblies", $"Council{behavior}Behavior.cs"), "failReason = \"([^\"]+)\";"))
                    written.Add(m.Groups[1].Value);

            written.Should().HaveCountGreaterThan(80);
            written.Except(translated).Should().BeEmpty("each of these reaches the screen in English: add its case to CouncilReasonView.Shown");
        }

        // STAKE: a reason that names someone or a figure is rebuilt from its English shape: the view's pattern must match its own key
        // filled with names, hand back each name where it belongs, and the council must still write that shape.
        [Test]
        public void GIVEN_the_reasons_that_carry_a_name_WHEN_the_key_is_filled_THEN_the_view_pattern_gives_each_name_back_and_the_council_writes_the_shape()
        {
            if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");
            string view = Source("CalradiaRemembers", "Chat", "CouncilReasonView.cs");
            string written = Source("CalradiaRemembers", "Chat", "CouncilLift.cs") + Source("CalradiaRemembers", "Assemblies", "CouncilStipendBehavior.cs");

            MatchCollection shaped = Regex.Matches(view, "new Regex\\(\"((?:[^\"\\\\]|\\\\.)*)\"\\)\\.Match\\(english\\)\\)\\.Success\\)\\s*return CrText\\.T\\(\"\\{=(CR_COUNCIL_Reason\\w+)\\}((?:[^\"\\\\]|\\\\.)*)\"");
            shaped.Count.Should().BeGreaterThan(8);
            foreach (Match m in shaped)
            {
                string pattern = Regex.Unescape(m.Groups[1].Value);
                string id = m.Groups[2].Value;
                string english = Template()[id];

                var samples = new Dictionary<string, string>();
                string filled = Regex.Replace(english, "\\{([A-Z]+)\\}", v => samples[v.Groups[1].Value] = "Sample" + v.Groups[1].Value.ToLowerInvariant());

                Match back = Regex.Match(filled, pattern);
                back.Success.Should().BeTrue($"the pattern of {id} must match its own English");
                foreach (KeyValuePair<string, string> s in samples) back.Groups[s.Key].Value.Should().Be(s.Value, $"{id} gives {s.Key} back");

                string asWritten = Regex.Escape(english).Replace("\\ ", " ");
                asWritten = Regex.Replace(asWritten, "\\\\\\{[A-Z]+\\}", "\\{[^}]+\\}");
                Regex.IsMatch(written, asWritten).Should().BeTrue($"the council must still write the shape of {id}: \"{english}\"");
            }
        }

        // STAKE: a key added to the reason view later must be guarded too, or the copies drift silently from that day.
        [Test]
        public void GIVEN_every_reason_key_in_the_template_WHEN_listed_THEN_each_is_in_the_view()
        {
            string view = Source("CalradiaRemembers", "Chat", "CouncilReasonView.cs");
            IEnumerable<string> inView = Regex.Matches(view, "\\{=(CR_COUNCIL_Reason\\w+)\\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct();

            Template().Keys.Where(k => k.StartsWith("CR_COUNCIL_Reason")).Should().BeEquivalentTo(inView);
        }

        private static List<(string English, string Id, string Tagged)> ViewCases()
        {
            if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");
            string view = Source("CalradiaRemembers", "Chat", "CouncilReasonView.cs");

            return Regex.Matches(view, "case \"((?:[^\"\\\\]|\\\\.)*)\": return CrText\\.T\\(\"\\{=(CR_COUNCIL_Reason\\w+)\\}((?:[^\"\\\\]|\\\\.)*)\"\\);")
                        .Cast<Match>().Select(m => (Regex.Unescape(m.Groups[1].Value), m.Groups[2].Value, Regex.Unescape(m.Groups[3].Value))).ToList();
        }

        private static string Source(params string[] parts) => File.ReadAllText(Path.Combine(new[] {SourceTree.ModRepo!}.Concat(parts).ToArray()));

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
