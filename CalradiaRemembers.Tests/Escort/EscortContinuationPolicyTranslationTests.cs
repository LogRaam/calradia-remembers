// Code written by Gabriel Mailhot, 04/12/2026.
// How an escort or a joint army ends is shown by key (EscortTextView, engine side) while EscortContinuationPolicy.Describe and
// JointAttackPolicy.DescribeEnd (Logic) stay its English specification, pinned by their own tests. AdaletNamluda55 (Discord,
// 04/12/2026, Turkish, v2.9.1) met English after translating every file: these sentences were composed by a Logic formatter,
// out of reach of the game's translation. This checks the two copies of the English cannot drift: each key's English, as the
// template ships it and filled with the same name, must be the sentence the Logic formatter writes; and every key of the view
// is checked here, so a new one cannot slip in unguarded. If it fails, a translator translates a sentence the game no longer
// means, or an English player reads a different notice than the specification says.

#region

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using CalradiaRemembers.Logic.Escort;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Escort
{
    [TestFixture]
    public sealed class EscortContinuationPolicyTranslationTests
    {
        private const string Lord = "Lord Aldric";

        private static Dictionary<string, string> _template;

        // STAKE: each way an escort ends is told to the player in the sentence the specification writes.
        [TestCase(EscortEndReason.SummonedByLiege, "CR_ESCORT_EndSummoned")]
        [TestCase(EscortEndReason.WarWithPlayer, "CR_ESCORT_EndWar")]
        [TestCase(EscortEndReason.LordCaptured, "CR_ESCORT_EndCaptured")]
        [TestCase(EscortEndReason.LordDead, "CR_ESCORT_EndDead")]
        [TestCase(EscortEndReason.TermExpired, "CR_ESCORT_EndTerm")]
        public void GIVEN_an_escort_ending_key_WHEN_filled_THEN_it_is_the_sentence_the_policy_writes(EscortEndReason reason, string id)
            => Filled(id, ("WHO", Lord)).Should().Be(EscortContinuationPolicy.Describe(reason, Lord));

        // STAKE: the lord's name falls back to the same words when the game has none, in both copies.
        [Test]
        public void GIVEN_no_lord_name_WHEN_an_escort_ends_THEN_the_fallback_is_the_one_the_policy_writes()
            => Filled("CR_ESCORT_EndDead", ("WHO", Filled("CR_ESCORT_YourEscort"))).Should().Be(EscortContinuationPolicy.Describe(EscortEndReason.LordDead, null));

        // STAKE: each way a joint army ends is told in the sentence the specification writes.
        [TestCase(JointAttackEnd.TargetDone, "CR_ESCORT_JointDone")]
        [TestCase(JointAttackEnd.Peace, "CR_ESCORT_JointPeace")]
        [TestCase(JointAttackEnd.ArmyGone, "CR_ESCORT_JointBrokenUp")]
        [TestCase(JointAttackEnd.SomeoneDown, "CR_ESCORT_JointBrokenUp")]
        [TestCase(JointAttackEnd.TermOver, "CR_ESCORT_JointTermOver")]
        public void GIVEN_a_joint_army_ending_key_WHEN_filled_THEN_it_is_the_sentence_the_policy_writes(JointAttackEnd end, string id)
            => Filled(id, ("WHO", Lord)).Should().Be(JointAttackPolicy.DescribeEnd(end, Lord));

        // STAKE: the ally's name falls back to the same words when the game has none, in both copies.
        [Test]
        public void GIVEN_no_ally_name_WHEN_a_joint_army_ends_THEN_the_fallback_is_the_one_the_policy_writes()
            => Filled("CR_ESCORT_JointDone", ("WHO", Filled("CR_ESCORT_YourAlly"))).Should().Be(JointAttackPolicy.DescribeEnd(JointAttackEnd.TargetDone, null));

        // STAKE: a key added to the view later must be guarded too, or the copies drift silently from that day.
        [Test]
        public void GIVEN_every_escort_view_key_in_the_template_WHEN_listed_THEN_each_is_checked_here()
        {
            var checkedHere = new HashSet<string> {
                "CR_ESCORT_YourEscort", "CR_ESCORT_YourAlly", "CR_ESCORT_EndSummoned", "CR_ESCORT_EndWar", "CR_ESCORT_EndCaptured",
                "CR_ESCORT_EndDead", "CR_ESCORT_EndTerm", "CR_ESCORT_JointDone", "CR_ESCORT_JointPeace", "CR_ESCORT_JointBrokenUp",
                "CR_ESCORT_JointTermOver"
            };
            var viewOwn = Template().Keys.Where(k => k.StartsWith("CR_ESCORT_End") || k.StartsWith("CR_ESCORT_Joint") || k.StartsWith("CR_ESCORT_Your"));

            viewOwn.Should().BeEquivalentTo(checkedHere);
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
