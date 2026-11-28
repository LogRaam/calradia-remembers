// Code written by Gabriel Mailhot, 28/11/2026.
// The greetings, translatable. A Russian player (dds.txt, 28/11/2026, 2.8.21): characters greeted him in English in a
// Russian game, because the greeting lines were fixed English with no translation id. Gabriel (28/11/2026): "mets les
// correctifs dds.txt dans la 2.9.0". Each line now carries an id from its English text (GreetingLines.Id), and the
// English template translators copy is generated here from GreetingLines.All, so it cannot fall behind the pools.
//
// If these fail: two lines share an id and a translator can render only one of them, a greeting is missing from the
// template and stays English in every language, a translator's copy loads nothing, or the shipped template no longer
// matches the pools (regenerate with Tools/Update-Maps.ps1 and commit it with the change).

#region

using System.Linq;
using System.Text;
using CalradiaRemembers.Logic;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class GreetingStringsTests
   {
      /// <summary>Where the English template ships, relative to the mod repository.</summary>
      public const string TemplatePath = "CalradiaRemembers/ModuleData/Languages/EN/std_CalradiaRemembers_greetings.xml";

      // STAKE (dds.txt): a translator writes one text per id; two greetings under one id would show one of them twice
      // and never the other.
      [Test]
      public void GIVEN_every_greeting_WHEN_given_its_id_THEN_no_two_lines_share_one()
      {
         var clashes = GreetingLines.All().GroupBy(GreetingLines.Id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();

         clashes.Should().BeEmpty();
      }

      // STAKE (dds.txt): the line the game shows must open on its id, or the language file never reaches it.
      [Test]
      public void GIVEN_a_greeting_WHEN_tagged_for_the_game_THEN_it_opens_on_its_id_and_keeps_its_english()
      {
         string tagged = GreetingLines.Tagged(GreetingLines.ColdDefault);

         tagged.Should().StartWith("{=CR_GREET_").And.EndWith("}" + GreetingLines.ColdDefault);
      }

      // STAKE: a cold greeting keeps the harsh register: a merciless lord never opens on the calm lines a friend would use.
      [Test]
      public void GIVEN_a_calculating_merciless_lord_WHEN_his_cold_trait_lines_are_read_THEN_only_the_harsh_ones_come()
      {
         var t = new GreetingTraits {Calculating = 1, Mercy = -1};

         GreetingLines.ForTraits(GreetingMood.Cold, t).Should().HaveCount(4).And.Contain("Whatever you want, it will cost you. Speak.");
         GreetingLines.ForTraits(GreetingMood.Warm, t).Should().Contain("Let us be efficient about this. What is it you want?");
         GreetingLines.ForTraits(GreetingMood.Cold, null).Should().BeEmpty();
      }

      // STAKE: the project writes no em dash, and a template line holding one would be copied into every translation.
      [Test]
      public void GIVEN_every_greeting_WHEN_read_THEN_none_holds_an_em_dash()
      {
         GreetingLines.All().Where(l => l.Contains('\u2014')).Should().BeEmpty();
      }

      // STAKE (dds.txt): a greeting left out of the template stays English in every translation, silently.
      [Test]
      public void GIVEN_the_greeting_pools_as_they_stand_WHEN_the_english_template_is_regenerated_THEN_it_matches_the_shipped_one()
         => ApprovedMap.Verify(TemplatePath, Template());

      // STAKE (sekiz5, 06/11/2026): a translator's copy loads nothing unless <base> is the node right after the declaration.
      [Test]
      public void GIVEN_the_english_template_WHEN_read_as_the_game_reads_it_THEN_its_second_node_holds_every_greeting()
      {
         var doc = new System.Xml.XmlDocument();
         doc.LoadXml(Template());

         doc.ChildNodes[1].Name.Should().Be("base");
         doc.ChildNodes[1].ChildNodes.Cast<System.Xml.XmlNode>().Single(n => n.Name == "strings").ChildNodes
            .Cast<System.Xml.XmlNode>().Count(n => n.Name == "string").Should().Be(GreetingLines.All().Count);
      }

      #region private

      private static string Template()
      {
         var sb = new StringBuilder();
         sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
         sb.Append("<base xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" type=\"string\">\n");
         sb.Append("  <!-- GENERATED from CalradiaRemembers.Logic/GreetingLines.cs by GreetingStringsTests: do not edit by hand. -->\n");
         sb.Append("  <!-- The greetings characters open a conversation with. To translate: see ../README.txt. Keep every id. -->\n");
         sb.Append("  <tags>\n    <tag language=\"English\" />\n  </tags>\n  <strings>\n");
         foreach (string line in GreetingLines.All())
            sb.Append($"    <string id=\"{GreetingLines.Id(line)}\" text=\"{Escape(line)}\" />\n");
         sb.Append("  </strings>\n</base>\n");

         return sb.ToString();
      }

      private static string Escape(string text)
         => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

      #endregion
   }
}
