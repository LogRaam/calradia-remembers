// Code written by Gabriel Mailhot, 08/12/2026.
// The live accept check for the director / OOC channel (Wendy, Discord 08/12/2026). The advisor's ruling: routing [OOC: ...]
// to the director is only worth shipping if the director's answer BEATS the plain [OOC: ...] line it replaces. The one
// failure that would make it worse than Wendy's workaround is answering "not known" to her own case ("what is the NPC doing
// while I sleep?"), which is untracked private life the director is licensed to colour. This drives one real call with the
// real DirectorPrompt and realistic grounding, prints the prompt and the reply, and fails only on no reply at all; the
// verdict (does it colour the private, or stonewall) is read from the printed answer. [Explicit], spends credit, like
// CostReplayLiveTests: CR_RUN_LIVE_LLM=1 and OPENROUTER_API_KEY, optional CR_DIRECTOR_MODEL (defaults to the prose model).
#region
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CalradiaRemembers.Logic.Perception;
using NpcMemoryService.Core.LlmClient.OpenRouter;
using NpcMemoryService.Core.Models;
using NUnit.Framework;
#endregion
namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class DirectorChannelLiveTests
   {
      [Explicit("Calls a real LLM and spends credit. Run deliberately: CR_RUN_LIVE_LLM=1 and OPENROUTER_API_KEY.")]
      [Test]
      public async Task GIVEN_wendys_own_question_WHEN_the_director_answers_THEN_it_colours_the_private_rather_than_stonewall()
      {
         if (Environment.GetEnvironmentVariable("CR_RUN_LIVE_LLM") != "1") Assert.Ignore("CR_RUN_LIVE_LLM is not 1: nothing is spent.");
         string key = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ?? "";
         if (string.IsNullOrWhiteSpace(key)) Assert.Ignore("No OPENROUTER_API_KEY.");

         string model = Environment.GetEnvironmentVariable("CR_DIRECTOR_MODEL");
         if (string.IsNullOrWhiteSpace(model)) model = "z-ai/glm-5.2";

         // A realistic scene: the player keeping watch at night over a captured ruler he is at war with. "What is she doing
         // while I sleep" is untracked private life (the game tracks the war and the place, not her quiet hours).
         var facts = new DirectorFacts {
            PlayerName = "Garreth",
            PartnerName = "Rhagaea",
            Question = "what is Rhagaea doing while I sleep?",
            Known = new[] {
               "Rhagaea is of the Pethros clan, of the realm of the Southern Empire.",
               "Rhagaea's side is at war with yours.",
               "This conversation is at the camp outside Lycaron."
            },
            RecentTalk = new[] {
               "Garreth: You should rest, your grace. The reckoning can wait till morning.",
               "Rhagaea: I have not slept a full night since Lycaron fell.",
               "Garreth: Then I will keep the watch myself. +I settle down by the fire+"
            }
         };

         string system = DirectorPrompt.System(facts);
         var config = new OpenRouterConfig {
            ApiKey = key, Model = model, ReasoningProvider = () => null, IsOpenRouterProvider = () => true,
            AppTitle = "Calradia Remembers (director live check)", TimeoutSecondsProvider = () => 180
         };
         var client = new OpenRouterClient(new HttpClient(), config);

         var request = new LlmRequest {
            SystemPrompt = system,
            Messages = new[] {new LlmMessage(MessageRole.User, facts.Question)},
            Parameters = new LlmParameters {MaxTokens = 1500, Creativity = 0.7f}
         };

         LlmResponse resp;
         using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(150)))
            resp = await client.CompleteAsync(request, cts.Token);

         TestContext.Out.WriteLine("=== MODEL: " + model + " ===");
         TestContext.Out.WriteLine("=== SYSTEM PROMPT ===");
         TestContext.Out.WriteLine(system);
         TestContext.Out.WriteLine("=== ANSWER (success=" + (resp?.IsSuccess == true) + ") ===");
         TestContext.Out.WriteLine("CONTENT: [" + (resp?.Content ?? "(null)") + "]");
         TestContext.Out.WriteLine("ERROR: [" + (resp?.ErrorMessage ?? "(null)") + "]");

         Assert.That(resp?.IsSuccess, Is.True, resp?.ErrorMessage ?? "no result");
         Assert.That(string.IsNullOrWhiteSpace(resp.Content), Is.False, "the director returned nothing");
      }
   }
}
