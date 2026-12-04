// Code written by Gabriel Mailhot, 02/12/2026.
// Every text the mod shows, translatable. Gabriel (02/12/2026): "j'ai besoin de tout mettre le texte qui est dans CR disponible
// comme ressources pouvant etre traduites. Un moddeur veut faire la traduction du mod en Turc. D'autres voudront traduire dans
// d'autres langages." Until then only the options page, the greetings and the setup guides were; AdaletNamluda55 played a
// Turkish build someone had made by decompiling the DLL and rewriting its strings, and support could no longer read its log.
//
// The text is written as the game's own tag, "{=CR_SURFACE_Name}English {NAME}" (CrText.T), and the English template
// translators copy is generated here from those literals, so it cannot fall behind the code. A ratchet counts the text a
// display call still receives in raw English, and the prefab Text attributes written in place (Gauntlet shows those as
// written), and lets that count only go down.
//
// If these fail: two places give one id two different texts, a tag cannot be translated as written (inside $"", joined
// to another piece, malformed, or in a prefab), the shipped template no longer matches the code (regenerate with
// Tools/Update-Maps.ps1 and commit it with the change), or new raw English reached the screen (tag it with CrText.T).

#region

using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class TranslatableTextTests
   {
      /// <summary>
      ///   Raw English handed to the screen on 02/12/2026, the day the count started (display calls and prefab literals; see
      ///   untranslated-text.md for what it cannot see). A baseline of the work left, not a standard: lower it as surfaces
      ///   are tagged, never raise it. 570 on 02/12/2026; 459 after batch A; 279 after batch B; 227 after batch C (the generator now also reads AudienceInquiry.Show, which added 4); 204 after batch D; 230 after batch E, which also started reading [DataSourceProperty] strings (count rose from 204 to 291 before conversion); 229 after batch E3 (a batch E4 conversion of Logic-built English leaves the count as it is); 80 after batch G1 (the C# of the chat and council windows); 21 after batch G2 (the chat and council prefab labels bound to view model properties, which took 66 off, while the generator now follows a const or static readonly string passed straight to a display call, which found 7 dialogue lines it could not see before); 14 once those 7 dialogue options were tagged (the open-chat line is now compared with what the game showed); 14 before batch H; the generator now also counts the words of an ActionOutcome (Refused, RefusedUnknownVerb, new ActionOutcome) that no .Showing(...) follows, which raised it to 54 before conversion, and 27 after the outcomes were given a shown copy (the 13 left: nine lines holding an em dash that the commit hook refuses to see touched, and four fragments handed to a Logic diplomacy formatter that builds the message). 14 after batch I: the nine em-dash outcomes got a comma or colon in their recorded English (the model reads the same sentence) and a shown copy, and the four diplomacy fragments are rendered by DiplomacyOutcome.ShownNotHappenedLine; what is left is the diagnostics (ModLog), the portrait and barter spikes, the company fight tale spike, the setup wizard's REASON and the unknown-father name. 145 on 04/12/2026, NOT NEW: AdaletNamluda55 (Discord, Turkish, v2.9.1) met a task offer
      ///   in English after translating every file, and the count had never shown it. The generator now also reads a Logic formatter handed
      ///   straight to a display call (QuestOfferText, QuestRefusalText, EscortContinuationPolicy...), text handed to a parameter typed
      ///   Action<string...> (QuestService's notify, CouncilLift's report: 76 council settlement lines alone) and the journal closings;
      ///   the quest offer itself was converted first (3703ac8). 131 texts were on screen in English all along; the work to convert them
      ///   starts from here.
      ///   61 after batch J1+J3 (the council settlement lines and the journal closings): 84 converted.
      ///   15 after batch J2 (the Logic formatters: escort, errands, grudge banner, letters, leave-house, quest refusals, relief)
      /// </summary>
      private const int RawTextsOn2December = 15;

      // STAKE: a translator writes one text per id; one id carrying two English texts would show one of them in both places.
      [Test]
      public void GIVEN_every_tagged_text_WHEN_grouped_by_id_THEN_one_id_carries_one_text()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         List<string> clashes = TranslatableTextMap.Tagged(SourceTree.Production)
                                                   .GroupBy(t => t.Id).Where(g => g.Select(t => t.English).Distinct().Count() > 1)
                                                   .Select(g => $"{g.Key} ({string.Join(", ", g.Select(t => t.Where).Distinct())})").ToList();

         clashes.Should().BeEmpty("each id must carry one text: " + string.Join("; ", clashes));
      }

      // STAKE: a tag the game cannot look up shows its English forever in every language, silently: inside $"" the id
      // holds the values, a joined piece is never seen by the translator, and Gauntlet prints a prefab tag as written.
      [Test]
      public void GIVEN_every_tagged_text_WHEN_read_as_the_game_reads_it_THEN_each_can_be_translated()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         List<string> problems = TranslatableTextMap.Violations(SourceTree.Production).Select(v => $"{v.Where}: {v.Problem}").ToList();

         problems.Should().BeEmpty(string.Join("\n", problems));
      }

      // STAKE: a {NAME} the English holds but the call never passes vanishes from the line in every language, English
      // included (the game fills an unknown variable with nothing; batch F saw a tale's {role} disappear), and a name passed
      // but never written is a piece the author meant to show. About 1,480 texts were tagged in a few days: this is the
      // check that each one still shows its names, numbers and places.
      [Test]
      public void GIVEN_every_tagged_text_WHEN_its_variables_are_compared_with_what_the_call_passes_THEN_none_is_missing_or_left_over()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         List<string> problems = TranslatableTextMap.VariableMismatches(SourceTree.Production).Select(v => $"{v.Where}: {v.Problem}").ToList();

         problems.Should().BeEmpty(string.Join("\n", problems));
      }

      // STAKE: the variable check reads only what it was built to read; a planted mismatch of each kind must be named, and a
      // matching call, or one passing its variables another way, must not.
      [TestCase("CrText.T(\"{=CR_NOTE_A}{NAME} joins {PLACE}.\", (\"NAME\", n))", 1)]
      [TestCase("CrText.T(\"{=CR_NOTE_B}{NAME} joins.\", (\"NAME\", n), (\"PLACE\", p))", 1)]
      [TestCase("CrText.T(\"{=CR_NOTE_C}{name} joins.\", (\"NAME\", n))", 0)]
      [TestCase("CrText.T(\"{=CR_NOTE_D}{NAME} joins.\", vars)", 0)]
      [TestCase("CrText.T(\"{=CR_NOTE_E}Nobody joins.\")", 0)]
      [TestCase("0; var vars = new (string, object)[] {(\"NAME\", n), (\"CAPTOR\", c)}; var s2 = CrText.T(\"{=CR_NOTE_F}{NAME} joins.\", vars)", 0)]
      [TestCase("0; var vars = new (string, object)[] {(\"NAME\", n)}; var s2 = CrText.T(\"{=CR_NOTE_G}{NAME} joins {PLACE}.\", vars)", 1)]
      public void GIVEN_a_planted_call_WHEN_its_variables_are_checked_THEN_only_a_mismatch_is_named(string call, int expected)
      {
         var file = new SourceFile(Layer.Mod, "Planted/Planted.cs", "namespace Planted { class P { void F(){ var s = " + call + "; } } }");

         TranslatableTextMap.VariableMismatches(new[] {file}).Should().HaveCount(expected);
      }

      // STAKE: the project writes no em dash, and a template line holding one would be copied into every translation.
      [Test]
      public void GIVEN_every_tagged_text_WHEN_read_THEN_none_holds_an_em_dash()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         TranslatableTextMap.Tagged(SourceTree.Production).Where(t => t.English.Contains('\u2014')).Select(t => t.Id).Should().BeEmpty();
      }

      // STAKE: a text left out of the template stays English in every translation, silently.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_english_template_is_regenerated_THEN_it_matches_the_shipped_one()
         => ApprovedMap.Verify(TranslatableTextMap.TemplatePath, SourceTree.IsReachable ? TranslatableTextMap.GenerateTemplate(SourceTree.Production) : "");

      // STAKE (sekiz5, 06/11/2026): a translator's copy loads nothing unless <base> is the node right after the declaration.
      [Test]
      public void GIVEN_the_english_template_WHEN_read_as_the_game_reads_it_THEN_its_second_node_holds_every_text()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         var doc = new System.Xml.XmlDocument();
         doc.LoadXml(TranslatableTextMap.GenerateTemplate(SourceTree.Production));

         doc.ChildNodes[1].Name.Should().Be("base");
         doc.ChildNodes[1].ChildNodes.Cast<System.Xml.XmlNode>().Single(n => n.Name == "strings").ChildNodes
            .Cast<System.Xml.XmlNode>().Count(n => n.Name == "string")
            .Should().Be(TranslatableTextMap.Tagged(SourceTree.Production).Select(t => t.Id).Distinct().Count());
      }

      // STAKE: the game reads only the language files language_data.xml lists; a template not listed translates nothing.
      [Test]
      public void GIVEN_the_language_list_WHEN_read_THEN_it_names_the_text_template()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         string list = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "ModuleData", "Languages", "EN", "language_data.xml"));

         list.Should().Contain("EN/std_CalradiaRemembers_text.xml");
      }

      // STAKE: the list of raw English is what the remaining work is read from; stale, it sends the next surface to the wrong files.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_raw_english_is_regenerated_THEN_it_matches_the_committed_map()
         => ApprovedMap.Verify(TranslatableTextMap.UntranslatedPath, SourceTree.IsReachable ? TranslatableTextMap.GenerateUntranslated(SourceTree.Production) : "");

      // STAKE (Gabriel, 02/12/2026): a new message written in raw English is one more line every translator meets in English.
      [Test]
      public void GIVEN_the_text_the_mod_shows_WHEN_counted_THEN_no_more_of_it_is_raw_english_than_at_the_baseline()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         List<TranslatableTextMap.RawText> raw = TranslatableTextMap.Untranslated(SourceTree.Production);
         string committed = Path.Combine(SourceTree.ModRepo!, "docs", "maps", "untranslated-text.md");
         string listed = File.Exists(committed) ? File.ReadAllText(committed) : "";
         List<string> fresh = raw.Where(r => !listed.Contains($"`{r.Where}`: {DocText.Cell(r.Text.Length <= 140 ? r.Text : r.Text.Substring(0, 140) + "...")}"))
                                 .Select(r => $"{r.Where}: {r.Text}").ToList();

         raw.Count.Should().BeLessThanOrEqualTo(RawTextsOn2December,
            $"raw English reached the screen ({raw.Count} against a baseline of {RawTextsOn2December}). Write it as "
          + "CrText.T(\"{=CR_SURFACE_Name}English {NAME}\", (\"NAME\", value)). New since the committed map: " + string.Join("; ", fresh));

         if (raw.Count < RawTextsOn2December)
            Assert.Warn($"{RawTextsOn2December - raw.Count} raw text(s) tagged since the baseline: lower it to {raw.Count}.");
      }

      // STAKE (Gabriel, 02/12/2026): the encyclopedia shows the SDK's regard band words translated by matching their English
      // (the band is not exposed). A band reworded in the SDK, or a new one, would silently show English in every language;
      // walking every value the ledger can hold finds the one the page no longer knows.
      [Test]
      public void GIVEN_every_regard_value_WHEN_the_encyclopedia_names_its_band_THEN_the_page_has_a_translatable_text_for_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         string page = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "Encyclopedia", "EncyclopediaLogicText.cs"));
         List<string> missing = Enumerable.Range(-100, 201).Select(NpcMemoryService.Core.Prompts.RegardBands.Describe).Distinct()
                                          .Where(english => !page.Contains($"case \"{english}\": return CrText.T(\"{{=CR_ENC_Band"))
                                          .ToList();

         missing.Should().BeEmpty("these bands would show English in every language: " + string.Join(", ", missing));
      }

      // STAKE (Gabriel, 02/12/2026): the encyclopedia translates the Bearing row by StanceBearingText's keys. A phrase added to
      // the enum without a case at the edge would show English in every language.
      [Test]
      public void GIVEN_every_bearing_phrase_key_WHEN_the_encyclopedia_words_it_THEN_the_page_has_a_translatable_text_for_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         string page = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "Mapping", "BearingText.cs"));
         List<string> missing = Enum.GetNames(typeof(CalradiaRemembers.Logic.BearingPhrase))
                                    .Where(key => !page.Contains($"case BearingPhrase.{key}: return CrText.T(\"{{=CR_ENC_Bearing"))
                                    .ToList();

         missing.Should().BeEmpty("these Bearing phrases would show English in every language: " + string.Join(", ", missing));
      }

      // STAKE (Gabriel, 02/12/2026): the Heart section of the encyclopedia is translated by the keys HeartPagePolicy and
      // HeartIntimacyPolicy expose. A key value added without a case at the edge would show English in every language.
      [Test]
      public void GIVEN_every_heart_key_WHEN_the_encyclopedia_words_it_THEN_the_page_has_a_translatable_text_for_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         string page = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "Mapping", "HeartText.cs"));
         bool Has(string type, string key, string prefix) => Regex.IsMatch(page, $@"case {type}\.{key}:[^;]*?\{{=CR_ENC_{prefix}");
         var missing = new List<string>();
         missing.AddRange(Enum.GetNames(typeof(CalradiaRemembers.Logic.Romance.HeartPhrase)).Where(k => !Has("HeartPhrase", k, "Heart" + k)).Select(k => "HeartPhrase." + k));
         missing.AddRange(Enum.GetNames(typeof(CalradiaRemembers.Logic.Romance.HeartRole)).Where(k => !Has("HeartRole", k, "HeartRole" + k)).Select(k => "HeartRole." + k));
         missing.AddRange(Enum.GetNames(typeof(CalradiaRemembers.Logic.Romance.HeartTasteKind)).Where(k => !Has("HeartTasteKind", k, "HeartTastes" + k)).Select(k => "HeartTasteKind." + k));
         missing.AddRange(Enum.GetNames(typeof(CalradiaRemembers.Logic.Romance.HeartRecapEnd)).Where(k => k != "None" && !Has("HeartRecapEnd", k, "HeartRecap" + k)).Select(k => "HeartRecapEnd." + k));
         missing.AddRange(Enum.GetValues(typeof(NpcMemoryService.Core.Models.IntimateAct)).Cast<NpcMemoryService.Core.Models.IntimateAct>()
                              .Where(a => a != NpcMemoryService.Core.Models.IntimateAct.None && !Has("IntimateAct", a.ToString(), "HeartTaste" + a)).Select(a => "IntimateAct." + a));
         missing.AddRange(Enumerable.Range(2, CalradiaRemembers.Logic.Romance.HeartIntimacyPolicy.LargestCountWord - 1)
                                    .Where(n => !Regex.IsMatch(page, $@"case {n}: return CrText\.T\(""\{{=CR_ENC_HeartNumber")).Select(n => "count " + n));

         missing.Should().BeEmpty("these Heart keys would show English in every language: " + string.Join(", ", missing));
      }

      // STAKE (Gabriel, 02/12/2026): the houses list words the line of a house on the vanilla number by ClanRegardListPolicy's
      // key. A band added to the key without a case at the edge would show English in every language.
      [Test]
      public void GIVEN_every_heads_key_WHEN_the_encyclopedia_words_it_THEN_the_page_has_a_translatable_text_for_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         string page = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "Mapping", "HousesText.cs"));
         List<string> missing = Enum.GetNames(typeof(CalradiaRemembers.Logic.HeadsHow))
                                    .Where(k => Regex.Matches(page, $@"case HeadsHow\.{k}: return CrText\.T\(""\{{=CR_ENC_Heads(Named|Unnamed){k}\}}").Count != 2)
                                    .ToList();

         missing.Should().BeEmpty("these heads lines would show English in every language (each needs a named and an unnamed text): " + string.Join(", ", missing));
      }

      // The ids a key value still lacks at its edge: every value of the enum must have a `case` whose first text is tagged with
      // the id prefix, or the page shows English in every language.
      private static List<string> MissingAtTheEdge(string file, IEnumerable<string> keys, Func<string, string> casePattern)
      {
         string page = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", file.Replace('/', Path.DirectorySeparatorChar)));

         return keys.Where(k => !Regex.IsMatch(page, casePattern(k))).ToList();
      }

      // STAKE (Gabriel, 02/12/2026): the What You Know lines of a character's page are translated by the keys MattersMostPolicy,
      // NaturePolicy and GiftTastePolicy expose. A value added without a case at the edge would show English in every language.
      [Test]
      public void GIVEN_every_what_you_know_key_WHEN_the_encyclopedia_words_it_THEN_the_page_has_a_translatable_text_for_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         const string known = "Mapping/KnownText.cs";
         var missing = new List<string>();
         missing.AddRange(MissingAtTheEdge(known, Enum.GetNames(typeof(NpcMemoryService.Core.Models.MattersMost)).Where(k => k != "None"), k => $@"case MattersMost\.{k}:[^;]*?\{{=CR_ENC_MattersMost{k}").Select(k => "MattersMost." + k));
         missing.AddRange(MissingAtTheEdge(known, Enum.GetNames(typeof(NpcMemoryService.Core.Models.Fear)).Where(k => k != "None"), k => $@"case Fear\.{k}:[^;]*?\{{=CR_ENC_Fear{k}").Select(k => "Fear." + k));
         missing.AddRange(MissingAtTheEdge(known, Enum.GetNames(typeof(NpcMemoryService.Core.Models.Superstition)).Where(k => k != "None"), k => $@"case Superstition\.{k}:[^;]*?\{{=CR_ENC_Belief{k}").Select(k => "Superstition." + k));
         missing.AddRange(MissingAtTheEdge(known, Enum.GetNames(typeof(NpcMemoryService.Core.Models.GiftKind)).Where(k => k != "None" && k != "Silver"), k => $@"case GiftKind\.{k}:[^;]*?\{{=CR_ENC_GiftNoun{k}").Select(k => "GiftKind." + k));

         missing.Should().BeEmpty("these What You Know keys would show English in every language: " + string.Join(", ", missing));
      }

      // STAKE (Gabriel, 02/12/2026): the Misdeeds and Trauma lines are translated by the keys MisdeedsPagePolicy and TraumaPagePolicy
      // expose. A deed, a way of telling or a verb added without a case at the edge would show English in every language.
      [Test]
      public void GIVEN_every_misdeed_and_trauma_key_WHEN_the_encyclopedia_words_it_THEN_the_page_has_a_translatable_text_for_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         var missing = new List<string>();
         missing.AddRange(MissingAtTheEdge("Mapping/MisdeedsText.cs", Enum.GetNames(typeof(CalradiaRemembers.Logic.Trauma.MisdeedKind)), k => $@"case MisdeedKind\.{k}:[^;]*?\{{=CR_ENC_Misdeed{k}").Select(k => "MisdeedKind." + k));
         missing.AddRange(MissingAtTheEdge("Mapping/MisdeedsText.cs", Enum.GetNames(typeof(CalradiaRemembers.Logic.Trauma.MisdeedWhen)).Where(k => k != "Undated"), k => $@"case MisdeedWhen\.{k}:[^;]*?\{{=CR_ENC_MisdeedTail").Select(k => "MisdeedWhen." + k));
         missing.AddRange(MissingAtTheEdge("Mapping/TraumaText.cs", Enum.GetNames(typeof(CalradiaRemembers.Logic.Trauma.TraumaPhrase)), k => $@"case TraumaPhrase\.{k}:[^;]*?\{{=CR_ENC_Trauma{k}").Select(k => "TraumaPhrase." + k));
         missing.AddRange(MissingAtTheEdge("Mapping/TraumaText.cs", Enum.GetNames(typeof(CalradiaRemembers.Logic.Trauma.TraumaKind)), k => $@"case TraumaKind\.{k}:[^;]*?\{{=CR_ENC_TraumaVerb{k}She\}}[^;]*?\{{=CR_ENC_TraumaVerb{k}He\}}").Select(k => "TraumaKind." + k));

         missing.Should().BeEmpty("these Misdeeds and Trauma keys would show English in every language: " + string.Join(", ", missing));
      }

      // STAKE (Gabriel, 02/12/2026): the Grievances, Kindnesses and Nemesis rows are translated by the keys the narrators and the
      // dossier builder expose. A band, a hint, a count or a phrase added without a case at the edge would show English in every language.
      [Test]
      public void GIVEN_every_grievance_kindness_and_nemesis_key_WHEN_the_encyclopedia_words_it_THEN_the_page_has_a_translatable_text_for_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         const string grudge = "Mapping/GrudgeText.cs";
         var missing = new List<string>();
         missing.AddRange(MissingAtTheEdge(grudge, Enum.GetNames(typeof(CalradiaRemembers.Logic.Grudges.RigidityBand)), k => $@"case RigidityBand\.{k}:[^;]*?\{{=CR_ENC_Grudge{k}Sentence\}}[^;]*?\{{=CR_ENC_Grudge{k}Over\}}").Select(k => "RigidityBand." + k));
         missing.AddRange(MissingAtTheEdge(grudge, Enum.GetNames(typeof(CalradiaRemembers.Logic.Grudges.GrudgeResolutionKind)), k => $@"case GrudgeResolutionKind\.{k}:[^;]*?\{{=CR_ENC_GrudgeHint{k}\}}").Select(k => "GrudgeResolutionKind." + k));
         missing.AddRange(MissingAtTheEdge(grudge, Enum.GetNames(typeof(CalradiaRemembers.Logic.Appreciations.WarmthBand)), k => $@"case WarmthBand\.{k}:[^;]*?\{{=CR_ENC_Kind{k}\}}").Select(k => "WarmthBand." + k));
         missing.AddRange(MissingAtTheEdge(grudge, Enumerable.Range(2, CalradiaRemembers.Logic.Appreciations.AppreciationNarrator.ManyTimesThreshold - 1).Select(n => n.ToString()), n => $@"case {n}: return CrText\.T\(""\{{=CR_ENC_KindRepeat").Select(n => "repeated " + n));
         missing.AddRange(MissingAtTheEdge("Nemesis/NemesisText.cs", Enum.GetNames(typeof(CalradiaRemembers.Logic.Nemesis.NemesisPhrase)).Where(k => k != "History"), k => $@"case NemesisPhrase\.{k}:[^;]*?\{{=CR_ENC_Nemesis{k}\}}").Select(k => "NemesisPhrase." + k));

         missing.Should().BeEmpty("these keys would show English in every language: " + string.Join(", ", missing));
      }

      // STAKE (Gabriel, 02/12/2026): the reasons of the Friends and enemies rows that this mod builds are worded by their kinsman
      // key. A kinsman added without a word at the edge would show English in every language.
      [Test]
      public void GIVEN_every_kinsman_WHEN_a_pair_regard_reason_names_him_THEN_the_page_has_a_translatable_word_for_him()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         List<string> missing = MissingAtTheEdge("Mapping/PairRegardText.cs", Enum.GetNames(typeof(CalradiaRemembers.Logic.PairKin)), k => $@"case PairKin\.{k}: return CrText\.T\(""\{{=CR_ENC_PairKin{k}\}}");

         missing.Should().BeEmpty("these kinsmen would show English in every language: " + string.Join(", ", missing));
      }

      // STAKE: the count is only as good as the shapes it sees. Each shape the generator claims to read is planted here
      // and must be found; each thing it must ignore (ids, log lines, a callback's log) must not be.
      [TestCase("void F(){ InformationManager.DisplayMessage(new InformationMessage(\"The courier is gone.\")); }", 1)]
      [TestCase("void F(){ MBInformationManager.AddQuickInformation(new TextObject(\"You know no one here.\")); }", 1)]
      [TestCase("void F(string n){ AppendSystemMessage($\"{n} joins you.\", true); }", 1)]
      [TestCase("void F(){ string m = \"Nobody answers.\"; AppendSystemMessage(m, false); }", 1)]
      [TestCase("void F(){ new InquiryData(\"Invite Someone\", \"Bring someone in.\", true, true, \"Invite\", \"Cancel\", () => ModLog.Info(\"Pressed now\"), null); }", 4)]
      [TestCase("void F(){ starter.AddGameMenuOption(\"town\", \"cr_option\", \"Hold a council\", null, null); }", 1)]
      [TestCase("void F(){ AppendSystemMessage(CrText.T(\"{=CR_NOTE_Gone}The courier is gone.\"), false); }", 0)]
      [TestCase("void F(){ ModLog.Info(\"Not shown to the player at all.\"); }", 0)]
      [TestCase("void F(object h){ AudienceInquiry.Show(h, \"A visitor waits\", \"He has come a long way.\", \"Hear him\", \"Not now\", null, null); }", 4)]
      [TestCase("void F(object h){ Interception.AudienceInquiry.Show(h, CrText.T(\"{=CR_X_Visitor}A visitor waits\"), \"Hear him out\", \"Hear him\", \"Not now\", null, null); }", 3)]
      [TestCase("[DataSourceProperty] public string Label => \"Balance of power\";", 1)]
      [TestCase("[DataSourceProperty] public string Label { get { return $\"{N} allies stand with you\"; } }", 1)]
      [TestCase("[DataSourceProperty] public string Label { get; set; } void F(){ Label = \"Nothing to show.\"; }", 1)]
      [TestCase("[DataSourceProperty] public string Label => CrText.T(\"{=CR_X_Label}Balance of power\");", 0)]
      [TestCase("[DataSourceProperty] public string Label { get; set; } void F(){ Label = CrText.T(\"{=CR_X_None}Nothing to show.\"); }", 0)]
      [TestCase("public string Label => \"Balance of power\";", 0)]
      [TestCase("[DataSourceProperty] public int Count => 3; string Other { get; set; } void F(){ Other = \"Nothing to show.\"; }", 0)]
      [TestCase("void F(){ Dialog.Show(\"Words that are not a sink.\"); }", 0)]
      [TestCase("const string Notice = \"The scene is over.\"; void F(){ AppendSystemNotice(Notice); }", 1)]
      [TestCase("static readonly string Notice = \"The scene is over.\"; void F(){ AppendSystemNotice(Notice); }", 1)]
      [TestCase("string Notice = \"The scene is over.\"; void F(){ AppendSystemNotice(Notice); }", 0)]
      [TestCase("const string Notice = \"{=CR_X_Over}The scene is over.\"; void F(){ AppendSystemNotice(Notice); }", 0)]
      [TestCase("const string Key = \"scene_over\"; void F(){ AppendSystemNotice(Key); }", 0)]
      [TestCase("const string Notice = \"The scene is over.\"; void F(){ ModLog.Info(Notice); }", 0)]
      [TestCase("object F(){ return ActionOutcome.Refused(\"(Nothing was said.)\"); }", 1)]
      [TestCase("object F(string n){ return new ActionOutcome($\"{n} is set free.\", true); }", 1)]
      [TestCase("object F(){ return ActionOutcome.RefusedUnknownVerb(\"No such deed exists.\"); }", 1)]
      [TestCase("object F(){ return ActionOutcome.Refused(\"(Nothing was said.)\").Showing(CrText.Of(\"{=CR_X_Said}(Nothing was said.)\")); }", 0)]
      [TestCase("object F(string n){ return new ActionOutcome($\"{n} is set free.\", true) .Showing(CrText.Of(\"{=CR_X_Free}{NAME} is set free.\", (\"NAME\", n))); }", 0)]
      [TestCase("object F(){ ActionOutcome o = ActionOutcome.Refused(\"(Too little was offered.)\"); return o.Showing(CrText.Of(\"{=CR_X_Little}(Too little was offered.)\")); }", 0)]
      [TestCase("object F(){ ActionOutcome o = ActionOutcome.Refused(\"(Too little was offered.)\"); return o; }", 1)]
      [TestCase("object F(){ return ActionOutcome.Refused(\"\"); }", 0)]
      [TestCase("object F(){ return ActionOutcome.Refused(CrText.T(\"{=CR_X_Said}(Nothing was said.)\")); }", 0)]
      // Read since 04/12/2026 (AdaletNamluda55): a notice handed to an Action<string...> parameter, and a journal closing.
      [TestCase("void F(Action<string, bool> notify){ notify?.Invoke(\"No task was recorded.\", false); }", 1)]
      [TestCase("void F(Action<string> say){ say(\"The courier is gone.\"); }", 1)]
      [TestCase("void F(Action<string, bool> notify){ notify.Invoke($\"{N} thanks you.\", true); }", 1)]
      [TestCase("void F(Action<string, bool> notify){ notify?.Invoke(CrText.T(\"{=CR_X_Gone}The courier is gone.\"), false); }", 0)]
      [TestCase("void F(Func<string, bool> check){ check(\"Not something shown.\"); }", 0)]
      [TestCase("void F(Action<int> tick){ tick(3); }", 0)]
      [TestCase("void F(object q){ QuestJournalBridge.CloseAsFailed(q, null, \"You chose not to complete this task.\"); }", 1)]
      public void GIVEN_a_planted_display_call_WHEN_scanned_THEN_its_raw_english_is_counted_exactly(string body, int expected)
      {
         var file = new SourceFile(Layer.Mod, "Planted/Planted.cs", "namespace Planted { class P { " + body + " } }");

         TranslatableTextMap.Untranslated(new[] {file}).Count(r => r.Namespace == "Planted").Should().Be(expected);
      }

      // STAKE: AdaletNamluda55 (04/12/2026) met a task offer in English after translating every file: a Logic formatter wrote it
      // and the count never showed it. A formatter called inside a display call (or through a local handed to one) is counted
      // with the helpers of its own type, attributed to the Logic file; a formatter nobody shows is not, nor one whose result is
      // only an argument of another call on the way (an id builder such as TaleTextIds).
      [Test]
      public void GIVEN_a_logic_formatter_handed_to_the_screen_WHEN_scanned_THEN_its_words_are_counted_and_an_unshown_one_is_not()
      {
         var logic = new SourceFile(Layer.Logic, "Logic/Planted/OfferText.cs",
            "namespace Planted.Logic { public static class OfferText {"
            + " public static string Title(string n) => $\"{n} asks a task of you\";"
            + " public static string Body(string n) { return Ask(n) + \" Declining breaks no word.\"; }"
            + " private static string Ask(string n) => $\"{n} would have you go.\";"
            + " public static string Unused() => \"Never shown anywhere at all.\"; } }");
         var mod = new SourceFile(Layer.Mod, "Planted/Planted.cs",
            "namespace Planted { class P { void F(){ AppendSystemMessage(OfferText.Title(\"x\"), true); string b = OfferText.Body(\"x\"); AppendSystemMessage(b, true);"
            + " AppendSystemMessage(Words.Of(OfferText.Unused()), true); } } }");

         List<TranslatableTextMap.RawText> found = TranslatableTextMap.Untranslated(new[] {logic, mod}).Where(r => r.Namespace == "Planted.Logic").ToList();

         found.Select(r => r.Text).Should().BeEquivalentTo("{n} asks a task of you", "Declining breaks no word.", "{n} would have you go.");
      }

      // STAKE: the template is built from the tag's own id and English; a planted tag must come out as one string with both.
      [Test]
      public void GIVEN_a_planted_tag_WHEN_the_template_is_generated_THEN_it_carries_its_id_and_its_english()
      {
         var file = new SourceFile(Layer.Mod, "Planted/Planted.cs",
            "namespace Planted { class P { void F(){ var s = CrText.T(\"{=CR_NOTE_Joins}{NAME} joins you & sits.\", (\"NAME\", n)); } } }");

         TranslatableTextMap.GenerateTemplate(new[] {file}).Should().Contain("<string id=\"CR_NOTE_Joins\" text=\"{NAME} joins you &amp; sits.\" />");
      }

      // STAKE: a tag inside $"" or joined with + can never be looked up; the guard must name both.
      [Test]
      public void GIVEN_tags_the_game_cannot_look_up_WHEN_checked_THEN_each_is_named()
      {
         var file = new SourceFile(Layer.Mod, "Planted/Planted.cs",
            "namespace Planted { class P { void F(string n){ var a = $\"{{=CR_NOTE_A}}{n} came\"; var b = \"{=CR_NOTE_B}Half \" + n; } } }");

         TranslatableTextMap.Violations(new[] {file}).Where(v => v.Where.StartsWith("P.", StringComparison.Ordinal)).Should().HaveCount(2);
      }
   }
}
