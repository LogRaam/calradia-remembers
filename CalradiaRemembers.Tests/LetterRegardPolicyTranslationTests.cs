// Code written by Gabriel Mailhot, 04/12/2026.
// The notices a letter raises is shown by key (LetterNoticeView, engine side) while LetterRegardPolicy.Notice and LetterWaitNotice.Opening (Logic) stays its English specification, pinned by its own tests.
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
using CalradiaRemembers.Logic.Letters;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class LetterRegardPolicyTranslationTests
    {
        private static Dictionary<string, string> _template;

        private const string Reader = "Lord Aldric";

        // STAKE: a warmer regard is announced in the sentence the specification writes, its signed figure included.
        [Test]
        public void GIVEN_the_warmer_key_WHEN_filled_THEN_it_is_the_notice_the_policy_writes()
            => Filled("CR_LETTER_RegardWarmer", ("READER", Reader), ("SHIFT", "+1")).Should().Be(LetterRegardPolicy.Notice(Reader, 1));

        // STAKE: a cooler regard is announced in the sentence the specification writes, its signed figure included.
        [Test]
        public void GIVEN_the_cooler_key_WHEN_filled_THEN_it_is_the_notice_the_policy_writes()
            => Filled("CR_LETTER_RegardCooler", ("READER", Reader), ("SHIFT", "-1")).Should().Be(LetterRegardPolicy.Notice(Reader, -1));

        // STAKE: the wait banner when a letter is still being written is the sentence the specification writes.
        [Test]
        public void GIVEN_the_opening_key_WHEN_filled_THEN_it_is_the_banner_the_wait_notice_writes()
            => Filled("CR_LETTER_OpeningUnwritten", ("SENDER", Reader)).Should().Be(LetterWaitNotice.Opening(Reader));

        // STAKE: the reminder repeated while a letter is still being written is the sentence the specification writes, seconds included.
        [Test]
        public void GIVEN_the_wait_reminder_key_WHEN_filled_THEN_it_is_the_reminder_the_wait_notice_writes()
            => Filled("CR_LETTER_WaitReminder", ("SENDER", Reader), ("SECONDS", "30")).Should().Be(LetterWaitNotice.Reminder(Reader, 30.9));

        // STAKE: a key added to these notices later must be guarded too, or the copies drift silently from that day. This view
        // shares the CR_LETTER_ prefix with other surfaces, so its own ids are named, not the prefix.
        [Test]
        public void GIVEN_every_letter_notice_key_in_the_template_WHEN_listed_THEN_each_is_checked_here()
        {
            string[] viewOwn = {"CR_LETTER_RegardWarmer", "CR_LETTER_RegardCooler", "CR_LETTER_OpeningUnwritten", "CR_LETTER_WaitReminder"};

            Template().Keys.Where(k => k.StartsWith("CR_LETTER_Regard") || k.StartsWith("CR_LETTER_Opening") || k.StartsWith("CR_LETTER_WaitReminder")).Should().BeEquivalentTo(viewOwn);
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
