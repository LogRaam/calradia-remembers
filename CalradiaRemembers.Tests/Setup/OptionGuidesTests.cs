// Code written by Gabriel Mailhot, 29/11/2026.
// The theme guides (OptionGuides) explain and set MCM settings one by one (Gabriel, 29/11/2026: "il faut rajouter les autres
// setups qui manquent. Un setup permet d'expliquer en detail de que l'option fait.. et pourquoi le joueur voudrait le
// modifier"). They name each setting by property and menu id, so they can silently point at nothing when the menu moves:
// these tests read CrSettings.cs itself. Every guided setting must exist with the same id, name and kind, a Choice must
// offer exactly the menu's values, a Number must keep to the menu's bounds; and every setting of the menu must be guided by
// some guide, but for the list below, which may only shrink as themes are written.

#region

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CalradiaRemembers.Logic.Setup;
using CalradiaRemembers.Tests.Maps;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Setup
{
   [TestFixture]
   public sealed class OptionGuidesTests
   {
      // Settings no guide covers yet, by property. Remove a name when its theme is written: the test fails while a guided
      // setting is still listed, so the list cannot hide a gap it no longer has.
      // PromptProfile: a Dropdown<string> filled at run time from the profile files, which the guides cannot list yet.
      // VoicedCaptiveAggressors: ships with the voiced captive aggressor increment (Gabriel, 30/11/2026); its setup guide is a later step.
      // EnableTemptation: ships with Temptation increment 3 (Gabriel, 03/12/2026), not yet playable end to end (the refusal is
      // not detected); its setup guide comes with the increment that completes it.
      // SpeechHabits: added for Thoragoros1's report (Nexus, 05/12/2026, speech habits heard as tics); its place in the
      // Character guide waits for Gabriel's wording of what each level sounds like.
      // DirectorChannelEnabled: the [OOC: ...] director channel (Wendy, Discord 08/12/2026), shipped OFF and not yet
      // play-verified; its setup guide comes with the increment that confirms it beats the plain [OOC: ...] line.
      private static readonly HashSet<string> NotYetGuided = new() {"VoicedCaptiveAggressors", "EnableTemptation", "SpeechHabits", "DirectorChannelEnabled"};

      private sealed class MenuSetting
      {
         public string Property, Id, English, Kind;
         public int Min, Max;
         public List<string> Choices = new();
      }

      private static List<MenuSetting> Menu()
      {
         if (!SourceTree.IsReachable) Assert.Ignore("The source tree is not reachable from here.");

         string source = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "Foundation", "CrSettings.cs"));
         var list = new List<MenuSetting>();
         var attribute = new Regex(@"\[SettingProperty(Bool|Dropdown|FloatingInteger|Integer|Text)\(""\{=(CR_MCM_\w+)\}([^""]+)""(?:,\s*([\w.-]+),\s*([\w.-]+))?");
         var declaration = new Regex(@"public\s+([\w<>]+)\s+(\w+)\s*\{\s*get;\s*set;\s*\}\s*(?:=\s*([^;]*);)?", RegexOptions.Singleline);
         foreach (Match a in attribute.Matches(source))
         {
            Match d = declaration.Match(source, a.Index);
            var s = new MenuSetting {Property = d.Groups[2].Value, Id = a.Groups[2].Value, English = a.Groups[3].Value, Kind = a.Groups[1].Value};
            if (s.Kind == "Integer" || s.Kind == "FloatingInteger")
            {
               // A bound named by a constant (Reply Token Budget: ReplyBudgetPolicy.Auto/Max) is not read here: the guide's own must
               // then match the constant's value, which a reader of this test checks by hand.
               s.Min = int.TryParse(a.Groups[4].Value, out int min) ? min : int.MinValue;
               s.Max = int.TryParse(a.Groups[5].Value, out int max) ? max : int.MaxValue;
            }

            if (d.Groups[1].Value == "Dropdown<McmChoice>")
               s.Choices = Regex.Matches(d.Groups[3].Value, @"""\{=CR_MCM_\w+\}([^""]+)""").Select(m => m.Groups[1].Value).ToList();
            list.Add(s);
         }

         return list;
      }

      private static IEnumerable<OptionSpec> Specs() => OptionGuides.All.SelectMany(g => g.Options);

      // STAKE (Gabriel: "il faut rajouter les autres setups qui manquent"): a setting the menu gains must find a guide, and the
      // list of settings still waiting can only shrink.
      [Test]
      public void GIVEN_every_setting_of_the_menu_WHEN_the_guides_are_read_THEN_each_is_guided_or_still_listed_as_waiting()
      {
         var guided = new HashSet<string>(Specs().Select(o => o.Property));
         var guidedIds = new HashSet<string>(SetupFields.All.Select(f => f.Label.Id));
         List<MenuSetting> menu = Menu();

         menu.Where(m => !guided.Contains(m.Property) && !guidedIds.Contains(m.Id) && !NotYetGuided.Contains(m.Property))
             .Select(m => m.Property).Should().BeEmpty("a setting of the menu is in no guide and not in the waiting list");
         NotYetGuided.Where(p => guided.Contains(p) || menu.Any(m => m.Property == p && guidedIds.Contains(m.Id)))
                     .Should().BeEmpty("a guided setting is still listed as waiting: remove it from NotYetGuided");
         NotYetGuided.Where(p => menu.All(m => m.Property != p)).Should().BeEmpty("a waiting setting is no longer in the menu");
      }

      // STAKE: a guide that names a setting the menu renamed or dropped would write nothing, or show a name the menu no longer has.
      [Test]
      public void GIVEN_every_guided_setting_WHEN_looked_up_in_the_menu_THEN_it_has_the_same_id_name_and_kind()
      {
         Dictionary<string, MenuSetting> menu = Menu().ToDictionary(m => m.Property);
         var wrong = new List<string>();
         foreach (OptionSpec o in Specs())
         {
            if (!menu.TryGetValue(o.Property, out MenuSetting m))
            {
               wrong.Add(o.Property + ": not in the menu");
               continue;
            }

            if (o.Label.Id != m.Id || o.Label.English != m.English) wrong.Add($"{o.Property}: label {o.Label.Tagged} vs {{={m.Id}}}{m.English}");
            string kind = o.Kind switch {OptionKind.Switch => "Bool", OptionKind.Number => o.Decimals > 0 ? "FloatingInteger" : "Integer", OptionKind.Choice => "Dropdown", _ => "Text"};
            if (kind != m.Kind) wrong.Add($"{o.Property}: {o.Kind} vs {m.Kind}");
            if (o.Kind == OptionKind.Number && m.Min != int.MinValue && (o.Min != m.Min || o.Max != m.Max)) wrong.Add($"{o.Property}: bounds {o.Min}-{o.Max} vs {m.Min}-{m.Max}");
            if (o.Kind == OptionKind.Number && o.Values.Any(v => double.Parse(v.Value, System.Globalization.CultureInfo.InvariantCulture) < m.Min || double.Parse(v.Value, System.Globalization.CultureInfo.InvariantCulture) > m.Max)) wrong.Add($"{o.Property}: a value out of bounds");
            if (o.Kind == OptionKind.Choice && !o.ValuesFromTheMenu && !o.Values.Select(v => v.Value).SequenceEqual(m.Choices)) wrong.Add($"{o.Property}: choices differ from the menu's");
         }

         wrong.Should().BeEmpty(string.Join("; ", wrong));
      }

      // STAKE: a setting a guide reads for its conditions must exist in the menu, or the condition reads a blank forever (the
      // Providers guide would then think every role is on OpenRouter and never ask a local player his endpoint's settings).
      [Test]
      public void GIVEN_the_settings_a_guide_reads_for_its_conditions_WHEN_looked_for_in_the_menu_THEN_each_exists()
      {
         if (!SourceTree.IsReachable) Assert.Ignore("The source tree is not reachable from here.");

         string source = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "Foundation", "CrSettings.cs"));
         OptionGuides.All.SelectMany(g => g.Reads).Where(r => !Regex.IsMatch(source, @"public [\w<>]+ " + r + @" \{ get; set; \}")).Should().BeEmpty();
      }

      // STAKE (Gabriel: "expliquer en detail ce que l'option fait"): every setting carries its own explanation, and a guide
      // never asks one setting twice.
      [Test]
      public void GIVEN_every_guide_WHEN_its_settings_are_read_THEN_each_is_explained_once()
      {
         foreach (OptionGuide g in OptionGuides.All)
         {
            g.Options.Select(o => o.Property).Should().OnlyHaveUniqueItems(g.Id);
            g.Options.Where(o => string.IsNullOrWhiteSpace(o.Explain?.English)).Select(o => o.Property).Should().BeEmpty(g.Id);
         }

         OptionGuides.All.Select(g => g.Id).Should().OnlyHaveUniqueItems();
      }

      // STAKE: each theme guide opens from its own Wizards button; a guide with no button is never seen, a button with no guide
      // opens nothing.
      [Test]
      public void GIVEN_every_theme_guide_WHEN_the_menu_is_read_THEN_a_wizards_button_opens_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore("The source tree is not reachable from here.");

         string source = File.ReadAllText(Path.Combine(SourceTree.ModRepo!, "CalradiaRemembers", "Foundation", "CrSettings.cs"));
         OptionGuides.All.Where(g => !source.Contains($"ThemeGuide?.Invoke(\"{g.Id}\")")).Select(g => g.Id).Should().BeEmpty();
      }
   }
}
