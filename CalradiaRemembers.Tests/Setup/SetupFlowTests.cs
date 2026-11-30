// Code written by Gabriel Mailhot, 29/11/2026.
// The two setup guides opened from MCM (SetupFlow). AdaletNamluda55 (Discord, 29/11/2026) typed the mod's name,
// "Calradia Hatırlıyor", into the PROSE model field, got "HTTP 401: User not found" and believed his key was bad; he asked
// "What do I need to do from the very beginning to use Calradia Remembers properly?". Gabriel (29/11/2026): a guide opened
// by a button in MCM that explains each step and fills the fields, through every role, in 2.9.0.
//
// What the guide decides: which step comes next from the answers so far, what a typed answer may be, and what it will
// write. If it is wrong: a player is let through with a name as a model id again, a key he already set is wiped, a role
// stops following the prose model, a local player is asked for an OpenRouter key he does not need, or something is
// written that the summary never showed.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.Providers;
using CalradiaRemembers.Logic.Setup;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Setup
{
   [TestFixture]
   public sealed class SetupFlowTests
   {
      // STAKE (AdaletNamluda55): the very name he typed must be stopped at the step, with the reason, before anything is written.
      [Test]
      public void GIVEN_a_player_typing_the_mods_name_as_his_model_WHEN_he_moves_on_THEN_the_guide_stops_him_and_says_it_is_a_name()
      {
         SetupSession s = Started(SetupGuide.Connection);
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenRouterValue), ("key.openrouter", ""), ("prose.model", SetupFlow.TypeValue));

         SetupFlow.Check(s, "Calradia Hatırlıyor").Line.Should().Be(SetupText.IdHasSpace);
         SetupFlow.Answer(s, "Calradia Hatırlıyor");

         s.StepId.Should().Be("prose.typed");
         s.Draft[SetupField.ProseModel].Should().Be("x-ai/grok-4.20");
      }

      // STAKE: the path a new player takes: provider, key, a measured model, then the summary, which lists the key masked.
      [Test]
      public void GIVEN_a_new_player_on_openrouter_WHEN_he_pastes_his_key_and_picks_a_measured_model_THEN_the_summary_shows_both_and_never_the_key()
      {
         SetupSession s = Started(SetupGuide.Connection, openRouterKey: "");
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenRouterValue), ("key.openrouter", "sk-or-v1-abcdefgh1234"),
              ("prose.model", "deepseek/deepseek-v4.1-flash"), ("roles", SetupFlow.KeepValue));

         s.StepId.Should().Be("summary");
         SetupStep summary = SetupFlow.Describe(s);
         summary.Changes.Select(c => c.Field.Field).Should().Equal(SetupField.ProseModel, SetupField.OpenRouterKey);
         summary.Changes.Select(c => c.New.English).Should().NotContain(t => t.Contains("abcdefgh"));
         summary.Changes.Single(c => c.Field.Field == SetupField.OpenRouterKey).New.English.Should().Contain("1234");
      }

      // STAKE: a player who reruns the guide and leaves the key field empty keeps the key he has; it is never wiped.
      [Test]
      public void GIVEN_a_key_already_set_WHEN_the_key_field_is_left_empty_THEN_the_key_is_kept()
      {
         SetupSession s = Started(SetupGuide.Connection, openRouterKey: "sk-or-v1-existing9999");
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenRouterValue));

         SetupFlow.Describe(s).Body.Select(b => b.English).Should().Contain(t => t.Contains("9999"));
         SetupFlow.Answer(s, "");

         s.Draft[SetupField.OpenRouterKey].Should().Be("sk-or-v1-existing9999");
         s.StepId.Should().Be("prose.model");
      }

      // STAKE (Gabriel, 29/11/2026: "oui svp" to offering NanoGPT players the measured models): a NanoGPT player picks from the
      // same models without hunting for their names, sees no OpenRouter cost on them, and every id offered is one the game
      // then really sends on NanoGPT (a shipped id dropped as "untouched" would end in "no model id is set").
      [Test]
      public void GIVEN_a_player_on_nanogpt_WHEN_the_guide_asks_for_the_model_THEN_it_offers_the_measured_models_and_each_is_sent()
      {
         SetupSession s = Started(SetupGuide.Connection);
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.NanoGptValue), ("key.nanogpt", "nano-key-1234"));

         s.StepId.Should().Be("prose.model");
         SetupStep pick = SetupFlow.Describe(s);
         string[] offered = pick.Choices.Select(c => c.Value).Where(v => v.Contains("/")).ToArray();
         offered.Should().BeEquivalentTo(SetupModelCatalog.Prose.Select(m => m.Id));
         pick.Choices.Where(c => c.Hint != null).Select(c => c.Hint.English).Should().NotContain(t => t.Contains("$"));
         pick.Choices.Single(c => c.IsCurrent).Value.Should().Be("x-ai/grok-4.20");
         foreach (string id in offered.Append(SetupModelCatalog.RecommendedInterpretId))
            ProviderModelPolicy.Resolve(new ProviderModelPolicy.ModelChoice {ConfiguredId = id, Kind = ProviderKind.NanoGpt, ShippedDefaultId = "x-ai/grok-4.20"})
                               .Should().Be(id);

         SetupFlow.Answer(s, "z-ai/glm-4.6");
         s.Draft[SetupField.ProseModel].Should().Be("z-ai/glm-4.6");
         s.StepId.Should().Be("roles");
      }

      // STAKE: with no key set yet, an empty key field cannot be taken: the test at the end would fail on a blank key.
      [Test]
      public void GIVEN_no_key_yet_WHEN_the_key_field_is_left_empty_THEN_the_guide_asks_for_it()
      {
         SetupSession s = Started(SetupGuide.Connection, openRouterKey: "");
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenRouterValue));

         SetupFlow.Check(s, "").Line.Should().Be(SetupText.KeyNeeded);
      }

      // STAKE (the NSFW, Background and Dramaturge hints: "Blank uses the PROSE model"): "the same as PROSE" must write a blank,
      // or the role stops following the prose model the day the player changes it.
      [Test]
      public void GIVEN_the_roles_gone_through_WHEN_the_nsfw_model_is_the_same_as_prose_THEN_its_field_is_written_blank()
      {
         SetupSession s = Started(SetupGuide.Connection);
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenRouterValue), ("key.openrouter", ""), ("prose.model", "x-ai/grok-4.20"),
              ("roles", "set"),
              ("role.Interpret.provider", ProviderRolePolicy.DefaultSelection), ("role.Interpret.model", SetupModelCatalog.RecommendedInterpretId),
              ("role.Nsfw.provider", ProviderRolePolicy.DefaultSelection), ("role.Nsfw.model", SetupFlow.SameValue));

         s.Draft[SetupField.NsfwModel].Should().BeEmpty();
         s.StepId.Should().Be("role.Background.provider");
      }

      // STAKE: a player on his own PC is asked for his server, its context and the compact prompt, never for an OpenRouter key;
      // and the shipped OpenRouter id is not offered as his local model's name (ProviderModelPolicy: an untouched field).
      [Test]
      public void GIVEN_a_player_choosing_his_own_pc_WHEN_he_goes_on_THEN_he_is_asked_for_his_server_and_not_for_an_openrouter_key()
      {
         SetupSession s = Started(SetupGuide.Connection);
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenAiCompatibleValue));

         var seen = new List<string> {s.StepId};
         Walk(s, ("local.url", "http://localhost:1234/v1"));
         seen.Add(s.StepId);
         Walk(s, ("local.key", ""));
         seen.Add(s.StepId);
         Walk(s, ("local.context", "8192"));
         seen.Add(s.StepId);
         SetupStep compact = SetupFlow.Describe(s);
         Walk(s, ("local.compact", "on"));
         seen.Add(s.StepId);

         seen.Should().Equal("local.url", "local.key", "local.context", "local.compact", "prose.typed");
         compact.Choices.First().Value.Should().Be("on");
         SetupFlow.Describe(s).Prefill.Should().BeEmpty();
         SetupFlow.Check(s, "llama3.1:8b").Should().BeNull();
      }

      // STAKE: a local player who sends one role to OpenRouter needs a key for it; he is asked once, at that role.
      [Test]
      public void GIVEN_a_local_player_sending_the_interpreter_to_openrouter_with_no_key_WHEN_he_chooses_it_THEN_the_key_is_asked_there()
      {
         SetupSession s = Started(SetupGuide.Connection, openRouterKey: "", proseProvider: ProviderRolePolicy.OpenAiCompatibleValue, localUrl: "http://localhost:1234/v1",
                                  proseModel: "llama3.1:8b");
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenAiCompatibleValue), ("local.url", "http://localhost:1234/v1"), ("local.key", ""),
              ("local.context", "32768"), ("local.compact", "off"), ("prose.typed", "llama3.1:8b"), ("roles", "set"),
              ("role.Interpret.provider", ProviderRolePolicy.OpenRouterValue));

         s.StepId.Should().Be("key.openrouter");
      }

      // STAKE: nothing is written unless the player chose Write on the summary; quitting leaves the menu as it was.
      [Test]
      public void GIVEN_answers_given_WHEN_the_player_quits_at_the_summary_THEN_nothing_is_to_be_written()
      {
         SetupSession s = Started(SetupGuide.Connection);
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenRouterValue), ("key.openrouter", "sk-or-v1-new0000"),
              ("prose.model", "z-ai/glm-4.6"), ("roles", SetupFlow.KeepValue));

         SetupFlow.Answer(s, SetupFlow.QuitValue);

         s.IsOver.Should().BeTrue();
         s.WriteChosen.Should().BeFalse();
      }

      // STAKE: Back returns to the step before with the answer kept; Back on the first window leaves the guide.
      [Test]
      public void GIVEN_a_step_answered_WHEN_the_player_goes_back_THEN_he_sees_that_step_again_and_back_on_the_first_one_quits()
      {
         SetupSession s = Started(SetupGuide.Connection);
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.NanoGptValue));

         SetupFlow.Back(s);
         s.StepId.Should().Be("prose.provider");
         SetupFlow.Describe(s).Choices.Single(c => c.IsCurrent).Value.Should().Be(ProviderRolePolicy.NanoGptValue);

         SetupFlow.Back(s);
         SetupFlow.Back(s);
         s.IsOver.Should().BeTrue();
         s.WriteChosen.Should().BeFalse();
      }

      // STAKE: Dramaturge mode has its own model; the chat guide asks for it only when the player picks Dramaturge.
      [Test]
      public void GIVEN_the_chat_guide_WHEN_dramaturge_is_picked_THEN_its_model_is_asked_and_not_otherwise()
      {
         SetupSession dramaturge = Started(SetupGuide.Chat);
         Walk(dramaturge, ("chat.intro", ""), ("chat.composition", "Dramaturge"), ("chat.mode", ""));
         dramaturge.StepId.Should().Be("role.Dramaturge.model");

         SetupSession standard = Started(SetupGuide.Chat);
         Walk(standard, ("chat.intro", ""), ("chat.composition", "Standard"), ("chat.mode", ""));
         standard.StepId.Should().Be("chat.reasoning");
      }

      // STAKE (Gabriel, 29/11/2026: "lorsque je choisis un mode, j'aimerais que nous expliquions la philosophie du mode et comment il
      // fonctionne"): the window after the choice explains the mode picked, not the other two.
      [TestCase("Standard", "one voice does everything")]
      [TestCase("Enhanced", "two minds")]
      [TestCase("Dramaturge", "a play, with a director")]
      public void GIVEN_the_chat_guide_WHEN_a_mode_is_picked_THEN_the_next_window_explains_that_mode(string mode, string words)
      {
         SetupSession s = Started(SetupGuide.Chat);
         Walk(s, ("chat.intro", ""), ("chat.composition", mode));

         SetupStep step = SetupFlow.Describe(s);
         step.Kind.Should().Be(SetupStepKind.Info);
         step.Body.Select(b => b.English).Single().Should().Contain(words);
      }

      // STAKE (Gabriel, 29/11/2026: "des images pour aider le joueur a comprendre? Comme par exemple si on explique comment le mode
      // Enhanced fonctionne"): the window explaining a mode shows the drawing of that mode, and the drawing ships with the mod.
      [TestCase("Standard", "cr_wizard_mode_standard.png")]
      [TestCase("Enhanced", "cr_wizard_mode_enhanced.png")]
      [TestCase("Dramaturge", "cr_wizard_mode_dramaturge.png")]
      public void GIVEN_the_chat_guide_WHEN_a_mode_is_explained_THEN_its_drawing_is_shown_and_ships(string mode, string file)
      {
         SetupSession s = Started(SetupGuide.Chat);
         Walk(s, ("chat.intro", ""), ("chat.composition", mode));

         SetupFlow.Describe(s).Image.Should().Be(file);
         if (!CalradiaRemembers.Tests.Maps.SourceTree.IsReachable) Assert.Ignore("The source tree is not reachable from here.");
         System.IO.File.Exists(System.IO.Path.Combine(CalradiaRemembers.Tests.Maps.SourceTree.ModRepo!, "CalradiaRemembers", "GUI", "Images", file)).Should().BeTrue();
      }

      // STAKE (Gabriel, 29/11/2026: options "selon le mode"): Dramaturge mode asks the scene options that serve it; Standard does not
      // burden a player who chose the cheapest mode with them.
      [Test]
      public void GIVEN_the_chat_guide_WHEN_dramaturge_is_picked_THEN_its_scene_options_follow_its_model()
      {
         SetupSession s = Started(SetupGuide.Chat);
         Walk(s, ("chat.intro", ""), ("chat.composition", "Dramaturge"), ("chat.mode", ""), ("role.Dramaturge.model", SetupFlow.SameValue),
              ("chat.opening", "off"), ("chat.meetings", "on"), ("chat.depth", "on"), ("chat.style", SetupFlow.NovelStyle));

         s.StepId.Should().Be("chat.reasoning");
         s.Draft[SetupField.MeetingMemory].Should().Be("true");
         s.Draft[SetupField.NarrativeStyle].Should().Be(SetupFlow.NovelStyle);
      }

      // STAKE (the Composed opening hint: "Needs Scene Narration"; it IS the opener of Characters Set The Scene): turned on alone it
      // would do nothing, so the guide turns on what it needs, and the summary shows it.
      [Test]
      public void GIVEN_the_composed_opening_turned_on_WHEN_the_scene_switches_were_off_THEN_they_are_turned_on_too()
      {
         SetupSession s = Started(SetupGuide.Chat);
         s.Current[SetupField.CharactersSetTheScene] = "false";
         s.Draft[SetupField.CharactersSetTheScene] = "false";
         Walk(s, ("chat.intro", ""), ("chat.composition", "Dramaturge"), ("chat.mode", ""), ("role.Dramaturge.model", SetupFlow.SameValue), ("chat.opening", "on"));

         s.Draft[SetupField.CharactersSetTheScene].Should().Be("true");
         s.Draft[SetupField.SceneNarration].Should().Be("true");
      }

      // STAKE (the Reasoning Effort hints: "OpenRouter and NanoGPT"): a local player is not asked a question his server ignores.
      [Test]
      public void GIVEN_a_local_prose_provider_WHEN_the_chat_guide_runs_THEN_it_asks_no_reasoning_effort()
      {
         SetupSession s = Started(SetupGuide.Chat, proseProvider: ProviderRolePolicy.OpenAiCompatibleValue);
         Walk(s, ("chat.intro", ""), ("chat.composition", "Enhanced"), ("chat.mode", ""));

         s.StepId.Should().Be("summary");
      }

      // STAKE: models that refuse Explicit and Hardcore scenes (getting-started.md) are not offered for the NSFW role, whose only job is those scenes.
      [Test]
      public void GIVEN_the_nsfw_role_on_openrouter_WHEN_its_models_are_offered_THEN_none_that_refuses_adult_scenes_is_among_them()
      {
         SetupSession s = Started(SetupGuide.Connection);
         Walk(s, ("intro", ""), ("prose.provider", ProviderRolePolicy.OpenRouterValue), ("key.openrouter", ""), ("prose.model", "x-ai/grok-4.20"),
              ("roles", "set"), ("role.Interpret.provider", ProviderRolePolicy.DefaultSelection), ("role.Interpret.model", SetupFlow.SameValue),
              ("role.Nsfw.provider", ProviderRolePolicy.DefaultSelection));

         SetupFlow.Describe(s).Choices.Select(c => c.Value).Should().NotContain(SetupModelCatalog.Prose.Where(m => m.RefusesAdult).Select(m => m.Id))
                  .And.Contain("x-ai/grok-4.20");
      }

      // STAKE: an answer the step did not offer (a stale click) changes nothing.
      [Test]
      public void GIVEN_a_choice_step_WHEN_a_value_it_does_not_offer_comes_THEN_nothing_moves()
      {
         SetupSession s = Started(SetupGuide.Connection);
         Walk(s, ("intro", ""));

         SetupFlow.Answer(s, "Claude Direct");

         s.StepId.Should().Be("prose.provider");
         s.Draft[SetupField.ProseProvider].Should().Be(ProviderRolePolicy.OpenRouterValue);
      }

      #region helpers

      private static SetupSession Started(SetupGuide guide, string openRouterKey = "sk-or-v1-current0000", string proseProvider = ProviderRolePolicy.OpenRouterValue,
                                          string localUrl = "", string proseModel = "x-ai/grok-4.20")
      {
         // The settings as they ship, but for what a test names.
         var current = new SetupSettings {
            [SetupField.ProseProvider] = proseProvider,
            [SetupField.ProseModel] = proseModel,
            [SetupField.OpenRouterKey] = openRouterKey,
            [SetupField.LocalUrl] = localUrl,
            [SetupField.LocalContext] = "0",
            [SetupField.Compact] = "false",
            [SetupField.InterpretProvider] = ProviderRolePolicy.DefaultSelection,
            [SetupField.InterpretModel] = "deepseek/deepseek-v4.1-flash",
            [SetupField.NsfwProvider] = ProviderRolePolicy.DefaultSelection,
            [SetupField.NsfwModel] = "x-ai/grok-4.20",
            [SetupField.BackgroundProvider] = ProviderRolePolicy.DefaultSelection,
            [SetupField.DramaturgeProvider] = ProviderRolePolicy.DefaultSelection,
            [SetupField.Composition] = "Enhanced",
            [SetupField.ReasoningEffort] = "Low",
            [SetupField.NsfwReasoningEffort] = "Same as prose"
         };

         return SetupFlow.Start(guide, current);
      }

      // Answers each step in turn, checking the guide is on the step the test expects.
      private static void Walk(SetupSession s, params (string step, string answer)[] answers)
      {
         foreach ((string step, string answer) in answers)
         {
            s.StepId.Should().Be(step);
            SetupFlow.Answer(s, answer);
            s.StepId.Should().NotBe(step, $"the answer '{answer}' should have been taken at {step}");
         }
      }

      #endregion
   }
}
