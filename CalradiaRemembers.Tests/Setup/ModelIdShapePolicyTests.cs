// Code written by Gabriel Mailhot, 29/11/2026.
// Whether a model field can hold a model id (ModelIdShapePolicy), read by the setup guide and the MCM Test buttons.
// AdaletNamluda55 (Discord, 29/11/2026) had "Calradia Hatırlıyor" in the PROSE model field; OpenRouter answered
// "HTTP 401: User not found" and he believed his key was bad. If the rule refuses too little, that happens again; if it
// refuses too much, a real id (a local server's name, a NanoGPT id) is blocked and the player cannot play.

#region

using CalradiaRemembers.Logic.Providers;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Setup
{
   [TestFixture]
   public sealed class ModelIdShapePolicyTests
   {
      // STAKE (AdaletNamluda55): the mod's own name, typed where the id goes, is refused as a name.
      [Test]
      public void GIVEN_the_mods_name_in_the_model_field_WHEN_checked_for_openrouter_THEN_it_is_refused_as_a_name()
         => ModelIdShapePolicy.Problem(ProviderKind.OpenRouter, "Calradia Hatırlıyor").Should().Be(ModelIdProblem.HasSpace);

      // STAKE: every OpenRouter id reads company/model; a bare word is refused there before a confusing 401.
      [Test]
      public void GIVEN_a_bare_word_WHEN_checked_for_openrouter_THEN_it_is_refused_for_lacking_the_company()
         => ModelIdShapePolicy.Problem(ProviderKind.OpenRouter, "grok").Should().Be(ModelIdProblem.NoCompany);

      // STAKE: the shipped ids and the measured ones pass, or the guide would block its own defaults.
      [TestCase("x-ai/grok-4.20")]
      [TestCase("deepseek/deepseek-v4.1-flash")]
      [TestCase("  z-ai/glm-4.6  ")]
      public void GIVEN_a_real_openrouter_id_WHEN_checked_THEN_it_passes(string id)
         => ModelIdShapePolicy.Problem(ProviderKind.OpenRouter, id).Should().Be(ModelIdProblem.None);

      // STAKE: a local server names its models freely (the PROSE model hint: "Ollama: llama3.1:8b"); no slash is needed there.
      [TestCase(ProviderKind.OpenAiCompatible, "llama3.1:8b")]
      [TestCase(ProviderKind.NanoGpt, "deepseek-ai/DeepSeek-V3")]
      public void GIVEN_a_local_or_nanogpt_name_WHEN_checked_THEN_it_passes(ProviderKind kind, string id)
         => ModelIdShapePolicy.Problem(kind, id).Should().Be(ModelIdProblem.None);

      // STAKE: a key pasted into the model field is named as a key on every provider, so the Test popup and the guide never
      // show it back (AdaletNamluda55 posted his MCM screen on Discord with the key field in view).
      [TestCase(ProviderKind.OpenRouter)]
      [TestCase(ProviderKind.OpenAiCompatible)]
      public void GIVEN_a_key_pasted_into_the_model_field_WHEN_checked_THEN_it_is_named_as_a_key(ProviderKind kind)
         => ModelIdShapePolicy.Problem(kind, "sk-or-v1-0123456789abcdef").Should().Be(ModelIdProblem.LooksLikeKey);

      // STAKE: an empty field is not an id on any provider.
      [Test]
      public void GIVEN_an_empty_field_WHEN_checked_THEN_it_is_refused_as_empty()
         => ModelIdShapePolicy.Problem(ProviderKind.OpenAiCompatible, "  ").Should().Be(ModelIdProblem.Empty);
   }
}
