// Code written by Gabriel Mailhot, 12/12/2026.
// What prompt-rules.md reads, checked on planted examples, one per shape its header claims. The map feeds a ratchet
// (RatchetTests: rules of the character's prompt that no golden renders), so a shape it silently misses would be a rule
// the ratchet never counts. Gabriel's maps skill: "for each source the header claims, plant one example and check it
// appears". If these break, the map and its ratchet go blind to a kind of prompt rule without any test turning red.

#region

using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class PromptRulesMapTests
   {
      private const string Builder = @"
namespace NpcMemoryService.Core.Prompts
{
   public partial class PromptBuilder
   {
      private static void AppendPlanted(System.Text.StringBuilder sb, bool on, int n)
      {
         // Tester (Nexus, 01/01/2026): the planted report.
         sb.AppendLine(""PLANTED HEADING ONE: a rule with its reason above."");
         sb.AppendLine($""PLANTED INTERPOLATED HEADING, {n} times"");
         sb.AppendLine(""A plain sentence, never a rule."");
         sb.AppendLine(""I AM short"");
         // froggy (2/11/2026, 2.8.1): a guarded rule.
         if (on)
         {
            sb.AppendLine(""GUARDED RULE HERE: only when on."");
         }
         // the rule was told (Gabriel 12/12/2026) to stay.
         sb.AppendLine(""UNCITED RULE HERE: a word before a dated parenthesis is not a reporter."");
      }
   }
}";

      private const string Bench = @"
namespace NpcMemoryService.Core.Actions
{
   public static class SomeBenchReport
   {
      public static void Write(System.Text.StringBuilder sb) => sb.AppendLine(""BENCH REPORT HEADING: for a person, not a model."");
   }
}";

      private static List<PromptRulesMap.PromptRule> Rules()
         => PromptRulesMap.RulesOf(
            new[] {new SourceFile(Layer.Sdk, "Prompts/PromptBuilder.cs", Builder), new SourceFile(Layer.Sdk, "Actions/SomeBenchReport.cs", Bench)},
            new Dictionary<string, string> {["planted_golden"] = "... PLANTED HEADING ONE: a rule ..."});

      // STAKE: a plain literal heading is the common case; missing it blinds the map to most of the prompt.
      [Test]
      public void GIVEN_a_literal_heading_WHEN_read_THEN_it_is_a_rule_with_its_reporter_and_the_golden_that_renders_it()
      {
         PromptRulesMap.PromptRule rule = Rules().Single(r => r.Heading == "PLANTED HEADING ONE");

         rule.Method.Should().Be("PromptBuilder.AppendPlanted");
         rule.Cited.Should().Be("Tester");
         rule.Goldens.Should().Equal("planted_golden");
         rule.InTheCharacterPrompt.Should().BeTrue();
      }

      // STAKE: headings built with $"..." are frequent in the prompt (names, numbers); they would never be counted.
      [Test]
      public void GIVEN_an_interpolated_heading_WHEN_read_THEN_it_is_read_up_to_its_first_hole()
      {
         Rules().Should().Contain(r => r.Heading == "PLANTED INTERPOLATED HEADING" && r.Goldens.Count == 0);
      }

      // STAKE: the reason for a guarded rule sits above its if; without it the Cited column misses most reports.
      [Test]
      public void GIVEN_a_rule_guarded_by_an_if_WHEN_read_THEN_the_reporter_above_the_if_is_cited()
      {
         Rules().Single(r => r.Heading == "GUARDED RULE HERE").Cited.Should().Be("froggy");
      }

      // STAKE: on its first run the map named "told", "named" and "runtime" as reporters.
      [Test]
      public void GIVEN_a_word_before_an_undated_or_unsourced_parenthesis_WHEN_read_THEN_no_reporter_is_cited()
      {
         Rules().Single(r => r.Heading == "UNCITED RULE HERE").Cited.Should().BeEmpty();
      }

      // STAKE: a sentence or a two-letter capital ("I AM") counted as a rule floods the map and the ratchet with noise.
      [Test]
      public void GIVEN_plain_sentences_and_short_capitals_WHEN_read_THEN_they_are_not_rules()
      {
         Rules().Select(r => r.Heading).Should().NotContain(h => h.StartsWith("A plain", StringComparison.Ordinal) || h.StartsWith("I AM", StringComparison.Ordinal));
      }

      // STAKE: a bench's report is not a prompt; counting it would hold the ratchet to text no model reads.
      [Test]
      public void GIVEN_a_bench_report_WHEN_read_THEN_its_headings_are_left_out()
      {
         Rules().Should().NotContain(r => r.Heading == "BENCH REPORT HEADING");
      }
   }
}
