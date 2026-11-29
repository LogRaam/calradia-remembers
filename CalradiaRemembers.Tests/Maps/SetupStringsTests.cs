// Code written by Gabriel Mailhot, 29/11/2026.
// The setup guides' text, translatable, and what they say kept true. AdaletNamluda55 plays in Turkish (Discord,
// 29/11/2026: the MCM page read "Calradia Hatırlıyor"), so a guide for new players must be translatable like the menu it
// sits in. The English template translators copy is generated here from SetupText.All, so it cannot fall behind the
// guide. The guide also names menu fields and quotes measured costs: both are checked against their sources
// (CrSettings.cs and the cost table of docs/discord/getting-started.md), so the guide cannot say what the menu or the
// measurements no longer say.
//
// If these fail: two lines share an id, a line is missing from the template and stays English, the shipped template no
// longer matches the guide (regenerate with Tools/Update-Maps.ps1), the summary names a field by a label the menu no
// longer uses, or a model is offered at a price the table no longer holds.

#region

using System.IO;
using System.Linq;
using System.Text;
using CalradiaRemembers.Logic.Setup;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class SetupStringsTests
   {
      /// <summary>Where the English template ships, relative to the mod repository.</summary>
      public const string TemplatePath = "CalradiaRemembers/ModuleData/Languages/EN/std_CalradiaRemembers_setup.xml";

      // STAKE: a translator writes one text per id; two lines under one id would show one of them twice and never the other.
      [Test]
      public void GIVEN_every_guide_line_WHEN_given_its_id_THEN_no_two_lines_share_one()
         => SetupText.All().GroupBy(l => l.Id).Where(g => g.Count() > 1).Select(g => g.Key).Should().BeEmpty();

      // STAKE: the project writes no em dash, and a template line holding one would be copied into every translation.
      [Test]
      public void GIVEN_every_guide_line_WHEN_read_THEN_none_holds_an_em_dash()
         => SetupText.All().Where(l => l.English.Contains('\u2014')).Select(l => l.Id).Should().BeEmpty();

      // STAKE: a line left out of the template stays English in every translation, silently.
      [Test]
      public void GIVEN_the_guide_as_it_stands_WHEN_the_english_template_is_regenerated_THEN_it_matches_the_shipped_one()
         => ApprovedMap.Verify(TemplatePath, Template());

      // STAKE (sekiz5, 06/11/2026): a translator's copy loads nothing unless <base> is the node right after the declaration.
      [Test]
      public void GIVEN_the_english_template_WHEN_read_as_the_game_reads_it_THEN_its_second_node_holds_every_line()
      {
         var doc = new System.Xml.XmlDocument();
         doc.LoadXml(Template());

         doc.ChildNodes[1].Name.Should().Be("base");
         doc.ChildNodes[1].ChildNodes.Cast<System.Xml.XmlNode>().Single(n => n.Name == "strings").ChildNodes
            .Cast<System.Xml.XmlNode>().Count(n => n.Name == "string").Should().Be(SetupText.All().Count);
      }

      // STAKE: the game reads only the language files language_data.xml lists; a template not listed translates nothing.
      [Test]
      public void GIVEN_the_language_list_WHEN_read_THEN_it_names_the_guide_template()
      {
         string list = Read("CalradiaRemembers/ModuleData/Languages/EN/language_data.xml");

         list.Should().Contain("EN/std_CalradiaRemembers_setup.xml");
      }

      // STAKE: the summary names each field as the menu does, by the menu's own id; a label the menu dropped would point nowhere.
      [Test]
      public void GIVEN_every_field_the_guide_writes_WHEN_its_label_is_looked_for_in_the_settings_THEN_the_menu_carries_it()
      {
         string settings = Read("CalradiaRemembers/Foundation/CrSettings.cs");

         SetupFields.All.Where(f => !settings.Contains("\"" + f.Label.Tagged + "\"")).Select(f => f.Label.Tagged).Should().BeEmpty();
         SetupFields.All.Select(f => f.Field).Should().BeEquivalentTo(System.Enum.GetValues(typeof(SetupField)).Cast<SetupField>());
      }

      // STAKE: the guide quotes the measured cost and wait of each model; they must be the figures the cost table publishes.
      [Test]
      public void GIVEN_the_models_the_guide_offers_WHEN_compared_with_the_published_cost_table_THEN_each_row_holds_the_same_cost_and_wait()
      {
         string[] table = Read("docs/discord/getting-started.md").Split('\n');

         SetupModelCatalog.Prose.Where(m => !table.Any(line => line.StartsWith(m.Name + " ") && line.Contains(m.Cost + " " + m.Seconds + " s")))
                          .Select(m => m.Name).Should().BeEmpty();
      }

      #region private

      private static string Read(string repoRelative)
      {
         if (!SourceTree.IsReachable) Assert.Ignore("The source tree is not reachable from here.");

         return File.ReadAllText(Path.Combine(SourceTree.ModRepo!, repoRelative.Replace('/', Path.DirectorySeparatorChar)));
      }

      private static string Template()
      {
         var sb = new StringBuilder();
         sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
         sb.Append("<base xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" type=\"string\">\n");
         sb.Append("  <!-- GENERATED from CalradiaRemembers.Logic/Setup/SetupText.cs by SetupStringsTests: do not edit by hand. -->\n");
         sb.Append("  <!-- The Connection setup and Chat setup guides (MCM, Mode & Models). To translate: see ../README.txt. Keep every id and every {NAME}. -->\n");
         sb.Append("  <tags>\n    <tag language=\"English\" />\n  </tags>\n  <strings>\n");
         foreach (SetupLine line in SetupText.All())
            sb.Append($"    <string id=\"{line.Id}\" text=\"{Escape(line.English)}\" />\n");
         sb.Append("  </strings>\n</base>\n");

         return sb.ToString();
      }

      private static string Escape(string text)
         => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("\n", "&#xA;");

      #endregion
   }
}
