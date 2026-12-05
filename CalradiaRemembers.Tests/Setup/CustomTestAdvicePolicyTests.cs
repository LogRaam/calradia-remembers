// Code written by Gabriel Mailhot, 05/12/2026.
// CustomTestAdvicePolicy picks the advice the MCM Test button closes on when a Custom endpoint fails, and flags a failed
// model whose id belongs to another service. A player on DeepSeek's own API (screenshot, 05/12/2026) saw "HTTP 401:
// Authentication Fails, Your api key ... is invalid" for both models, then "Make sure the server is running, the URL
// includes /v1, and the model ids are correct": the server had answered, so the advice sent him after the URL instead of
// the key. His NSFW model, "x-ai/grok-4.20", is an OpenRouter id DeepSeek does not serve, and nothing said so. If this is
// wrong, a refused key is again blamed on the URL, or a local or hosted server whose models really are named
// company/model is told its ids are OpenRouter's.

#region

using CalradiaRemembers.Logic.Providers;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Setup
{
   [TestFixture]
   public sealed class CustomTestAdvicePolicyTests
   {
      // STAKE: the report itself, both models refused with 401: the advice must point at the key, not the URL.
      [Test]
      public void GIVEN_every_failed_call_refused_with_401_WHEN_advised_THEN_the_player_is_sent_to_the_key()
         => CustomTestAdvicePolicy.Advice(new CustomTestFacts {RoleplayFailed = true, RoleplayStatus = 401, NsfwFailed = true, NsfwStatus = 401})
                                  .Should().Be(CustomTestAdvice.KeyRefused);

      // STAKE: 403 is the other way a server says "not with this key".
      [Test]
      public void GIVEN_the_only_failure_refused_with_403_WHEN_advised_THEN_the_player_is_sent_to_the_key()
         => CustomTestAdvicePolicy.Advice(new CustomTestFacts {RoleplayFailed = true, RoleplayStatus = 403})
                                  .Should().Be(CustomTestAdvice.KeyRefused);

      // STAKE: a key that works for one model proves the key; the other model's failure is about that model, not the key.
      [Test]
      public void GIVEN_one_model_refused_and_the_other_failing_otherwise_WHEN_advised_THEN_the_general_advice_stays()
         => CustomTestAdvicePolicy.Advice(new CustomTestFacts {RoleplayFailed = true, RoleplayStatus = 401, NsfwFailed = true, NsfwStatus = 404})
                                  .Should().Be(CustomTestAdvice.General);

      // STAKE: no answer at all (server down, wrong address) is exactly what the shipped advice is for.
      [Test]
      public void GIVEN_no_answer_from_the_server_WHEN_advised_THEN_the_general_advice_stays()
         => CustomTestAdvicePolicy.Advice(new CustomTestFacts {RoleplayFailed = true, RoleplayStatus = null})
                                  .Should().Be(CustomTestAdvice.General);

      // STAKE: the report's NSFW model, an OpenRouter id sent to DeepSeek, whose own ids never hold a slash.
      [Test]
      public void GIVEN_an_openrouter_id_sent_to_deepseeks_api_WHEN_it_failed_THEN_it_is_named_as_another_services_id()
         => CustomTestAdvicePolicy.LooksLikeAnotherServicesId("x-ai/grok-4.20", "https://api.deepseek.com/v1", 401).Should().BeTrue();

      // STAKE: DeepSeek's own id has no slash: it is never called a stray.
      [Test]
      public void GIVEN_deepseeks_own_id_WHEN_it_failed_THEN_it_is_not_called_another_services_id()
         => CustomTestAdvicePolicy.LooksLikeAnotherServicesId("deepseek-v4-pro", "https://api.deepseek.com/v1", 401).Should().BeFalse();

      // STAKE: a local server names models freely, slashes included (LM Studio "qwen/qwen3-8b").
      [TestCase("http://localhost:1234/v1")]
      [TestCase("http://127.0.0.1:1234/v1")]
      [TestCase("http://192.168.1.20:8080/v1")]
      public void GIVEN_a_local_server_WHEN_a_slashed_id_failed_THEN_it_is_not_called_another_services_id(string url)
         => CustomTestAdvicePolicy.LooksLikeAnotherServicesId("qwen/qwen3-8b", url, 404).Should().BeFalse();

      // STAKE: OpenRouter and NanoGPT name their models company/model: a slash there is theirs.
      [TestCase("https://openrouter.ai/api/v1")]
      [TestCase("https://nano-gpt.com/api/v1")]
      public void GIVEN_a_company_slash_service_WHEN_a_slashed_id_failed_THEN_it_is_not_called_another_services_id(string url)
         => CustomTestAdvicePolicy.LooksLikeAnotherServicesId("x-ai/grok-4.20", url, 404).Should().BeFalse();

      // STAKE: a hosted server that also names models with a slash (Together, DeepInfra) is only told so when it answered
      // "no such model"; a refused key there says nothing about the id.
      [Test]
      public void GIVEN_another_hosted_server_WHEN_a_slashed_id_was_refused_for_the_key_THEN_it_is_not_called_another_services_id()
         => CustomTestAdvicePolicy.LooksLikeAnotherServicesId("meta-llama/Llama-3.3-70B", "https://api.together.xyz/v1", 401).Should().BeFalse();

      // STAKE: the same server answering "no such model" for a company/model id: the hint may save the player a search.
      [Test]
      public void GIVEN_another_hosted_server_WHEN_a_slashed_id_was_not_found_THEN_it_is_named_as_another_services_id()
         => CustomTestAdvicePolicy.LooksLikeAnotherServicesId("x-ai/grok-4.20", "https://api.together.xyz/v1", 404).Should().BeTrue();
   }
}
