// Code written by Gabriel Mailhot, 29/11/2026.
// The Providers (advanced) theme: the OpenRouter provider pins (MCM group OpenRouter) and the two wire settings of an
// OpenAI-Compatible endpoint (MCM group OpenAI-Compatible). Explanations from the hints and LlmServices, which reads them.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>Provider pins and fallbacks on OpenRouter, parameters and reasoning effort on an OpenAI-Compatible endpoint.</summary>
      public static OptionGuide Providers => new() {
         Id = "providers", Title = SetupText.ProvTitle, Intro = SetupText.ProvIntro,
         Options = new List<OptionSpec> {
            // source: hint | LlmServices.cs:668-673 (OpenRouter only; a Dramaturge with a model of its own goes unpinned)
            Text("ProviderPin", "Pin Providers (advanced)", SetupText.ProvProviderPin),
            // source: hint | ModelModePolicy.cs:195-201 (blank falls back to the pin above)
            Text("NsfwProviderPin", "Pin Providers (NSFW)", SetupText.ProvNsfwProviderPin),
            // source: hint
            Switch("AllowProviderFallbacks", "Allow provider fallbacks", SetupText.ProvAllowProviderFallbacks),
            // source: hint | LlmServices.cs:640-653 (OpenAI-Compatible only) | LlmParameterPolicy.cs:17-29, 55
            Choice("CustomParameterCompatibility", "Parameter Compatibility", SetupText.ProvCustomParameterCompatibility,
               Pick("CustomParameterCompatibility", "Auto", "Auto", SetupText.ProvCustomParameterCompatibilityAuto),
               Pick("CustomParameterCompatibility", "Standard", "Standard", SetupText.ProvCustomParameterCompatibilityStandard),
               Pick("CustomParameterCompatibility", "Reasoning", "Reasoning", SetupText.ProvCustomParameterCompatibilityReasoning)),
            // source: hint | LlmServices.cs:842-858 (OpenAI-Compatible only; OpenRouter and NanoGPT use their own reasoning settings)
            Choice("CustomReasoningEffort", "Reasoning Effort", SetupText.ProvCustomReasoningEffort,
               Pick("CustomReasoningEffort", "Default", "Default", SetupText.ProvCustomReasoningEffortDefault),
               Pick("CustomReasoningEffort", "Off", "Off", SetupText.ProvCustomReasoningEffortOff),
               Pick("CustomReasoningEffort", "Minimal", "Minimal", SetupText.ProvCustomReasoningEffortMinimal),
               Pick("CustomReasoningEffort", "Low", "Low", SetupText.ProvCustomReasoningEffortLow),
               Pick("CustomReasoningEffort", "Medium", "Medium", SetupText.ProvCustomReasoningEffortMedium),
               Pick("CustomReasoningEffort", "High", "High", SetupText.ProvCustomReasoningEffortHigh))
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Providers: title and button.</summary>
      public static readonly SetupLine ProvTitle = L("ProvTitle", "Providers (advanced) setup");

      /// <summary>Providers: the opening window.</summary>
      public static readonly SetupLine ProvIntro = L("ProvIntro",
         "This guide goes through advanced connection settings: which OpenRouter providers serve your model, and how requests are shaped for an " +
         "OpenAI-Compatible endpoint (a local server, say).\n\n" +
         "These are advanced. Most players never need them: leave them as they are unless replies are cut, refused, or rejected by your server.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Pin Providers (advanced).</summary>
      public static readonly SetupLine ProvProviderPin = L("ProvProviderPin",
         "Pin Providers names the OpenRouter providers your model must be served by, separated by commas. Blank (the default) lets OpenRouter choose. " +
         "It only matters on OpenRouter.\n\n" +
         "Why change it: some providers censor their own output, cutting replies mid-sentence. Pinning also " +
         "steadies prompt caching, which lowers cost: unpinned, OpenRouter may switch provider mid-session and the cache is lost. Leave it blank " +
         "unless you need it.");

      /// <summary>Pin Providers (NSFW).</summary>
      public static readonly SetupLine ProvNsfwProviderPin = L("ProvNsfwProviderPin",
         "Pin Providers (NSFW) is the same, for explicit scenes only. Blank (the default) reuses the pin above.\n\n" +
         "Why change it: to route explicit scenes to a different provider from ordinary talk, for example the cheapest routing for chat and an " +
         "uncensored provider for scenes.");

      /// <summary>Allow provider fallbacks.</summary>
      public static readonly SetupLine ProvAllowProviderFallbacks = L("ProvAllowProviderFallbacks",
         "Allow provider fallbacks only matters with providers pinned above. Off (the default) makes the pin a hard rule. On lets OpenRouter fall back " +
         "to other providers when yours are unavailable.\n\n" +
         "Why change it: turn it on if your pinned providers are sometimes down and you would rather get a reply from another than none.");

      /// <summary>Parameter Compatibility.</summary>
      public static readonly SetupLine ProvCustomParameterCompatibility = L("ProvCustomParameterCompatibility",
         "Parameter Compatibility chooses which sampling parameters are sent to an OpenAI-Compatible endpoint; it does nothing on OpenRouter or NanoGPT. " +
         "Auto detects OpenAI reasoning models (gpt-5, o1, o3, o4), which reject the classic max_tokens, and sends them max_completion_tokens with no " +
         "temperature.\n\n" +
         "Why change it: leave it on Auto unless your endpoint rejects a field. The default is Auto.");

      /// <summary>Parameter Compatibility: Auto.</summary>
      public static readonly SetupLine ProvCustomParameterCompatibilityAuto = L("ProvCustomParameterCompatibilityAuto", "(default) Decides from the model's name.");

      /// <summary>Parameter Compatibility: Standard.</summary>
      public static readonly SetupLine ProvCustomParameterCompatibilityStandard = L("ProvCustomParameterCompatibilityStandard", "Always max_tokens with a temperature.");

      /// <summary>Parameter Compatibility: Reasoning.</summary>
      public static readonly SetupLine ProvCustomParameterCompatibilityReasoning = L("ProvCustomParameterCompatibilityReasoning", "Always max_completion_tokens, no temperature.");

      /// <summary>Reasoning Effort.</summary>
      public static readonly SetupLine ProvCustomReasoningEffort = L("ProvCustomReasoningEffort",
         "Reasoning Effort sends reasoning_effort to a local or OpenAI-compatible endpoint. Default (the default) sends nothing. OpenRouter and NanoGPT " +
         "use their own reasoning settings instead.\n\n" +
         "Why change it: set Off if a reasoning model spends the whole reply budget thinking and stalls. Some servers (vLLM) ignore it; Verbose " +
         "Logging shows what was sent.");

      /// <summary>Reasoning Effort: Default.</summary>
      public static readonly SetupLine ProvCustomReasoningEffortDefault = L("ProvCustomReasoningEffortDefault", "(default) Sends nothing: the server decides.");

      /// <summary>Reasoning Effort: Off.</summary>
      public static readonly SetupLine ProvCustomReasoningEffortOff = L("ProvCustomReasoningEffortOff", "For a reasoning model that thinks until it stalls.");

      /// <summary>Reasoning Effort: Minimal.</summary>
      public static readonly SetupLine ProvCustomReasoningEffortMinimal = L("ProvCustomReasoningEffortMinimal", "Asks for minimal thinking.");

      /// <summary>Reasoning Effort: Low.</summary>
      public static readonly SetupLine ProvCustomReasoningEffortLow = L("ProvCustomReasoningEffortLow", "Asks for low effort.");

      /// <summary>Reasoning Effort: Medium.</summary>
      public static readonly SetupLine ProvCustomReasoningEffortMedium = L("ProvCustomReasoningEffortMedium", "Asks for medium effort.");

      /// <summary>Reasoning Effort: High.</summary>
      public static readonly SetupLine ProvCustomReasoningEffortHigh = L("ProvCustomReasoningEffortHigh", "Asks for high effort.");
   }
}
