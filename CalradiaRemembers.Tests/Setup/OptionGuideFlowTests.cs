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

      // STAKE (Gabriel: "il faut guider le joueur afin qu'il comprenne bien ce qu'il decidera"): a setting is explained in a window
      // of its own, with what it holds now, before the player picks; the choice window stays short (Gabriel's screenshot: a long
      // text squeezes the list to one visible choice).
      [Test]
      public void GIVEN_a_setting_WHEN_the_guide_reaches_it_THEN_its_explanation_comes_before_the_choice()
      {
         OptionSession s = Started();
         Walk(s, ("intro", ""));

         SetupStep why = OptionGuideFlow.Describe(s);
         why.Id.Should().Be("Log.why");
         why.Kind.Should().Be(SetupStepKind.Info);
         why.Body.Select(b => b.English).Should().Contain("Why you would change it.").And.Contain("Now: Off");

         OptionGuideFlow.Answer(s, "");
         SetupStep pick = OptionGuideFlow.Describe(s);
         pick.Kind.Should().Be(SetupStepKind.Choice);
         pick.Body.Single().English.Should().Be("Log");
         pick.Choices.Single(c => c.IsCurrent).Value.Should().Be("false");
      }

      // STAKE (the Verbose Logging hint: "Requires Enable Logging"): a setting that matters only with another is asked only then.
      [Test]
      public void GIVEN_a_setting_that_needs_another_WHEN_the_other_is_off_THEN_it_is_not_asked()
      {
         OptionSession off = Started();
         Walk(off, ("intro", ""), ("Log.why", ""), ("Log", "false"));
         off.StepId.Should().Be("Budget.why");

         OptionSession on = Started();
         Walk(on, ("intro", ""), ("Log.why", ""), ("Log", "true"));
         on.StepId.Should().Be("Verbose.why");
      }

      // STAKE (Gabriel: "valeurs proposees + la mienne"): a number is picked from explained values or typed, and a typed number
      // outside the menu's bounds is refused before it can be written.
      [Test]
      public void GIVEN_a_number_WHEN_the_player_types_one_THEN_only_a_value_within_the_menu_bounds_is_taken()
      {
         OptionSession s = Started();
         Walk(s, ("intro", ""), ("Log.why", ""), ("Log", "false"), ("Budget.why", ""), ("Budget", OptionGuideFlow.TypeValue));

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
         Walk(s, ("intro", ""), ("Log.why", ""), ("Log", "false"), ("Budget.why", ""));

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
         Walk(s, ("intro", ""), ("Log.why", ""), ("Log", "false"), ("Budget.why", ""), ("Budget", "4000"), ("Opening.why", ""), ("Opening", "true"));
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
         Walk(s, ("intro", ""), ("Log.why", ""), ("Log", "true"), ("Verbose.why", ""), ("Verbose", "false"), ("Budget.why", ""), ("Budget", "2000"),
              ("Opening.why", ""), ("Opening", "false"), ("Narration.why", ""), ("Narration", "false"));

         SetupStep summary = OptionGuideFlow.Describe(s);
         summary.Id.Should().Be("summary");
         summary.Changes.Select(c => c.Label.English).Should().Equal("Log", "Budget");

         OptionGuideFlow.Answer(s, "");
         OptionGuideFlow.Answer(s, SetupFlow.QuitValue);
         s.IsOver.Should().BeTrue();
         s.WriteChosen.Should().BeFalse();
      }

      // STAKE: a stale click carrying a value the window did not offer changes nothing.
      [Test]
      public void GIVEN_a_choice_window_WHEN_an_unoffered_answer_arrives_THEN_nothing_changes()
      {
         OptionSession s = Started();
         Walk(s, ("intro", ""), ("Log.why", ""));

         OptionGuideFlow.Answer(s, "maybe");
         s.StepId.Should().Be("Log");
         s.Draft["Log"].Should().Be("false");
      }
   }
}
