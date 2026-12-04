// Code written by Gabriel Mailhot, 04/12/2026.
// The relief notice is shown by key (HelpPleaView, engine side) while HelpPleaWording.ReliefNotice (Logic) stays its English specification, pinned by its own tests.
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
using CalradiaRemembers.Logic.HelpPleas;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class HelpPleaWordingTranslationTests
    {
        private static Dictionary<string, string> _template;

        // STAKE: a relief that brings men and food is told in the sentence the specification writes.
        [Test]
        public void GIVEN_the_heart_key_WHEN_filled_THEN_it_is_the_notice_the_wording_writes()
            => Filled("CR_PLEA_ReliefHeart", ("PLACE", "Pravend")).Should().Be(HelpPleaWording.ReliefNotice("Pravend", true));

        // STAKE: a relief that brings food alone is told in the sentence the specification writes.
        [Test]
        public void GIVEN_the_food_key_WHEN_filled_THEN_it_is_the_notice_the_wording_writes()
            => Filled("CR_PLEA_ReliefFood", ("PLACE", "Pravend")).Should().Be(HelpPleaWording.ReliefNotice("Pravend", false));

        // STAKE: a key added to the relief notice later must be guarded too. Other CR_PLEA_ ids belong to the journal closings
        // and are left out by prefix.
        [Test]
        public void GIVEN_every_relief_key_in_the_template_WHEN_listed_THEN_each_is_checked_here()
        {
            string[] viewOwn = {"CR_PLEA_ReliefHeart", "CR_PLEA_ReliefFood"};

            Template().Keys.Where(k => k.StartsWith("CR_PLEA_Relief")).Should().BeEquivalentTo(viewOwn);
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
