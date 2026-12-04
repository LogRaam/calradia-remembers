// Code written by Gabriel Mailhot, 04/12/2026.
// The leave-house window and notice is shown by key (LeaveHouseView, engine side) while LeaveHouseWording (Logic) stays its English specification, pinned by its own tests.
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
using CalradiaRemembers.Logic.Marriage;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class LeaveHouseWordingTranslationTests
    {
        private static Dictionary<string, string> _template;

        private static LeaveHouseWordingFacts Facts(bool female) => new() {RulerName = "Rhagaea", RulerHouse = "Battania", RulerIsFemale = female, PlayerHouse = "Clan Dorn"};

        // STAKE: the window's title is the one the specification writes.
        [Test]
        public void GIVEN_the_title_key_WHEN_filled_THEN_it_is_the_title_the_wording_writes()
            => Filled("CR_LEAVEHOUSE_InquiryTitle", ("RULER", "Rhagaea")).Should().Be(LeaveHouseWording.InquiryTitle(Facts(true)));

        // STAKE: the confirm button says what the specification's constant says.
        [Test]
        public void GIVEN_the_confirm_key_WHEN_read_THEN_it_is_the_button_the_wording_names()
            => Filled("CR_LEAVEHOUSE_ConfirmButton").Should().Be(LeaveHouseWording.ConfirmButton);

        // STAKE: the road through the heir is announced in the sentence the specification writes.
        [Test]
        public void GIVEN_the_heir_key_WHEN_filled_THEN_it_is_the_notice_the_wording_writes()
            => Filled("CR_LEAVEHOUSE_ChosenHeir", ("HOUSE", "Clan Dorn"), ("RULER", "Rhagaea"))
               .Should().Be(LeaveHouseWording.ChosenNotice(LeaveHouseRoad.ThroughTheHeir, Facts(true)));

        // STAKE: the road of giving everything is announced with the right pronoun for a woman ruler.
        [Test]
        public void GIVEN_the_give_all_her_key_WHEN_filled_THEN_it_is_the_notice_the_wording_writes_for_a_woman()
            => Filled("CR_LEAVEHOUSE_ChosenGiveAllHer", ("RULER", "Rhagaea"))
               .Should().Be(LeaveHouseWording.ChosenNotice(LeaveHouseRoad.GiveHerAll, Facts(true)));

        // STAKE: the road of giving everything is announced with the right pronoun for a man ruler.
        [Test]
        public void GIVEN_the_give_all_him_key_WHEN_filled_THEN_it_is_the_notice_the_wording_writes_for_a_man()
            => Filled("CR_LEAVEHOUSE_ChosenGiveAllHim", ("RULER", "Rhagaea"))
               .Should().Be(LeaveHouseWording.ChosenNotice(LeaveHouseRoad.GiveHerAll, Facts(false)));

        // STAKE: a key added to the view later must be guarded too, or the copies drift silently from that day. Two ids of this
        // prefix (the picker body, "Not yet") belong to the window's own code and are left out by name.
        [Test]
        public void GIVEN_every_leave_house_view_key_in_the_template_WHEN_listed_THEN_each_is_checked_here()
        {
            string[] viewOwn = {
                "CR_LEAVEHOUSE_InquiryTitle", "CR_LEAVEHOUSE_ConfirmButton", "CR_LEAVEHOUSE_ChosenHeir", "CR_LEAVEHOUSE_ChosenGiveAllHer",
                "CR_LEAVEHOUSE_ChosenGiveAllHim"
            };
            string[] other = {"CR_LEAVEHOUSE_NotYet", "CR_LEAVEHOUSE_PickerBody"};

            Template().Keys.Where(k => k.StartsWith("CR_LEAVEHOUSE_") && !other.Contains(k)).Should().BeEquivalentTo(viewOwn);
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
