// Code written by Gabriel Mailhot, 02/12/2026.
// The written tales, translatable. A tale is a JSON file its author writes in English, so its words carry no translation
// id of their own: the id comes from the tale's structure (TaleTextIds), and the English template translators copy is
// generated here from the tales CR ships. A modder's tale gets its ids from its own tale id, and ships its own std_ file.
// Only what the player reads is here (the title, the journal lines, the scene's own words, the offer popup); the text
// the model is given (canvas, facts, knowers, memory, consequences) stays English.
//
// If these fail: two lines share an id and a translator can render only one of them, a line the player reads is missing
// from the template and stays English in every language, a line the game shows asks for an id the template does not
// carry, a translator's copy loads nothing, or a shipped tale was edited without regenerating the template
// (Tools/Update-Maps.ps1; a tale reworded keeps its id, so a translation then describes the old wording).

#region

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CalradiaRemembers.Logic.AuthoredQuests;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class TaleStringsTests
   {
      /// <summary>Where the English template ships, relative to the mod repository.</summary>
      public const string TemplatePath = "CalradiaRemembers/ModuleData/Languages/EN/std_CalradiaRemembers_tales.xml";

      private static readonly Regex IdShape = new(@"^CR_[A-Z][A-Z0-9]*_[A-Za-z0-9_]+$");

      // STAKE: a translator writes one text per id; two lines under one id would show one of them twice and never the other.
      [Test]
      public void GIVEN_every_shipped_tale_WHEN_its_lines_are_given_ids_THEN_no_two_lines_share_one()
         => Lines().GroupBy(l => l.Id).Where(g => g.Count() > 1).Select(g => g.Key).Should().BeEmpty();

      // STAKE: the game's text tag takes only this shape of id; any other is shown raw, tag and all.
      [Test]
      public void GIVEN_every_shipped_tale_WHEN_its_lines_are_given_ids_THEN_each_has_the_shape_the_game_reads()
         => Lines().Select(l => l.Id).Where(id => !IdShape.IsMatch(id)).Should().BeEmpty();

      // STAKE: an id is built from the tale's id and the key of the stage, choice or ending, never from its place in the file:
      // an author who inserts a stage must not move every translation after it onto the wrong line.
      [Test]
      public void GIVEN_a_tale_and_its_keys_WHEN_ids_are_derived_THEN_they_name_the_tale_and_the_key()
      {
         TaleTextIds.Title("cr_the_drowned_bridge").Should().Be("CR_TALE_the_drowned_bridge_Title");
         TaleTextIds.StageJournal("cr_the_drowned_bridge", "the_request").Should().Be("CR_TALE_the_drowned_bridge_Stage_the_request_Journal");
         TaleTextIds.ChoiceLabel("cr_the_drowned_bridge", "before_the_lord", new AuthoredChoice {Id = "the_truth"})
                    .Should().Be("CR_TALE_the_drowned_bridge_Stage_before_the_lord_Choice_the_truth_Label");
         TaleTextIds.EndingJournal("cr_the_drowned_bridge", "justice").Should().Be("CR_TALE_the_drowned_bridge_Ending_justice_Journal");
         TaleTextIds.RewardJournal("cr_the_drowned_bridge").Should().Be("CR_TALE_the_drowned_bridge_Reward_Journal");
         TaleTextIds.Title("MyMod_the-tale 2").Should().Be("CR_TALE_MyMod_the_tale_2_Title");
      }

      // STAKE: the line the game shows asks for the id the template carries; both come from the one derivation.
      [Test]
      public void GIVEN_a_run_in_a_stage_with_a_choice_WHEN_its_journal_is_read_THEN_every_line_asks_for_an_id_the_template_carries()
      {
         AuthoredQuest q = Tales().Single(t => t.Id == "cr_the_drowned_bridge");
         HashSet<string> carried = TaleTextIds.Lines(q).Select(l => l.Id).ToHashSet();
         var run = AuthoredQuestEngine.Start(q, new Dictionary<string, string>(), new Dictionary<string, string>(), 1);
         run.StageId = "before_the_lord";
         run.Flags.Add("ledger");

         var entries = AuthoredQuestEngine.JournalEntries(run, q);

         entries.Should().HaveCountGreaterThan(1);
         entries.Select(e => e.Id).Where(id => !carried.Contains(id)).Should().BeEmpty();
         entries.Select(e => e.English).Should().Equal(AuthoredQuestEngine.JournalLines(run, q));
      }

      // STAKE: a line the player reads that the template leaves out stays English in every translation, silently. The
      // fields are named here by the JSON's own keys, so a new place a journal line can be written is caught too.
      [Test]
      public void GIVEN_every_shipped_tale_WHEN_the_text_it_shows_is_collected_from_the_file_THEN_the_template_carries_it()
      {
         HashSet<string> carried = Lines().Select(l => l.English).ToHashSet();
         var missing = new List<string>();
         foreach (string file in TaleFiles())
            foreach (JToken t in JToken.Parse(File.ReadAllText(file)).SelectTokens("$..*").Where(IsShown))
               if (!carried.Contains(t.Value<string>()!)) missing.Add($"{Path.GetFileName(file)} {t.Path}");

         missing.Should().BeEmpty();
      }

      // STAKE: the project writes no em dash, and a template line holding one would be copied into every translation.
      [Test]
      public void GIVEN_every_shipped_tale_WHEN_read_THEN_no_line_the_player_reads_holds_an_em_dash()
         => Lines().Where(l => l.English.Contains('\u2014')).Select(l => l.Id).Should().BeEmpty();

      // STAKE: the English template ships with the mod and is what translators copy; the tales cannot move without it.
      [Test]
      public void GIVEN_the_shipped_tales_as_they_stand_WHEN_the_english_template_is_regenerated_THEN_it_matches_the_shipped_one()
         => ApprovedMap.Verify(TemplatePath, Template());

      // STAKE (sekiz5, 06/11/2026): a translator's copy loads nothing unless <base> is the node right after the declaration.
      [Test]
      public void GIVEN_the_english_template_WHEN_read_as_the_game_reads_it_THEN_its_second_node_holds_every_line()
      {
         var doc = new System.Xml.XmlDocument();
         doc.LoadXml(Template());

         doc.ChildNodes[1].Name.Should().Be("base");
         doc.ChildNodes[1].ChildNodes.Cast<System.Xml.XmlNode>().Single(n => n.Name == "strings").ChildNodes
            .Cast<System.Xml.XmlNode>().Count(n => n.Name == "string").Should().Be(Lines().Count);
      }

      // STAKE: the game reads only the language files language_data.xml lists; a template not listed translates nothing.
      [Test]
      public void GIVEN_the_language_list_WHEN_read_THEN_it_names_the_tales_template()
      {
         string list = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "ModuleData", "Languages", "EN", "language_data.xml"));

         list.Should().Contain("EN/std_CalradiaRemembers_tales.xml");
      }

      #region private

      /// <summary>The text keys the game shows the player (the tale's JSON key), outside the model-facing ones.</summary>
      private static bool IsShown(JToken t)
      {
         if (t is not JValue {Type: JTokenType.String} v || string.IsNullOrWhiteSpace(v.Value<string>())) return false;
         if (t.Parent is not JProperty p) return false;

         string path = t.Path;
         return p.Name switch {
            "journal" or "label" or "closing" or "invitation" or "accept" or "decline" => true,
            "title" => true,
            "text" => Regex.IsMatch(path, @"findings\[\d+\]\.text$"),
            "name" => Regex.IsMatch(path, @"spawn\.name$"),
            _ => false
         };
      }

      /// <summary>The tale files the release ships: one folder per tale under ModuleData/Quests, except the held-back one (Tools/Release/makezip.py).</summary>
      private static List<string> TaleFiles()
      {
         string dir = Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "ModuleData", "Quests");

         return Directory.GetDirectories(dir).Where(d => Path.GetFileName(d) != "the_kings_hall").OrderBy(d => d, System.StringComparer.Ordinal)
                         .SelectMany(d => Directory.GetFiles(d, "*.json").OrderBy(f => f, System.StringComparer.Ordinal)).ToList();
      }

      private static List<AuthoredQuest> Tales()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"source tree not reachable: {SourceTree.MissingAnchor}");

         AuthoredQuestLoadResult r = AuthoredQuestLoader.ParseAll(TaleFiles().Select(f => (f, File.ReadAllText(f))));
         r.Problems.Should().BeEmpty();

         return r.Quests;
      }

      private static List<TaleLine> Lines() => Tales().SelectMany(TaleTextIds.Lines).ToList();

      private static string Template()
      {
         var sb = new StringBuilder();
         sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
         sb.Append("<base xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" type=\"string\">\n");
         sb.Append("  <!-- GENERATED from ModuleData/Quests/*/*.json by TaleStringsTests: do not edit by hand. -->\n");
         sb.Append("  <!-- The title, journal lines and popups of the written tales. To translate: see ../README.txt. Keep every id. -->\n");
         sb.Append("  <!-- A tale reworded keeps its id: a translation then describes the old wording, so re-read it. Keep every {role}. -->\n");
         sb.Append("  <tags>\n    <tag language=\"English\" />\n  </tags>\n  <strings>\n");
         foreach (TaleLine line in Lines())
            sb.Append($"    <string id=\"{line.Id}\" text=\"{Escape(line.English)}\" />\n");
         sb.Append("  </strings>\n</base>\n");

         return sb.ToString();
      }

      private static string Escape(string text)
         => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("\n", "&#10;");

      #endregion
   }
}
