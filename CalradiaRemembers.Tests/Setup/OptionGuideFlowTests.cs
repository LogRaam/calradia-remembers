// Code written by Gabriel Mailhot, 29/11/2026.
// OptionGuideFlow walks a theme guide (Gabriel, 29/11/2026: "Un setup permet d'expliquer en detail ce que l'option fait.. et
// pourquoi le joueur voudrait le modifier. Il faut guider le joueur afin qu'il comprenne bien ce qu'il decidera"; a number
// from "valeurs proposees + la mienne"). Its answer is what the glue writes into the player's settings. If it is wrong, a
// player is asked to choose before reading why, a value out of the menu's bounds is written, a setting that does nothing
// alone is turned on alone, or settings are written that the player never confirmed.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.Setup;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Setup
{
   [TestFixture]
   public sealed class OptionGuideFlowTests
   {
      private static readonly SetupLine Why = new("CR_WIZ_TestWhy", "Why you would change it.");

      private static OptionGuide Guide() => new() {
         Id = "test", Title = new SetupLine("CR_WIZ_TestTitle", "Test setup"), Intro = new SetupLine("CR_WIZ_TestIntro", "About this theme."),
         Options = new List<OptionSpec> {
            new() {Property = "Log", Label = new SetupLine("CR_MCM_Log", "Log"), Explain = Why, Kind = OptionKind.Switch},
            new() {Property = "Verbose", Label = new SetupLine("CR_MCM_Verbose", "Verbose"), Explain = Why, Kind = OptionKind.Switch,
                   ShownWhen = d => d["Log"] == "true"},
            new() {Property = "Budget", Label = new SetupLine("CR_MCM_Budget", "Budget"), Explain = Why, Kind = OptionKind.Number, Min = 1000, Max = 12000,
                   Values = new[] {new OptionValue {Value = "2000"}, new OptionValue {Value = "4000"}}},
            new() {Property = "Opening", Label = new SetupLine("CR_MCM_Opening", "Opening"), Explain = Why, Kind = OptionKind.Switch,
                   TurnsOn = new[] {"Narration"}},
            new() {Property = "Narration", Label = new SetupLine("CR_MCM_Narration", "Narration"), Explain = Why, Kind = OptionKind.Switch}
         }
      };

      private static OptionSession Started(string log = "false", string budget = "4000", string narration = "false")
         => OptionGuideFlow.Start(Guide(), new Dictionary<string, string> {["Log"] = log, ["Verbose"] = "false", ["Budget"] = budget, ["Opening"] = "false", ["Narration"] = narration});

      private static void Walk(OptionSession s, params (string step, string answer)[] answers)
      {
         foreach ((string step, string answer) in answers)
         {
            s.StepId.Should().Be(step);
            OptionGuideFlow.Answer(s, answer);
            s.StepId.Should().NotBe(step, $"the answer '{answer}' should have been taken at {step}");
         }
      }

      // STAKE (Gabriel, 29/11/2026: "il faudrait mettre le texte explicatif au-dessus des choix. Car lorsque je reviens aux choix, et
      // que je veux relire l'explication, je ne peux pas"): the explanation stands above the choices in the same window, so going
      // back to a choice shows it again; what the menu holds is marked.
      [Test]
      public void GIVEN_a_setting_WHEN_the_guide_reaches_it_THEN_its_explanation_stands_above_its_choices()
      {
         OptionSession s = Started();
         Walk(s, ("intro", ""));

         SetupStep pick = OptionGuideFlow.Describe(s);
         pick.Id.Should().Be("Log");
         pick.Kind.Should().Be(SetupStepKind.Choice);
         pick.Body.Select(b => b.English).Should().Contain("Why you would change it.");
         pick.Choices.Single(c => c.IsCurrent).Value.Should().Be("false");

         OptionGuideFlow.Answer(s, "true");
         OptionGuideFlow.Back(s);
         OptionGuideFlow.Describe(s).Body.Select(b => b.English).Should().Contain("Why you would change it.");
      }

      // STAKE (the Verbose Logging hint: "Requires Enable Logging"): a setting that matters only with another is asked only then.
      [Test]
      public void GIVEN_a_setting_that_needs_another_WHEN_the_other_is_off_THEN_it_is_not_asked()
      {
         OptionSession off = Started();
         Walk(off, ("intro", ""), ("Log", "false"));
         off.StepId.Should().Be("Budget");

         OptionSession on = Started();
         Walk(on, ("intro", ""), ("Log", "true"));
         on.StepId.Should().Be("Verbose");
      }

      // STAKE (Gabriel: "valeurs proposees + la mienne"): a number is picked from explained values or typed, and a typed number
      // outside the menu's bounds is refused before it can be written.
      [Test]
      public void GIVEN_a_number_WHEN_the_player_types_one_THEN_only_a_value_within_the_menu_bounds_is_taken()
      {
         OptionSession s = Started();
         Walk(s, ("intro", ""), ("Log", "false"), ("Budget", OptionGuideFlow.TypeValue));

         s.StepId.Should().Be("Budget.typed");
         OptionGuideFlow.Check(s, "50000").Should().NotBeNull();
         OptionGuideFlow.Answer(s, "50000");
         s.StepId.Should().Be("Budget.typed");
         OptionGuideFlow.Answer(s, "6500");
         s.Draft["Budget"].Should().Be("6500");
      }

      // STAKE: a value the menu holds that no suggestion matches is offered back, so rerunning the guide never loses it.
      [Test]
      public void GIVEN_a_number_no_suggestion_matches_WHEN_asked_THEN_keeping_it_is_offered_and_marked()
      {
         OptionSession s = Started(budget: "7000");
         Walk(s, ("intro", ""), ("Log", "false"));

         OptionGuideFlow.Describe(s).Choices.Single(c => c.IsCurrent).Value.Should().Be(SetupFlow.KeepValue);
         OptionGuideFlow.Answer(s, SetupFlow.KeepValue);
         s.Draft["Budget"].Should().Be("7000");
      }

      // STAKE (the Composed opening hint: "Needs Scene Narration"): a switch that does nothing alone turns on what it needs;
      // turned off again, what it needs goes back to what the menu held.
      [Test]
      public void GIVEN_a_switch_that_needs_another_WHEN_turned_on_then_off_THEN_the_other_follows_and_then_returns()
      {
         OptionSession s = Started();
         Walk(s, ("intro", ""), ("Log", "false"), ("Budget", "4000"), ("Opening", "true"));
         s.Draft["Narration"].Should().Be("true");

         OptionGuideFlow.Back(s);
         OptionGuideFlow.Answer(s, "false");
         s.Draft["Narration"].Should().Be("false");
      }

      // STAKE: nothing is written before the summary lists every change and the player confirms; Quit leaves the menu untouched.
      [Test]
      public void GIVEN_answers_WHEN_the_summary_comes_THEN_it_lists_the_changes_and_only_write_writes()
      {
         OptionSession s = Started();
         Walk(s, ("intro", ""), ("Log", "true"), ("Verbose", "false"), ("Budget", "2000"),
              ("Opening", "false"), ("Narration", "false"));

         SetupStep summary = OptionGuideFlow.Describe(s);
         summary.Id.Should().Be("summary");
         summary.Changes.Select(c => c.Label.English).Should().Equal("Log", "Budget");

         OptionGuideFlow.Answer(s, "");
         OptionGuideFlow.Answer(s, SetupFlow.QuitValue);
         s.IsOver.Should().BeTrue();
         s.WriteChosen.Should().BeFalse();
      }

      // STAKE (the review of 29/11/2026): the Providers guide asks OpenRouter's pins only of a player with a role on OpenRouter, and
      // the OpenAI-Compatible settings only of one with a role there; a role left on "(default)" follows the prose provider; what
      // the guide only reads (the providers) is never written.
      [Test]
      public void GIVEN_the_providers_guide_WHEN_the_roles_use_one_provider_or_another_THEN_only_their_settings_are_asked()
      {
         IReadOnlyList<string> Asked(string prose, string nsfw)
         {
            OptionSession s = OptionGuideFlow.Start(OptionGuides.Providers, new Dictionary<string, string> {
               ["Provider"] = prose, ["ActionInterpreterProvider"] = "(default)", ["CncProvider"] = nsfw, ["HousekeepingProvider"] = "(default)",
               ["DramaturgeProvider"] = "(default)", ["ProviderPin"] = "", ["NsfwProviderPin"] = "", ["AllowProviderFallbacks"] = "true",
               ["CustomParameterCompatibility"] = "Auto", ["CustomReasoningEffort"] = "Default"
            });
            var seen = new List<string>();
            OptionGuideFlow.Answer(s, "");
            while (s.StepId != "summary")
            {
               seen.Add(s.StepId);
               SetupStep step = OptionGuideFlow.Describe(s);
               OptionGuideFlow.Answer(s, step.Choices.Count > 0 ? step.Choices.First(c => c.IsCurrent || c.Value == SetupFlow.KeepValue).Value : "");
            }

            OptionGuideFlow.Changed(s).Should().BeEmpty();
            return seen;
         }

         Asked("OpenRouter", "(default)").Should().Equal("ProviderPin", "NsfwProviderPin", "AllowProviderFallbacks");
         Asked("OpenAI-Compatible", "(default)").Should().Equal("CustomParameterCompatibility", "CustomReasoningEffort");
         Asked("OpenAI-Compatible", "OpenRouter").Should().Equal("ProviderPin", "NsfwProviderPin", "AllowProviderFallbacks", "CustomParameterCompatibility", "CustomReasoningEffort");
         Asked("NanoGPT", "(default)").Should().BeEmpty();
      }

      // STAKE (Prompt Profile, the last setting no guide covered): a list the menu fills at run time is offered as the menu holds
      // it, a pick is what gets written, and with only the stock profile there is nothing to ask.
      [Test]
      public void GIVEN_a_choice_the_menu_fills_at_run_time_WHEN_the_guide_reaches_it_THEN_it_offers_the_menus_values_or_skips_a_lone_one()
      {
         var guide = new OptionGuide {
            Id = "test", Title = new SetupLine("CR_WIZ_TestTitle", "Test setup"), Intro = new SetupLine("CR_WIZ_TestIntro", "About this theme."),
            Options = new List<OptionSpec> {new() {Property = "Profile", Label = new SetupLine("CR_MCM_Profile", "Profile"), Explain = Why, Kind = OptionKind.Choice, ValuesFromTheMenu = true}}
         };
         var current = new Dictionary<string, string> {["Profile"] = "Stock"};

         OptionSession two = OptionGuideFlow.Start(guide, current, new Dictionary<string, IReadOnlyList<string>> {["Profile"] = new[] {"Stock", "My own"}});
         Walk(two, ("intro", ""));
         OptionGuideFlow.Describe(two).Choices.Select(c => c.Value).Should().Equal("Stock", "My own");
         OptionGuideFlow.Answer(two, "My own");
         two.Draft["Profile"].Should().Be("My own");
         OptionGuideFlow.Changed(two).Select(o => o.Property).Should().Equal("Profile");

         OptionSession lone = OptionGuideFlow.Start(guide, current, new Dictionary<string, IReadOnlyList<string>> {["Profile"] = new[] {"Stock"}});
         Walk(lone, ("intro", ""));
         lone.StepId.Should().Be("summary");
      }

      // STAKE (Chat Temperature and Presence Penalty, settings with decimals no guide covered): a typed value with a comma or a
      // point is taken as the menu writes it, and one outside the menu's bounds is refused.
      [Test]
      public void GIVEN_a_number_with_decimals_WHEN_the_player_types_one_THEN_it_is_written_with_two_decimals_within_bounds()
      {
         var guide = new OptionGuide {
            Id = "test", Title = new SetupLine("CR_WIZ_TestTitle", "Test setup"), Intro = new SetupLine("CR_WIZ_TestIntro", "About this theme."),
            Options = new List<OptionSpec> {
               new() {Property = "Temp", Label = new SetupLine("CR_MCM_Temp", "Temp"), Explain = Why, Kind = OptionKind.Number, Min = 0.1, Max = 1.2, Decimals = 2,
                      Values = new[] {new OptionValue {Value = "0.70"}}}
            }
         };
         OptionSession s = OptionGuideFlow.Start(guide, new Dictionary<string, string> {["Temp"] = "0.70"});
         Walk(s, ("intro", ""), ("Temp", OptionGuideFlow.TypeValue));

         OptionGuideFlow.Check(s, "1.5").Should().NotBeNull();
         OptionGuideFlow.Check(s, "0.05").Should().NotBeNull();
         OptionGuideFlow.Answer(s, "0,85");
         s.Draft["Temp"].Should().Be("0.85");
      }

      // STAKE: a stale click carrying a value the window did not offer changes nothing.
      [Test]
      public void GIVEN_a_choice_window_WHEN_an_unoffered_answer_arrives_THEN_nothing_changes()
      {
         OptionSession s = Started();
         Walk(s, ("intro", ""));

         OptionGuideFlow.Answer(s, "maybe");
         s.StepId.Should().Be("Log");
         s.Draft["Log"].Should().Be("false");
      }
   }
}
