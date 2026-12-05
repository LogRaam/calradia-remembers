// Code written by Gabriel Mailhot, 20/06/2026.

#region

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Providers;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

#endregion

namespace CalradiaRemembers.Services
{
   /// <summary>
   ///   Backs the MCM "Test Connection" buttons. Resolves the current key for a provider
   ///   (MCM field, else the provider's env var — mirroring runtime) and probes a
   ///   lightweight endpoint, reporting the result in a popup. Self-contained so it works
   ///   from the main-menu options screen, before any campaign is loaded.
   /// </summary>
   public static class ApiKeyTester
   {
      private const string NanoGptEnvVar = "NANOGPT_API_KEY";
      private const string NanoGptModelsUrl = "https://nano-gpt.com/api/v1/models";

      // OpenRouter exposes a dedicated key-introspection endpoint; NanoGPT does not, so we
      // list models — both are GET + Bearer and spend no completion tokens.
      private const string OpenRouterAuthUrl = "https://openrouter.ai/api/v1/auth/key";
      private const string OpenRouterChatUrl = "https://openrouter.ai/api/v1/chat/completions";
      private const string OpenRouterEnvVar = "OPENROUTER_API_KEY";

      private static readonly HttpClient Http = new() {Timeout = TimeSpan.FromSeconds(20)};

      // The context probe reads thousands of tokens, which a local model on a CPU may take a minute to read: it runs on
      // its own client, bounded by the player's LLM Response Timeout instead of the 20 seconds a key check gets.
      private static readonly HttpClient ProbeHttp = new() {Timeout = System.Threading.Timeout.InfiniteTimeSpan};
      private static bool _running;

      /// <summary>
      ///   Tests OpenRouter end-to-end: the key (MCM field → OPENROUTER_API_KEY env var) AND
      ///   every configured model (roleplay, plus the NSFW model when set), via one-token
      ///   completions. A bad model id is the most common silent misconfiguration, so its
      ///   error is surfaced verbatim.
      /// </summary>
      public static void Run()
      {
         ModLog.Info("[API TEST] OpenRouter test clicked.");
         _ = RunOpenRouterAsync();
      }

      /// <summary>
      ///   Tests a custom OpenAI-compatible endpoint by sending a one-token completion.
      ///   The key is optional — blank = keyless server (LM Studio / Ollama default).
      /// </summary>
      public static void RunCustom()
      {
         ModLog.Info("[API TEST] endpoint test clicked.");
         _ = RunCustomAsync();
      }

      /// <summary>Tests the NanoGPT key (MCM field → NANOGPT_API_KEY env var).</summary>
      public static void RunNanoGpt()
      {
         ModLog.Info("[API TEST] NanoGPT test clicked.");
         Probe("NanoGPT", NanoGptModelsUrl, ResolveKey(CrSettings.Instance?.NanoGptApiKey, NanoGptEnvVar),
            "nano-gpt.com");
      }

      #region private

      /// <summary>
      ///   Pulls the human-readable message out of an OpenRouter error body
      ///   (<c>{"error":{"message":"..."}}</c>) without taking a JSON dependency.
      ///   Falls back to a trimmed raw body.
      /// </summary>
      private static string ExtractError(string body, int code)
      {
         if (string.IsNullOrWhiteSpace(body)) return $"HTTP {code}.";

         const string marker = "\"message\"";
         int i = body.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

         if (i < 0) return $"HTTP {code}: {(body.Length > 200 ? body.Substring(0, 200) + "…" : body)}";
         int colon = body.IndexOf(':', i + marker.Length);
         int q1 = colon >= 0
            ? body.IndexOf('"', colon + 1)
            : -1;
         int q2 = q1 >= 0
            ? body.IndexOf('"', q1 + 1)
            : -1;

         if (q1 >= 0 && q2 > q1) return $"HTTP {code}: {body.Substring(q1 + 1, q2 - q1 - 1)}";

         return $"HTTP {code}: {(body.Length > 200 ? body.Substring(0, 200) + "…" : body)}";
      }

      private static string JsonEscape(string s)
         => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

      private static void Probe(string provider, string url, string key, string keyPage)
      {
         if (_running) return;

         if (string.IsNullOrWhiteSpace(key))
         {
            ShowResult(CrText.T("{=CR_APIKEY_NoKey}No API key"),
               CrText.T("{=CR_APIKEY_PasteProviderKey}Paste your {PROVIDER} key in the field above first.", ("PROVIDER", provider)));

            return;
         }

         _running = true;
         MBInformationManager.AddQuickInformation(CrText.Of("{=CR_APIKEY_TestingProvider}Testing {PROVIDER} connection...", ("PROVIDER", provider)));
         _ = TestAsync(provider, url, key, keyPage);
      }

      private static string ResolveKey(string mcmValue, string envVar)
      {
         if (!string.IsNullOrWhiteSpace(mcmValue)) return mcmValue.Trim();

         return Environment.GetEnvironmentVariable(envVar);
      }

      private static async Task RunCustomAsync()
      {
         if (_running) return;

         string url = CrSettings.Instance?.CustomEndpointUrl?.Trim();
         if (string.IsNullOrWhiteSpace(url))
         {
            ShowResult(CrText.T("{=CR_APIKEY_NoEndpointUrl}No endpoint URL"),
               CrText.T("{=CR_APIKEY_PasteServerUrl}Paste the server URL in the Endpoint URL field first (e.g. http://localhost:1234/v1)."));

            return;
         }

         string model = CrSettings.Instance?.Model?.Trim();
         if (string.IsNullOrWhiteSpace(model) || model == Services.LlmServices.DefaultModel)
         {
            ShowResult(CrText.T("{=CR_APIKEY_NoModel}No model"),
               CrText.T("{=CR_APIKEY_EnterServerModel}Enter your server's model id in the PROSE model field of the Mode & Models section first."));

            return;
         }

         string notAnId = NotAModelId(ProviderKind.OpenAiCompatible, model, true);
         if (notAnId != null)
         {
            ShowResult(CrText.T("{=CR_APIKEY_NotModelId}Not a model id"), notAnId);

            return;
         }

         string key = CrSettings.Instance?.CustomApiKey?.Trim(); // blank is valid — keyless server

         _running = true;
         MBInformationManager.AddQuickInformation(CrText.Of("{=CR_APIKEY_TestingCustom}Testing custom endpoint..."));

         string title,
                body;
         try
         {
            string chatUrl = url.TrimEnd('/') + "/chat/completions";
            // Each failed model's HTTP status, so the advice can tell a refused key from a wrong URL or id (CustomTestAdvicePolicy).
            var failedStatus = new Dictionary<string, int?>(StringComparer.Ordinal);
            (title, body) = await TestConfiguredModelsAsync(
               async m =>
               {
                  (bool ok, string err, int? status) = await TestCustomChatAsync(chatUrl, key, m).ConfigureAwait(false);
                  if (!ok) failedStatus[m] = status;

                  return (ok, err);
               },
               model,
               CrText.T("{=CR_APIKEY_EndpointReachable}Your endpoint is reachable"),
               () => CustomAdvice(url, model, failedStatus)).ConfigureAwait(false);

            int window = ModSettings.LocalContextTokens;
            if (title == CrText.T("{=CR_APIKEY_ConnectionOk}Connection OK") && ContextLengthPolicy.ShouldProbe(url, window))
               (title, body) = await ProbeContextAsync(chatUrl, key, model, window, body).ConfigureAwait(false);
         }
         catch (Exception ex)
         {
            title = CrText.T("{=CR_APIKEY_ConnectionError}Connection error");
            body = CrText.T("{=CR_APIKEY_CouldNotReachEndpoint}Could not reach the endpoint: {ERROR}", ("ERROR", ex.Message));
         }
         finally
         {
            _running = false;
         }

         ShowResult(title, body);
      }

      /// <summary>
      ///   One-token-tests every configured model: the roleplay model, then the NSFW model when
      ///   it is set and different (sekiz5's translation, 07/11/2026, found the hint naming a 'consensual model' the
      ///   menu no longer shows: that hidden legacy field now only feeds the NSFW model's fallback, so the NSFW
      ///   model as scenes resolve it is what gets tested). Two model fields are two chances at a typo, and an explicit id
      ///   that only fails when a scene flips the mode is the worst place to find out — so the
      ///   Test button exercises both up front. Returns the popup title and body.
      /// </summary>
      /// <summary>
      ///   After the one-word test passed, sends one request of CR's real size (YubYub02, 24/11/2026: the button said
      ///   "ready to play" and every message in the game failed at once, refused by a model loaded with a short
      ///   context). Returns the popup title and body: the OK body with the size it held, or the context advice.
      /// </summary>
      private static async Task<(string title, string body)> ProbeContextAsync(string chatUrl, string key, string model, int window, string okBody)
      {
         int tokens = ContextLengthPolicy.ProbeTokens(window);
         MBInformationManager.AddQuickInformation(CrText.Of("{=CR_APIKEY_TestingContext}Testing a request of about {TOKENS} tokens...", ("TOKENS", tokens)));

         LlmWireParameters shape = LlmParameterPolicy.Resolve(model, ModSettings.CustomParameterCompatibility);
         string tokenKey = shape.UseMaxCompletionTokens ? "max_completion_tokens" : "max_tokens";
         string text = ContextLengthPolicy.Filler(tokens) + "Reply with the word OK.";
         string payload = "{\"model\":\"" + JsonEscape(model) + "\",\"messages\":[{\"role\":\"user\",\"content\":\"" + JsonEscape(text) + "\"}],\"" + tokenKey + "\":1}";
         int timeoutSeconds = Math.Max(30, ModSettings.LlmResponseTimeoutSeconds);

         try
         {
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds)))
            using (var req = new HttpRequestMessage(HttpMethod.Post, chatUrl))
            {
               if (!string.IsNullOrWhiteSpace(key))
                  req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
               req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
               using (HttpResponseMessage resp = await ProbeHttp.SendAsync(req, cts.Token).ConfigureAwait(false))
               {
                  string respBody = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                  ModLog.Info($"[API TEST] context probe of ~{tokens} tokens: HTTP {(int) resp.StatusCode}.");

                  if (resp.IsSuccessStatusCode)
                  {
                     string connectionOk = CrText.T("{=CR_APIKEY_ConnectionOk}Connection OK");

                     return window > 0
                        ? (connectionOk, CrText.T("{=CR_APIKEY_ContextRead}{OKBODY}\n\nIt also read a request of about {TOKENS} tokens.", ("OKBODY", okBody), ("TOKENS", tokens)))
                        : (connectionOk, CrText.T("{=CR_APIKEY_ContextReadDeclare}{OKBODY}\n\nIt also read a request of about {TOKENS} tokens. Set 'Local model context (tokens)' below to the context length your server loads the model with, so CR fits each request to it.", ("OKBODY", okBody), ("TOKENS", tokens)));
                  }

                  string err = ExtractError(respBody, (int) resp.StatusCode);
                  string advice = ContextLengthPolicy.ExplainOverflow(respBody, window) ?? ContextLengthPolicy.ExplainOverflow(err, window);

                  return (CrText.T("{=CR_APIKEY_ContextTooShort}Context too short"),
                     advice == null
                        ? CrText.T("{=CR_APIKEY_ContextRefused}The model answered a one-word test, but refused a request of about {TOKENS} tokens, the size of a turn in the game:\n\n{ERROR}", ("TOKENS", tokens), ("ERROR", err))
                        : CrText.T("{=CR_APIKEY_ContextRefusedAdvice}The model answered a one-word test, but refused a request of about {TOKENS} tokens, the size of a turn in the game:\n\n{ERROR}\n\n{ADVICE}", ("TOKENS", tokens), ("ERROR", err), ("ADVICE", advice)));
               }
            }
         }
         catch (OperationCanceledException)
         {
            return (CrText.T("{=CR_APIKEY_ConnectionSlow}Connection OK, but slow"),
               CrText.T("{=CR_APIKEY_ContextSlow}{OKBODY}\n\nBut a request of about {TOKENS} tokens got no answer within {SECONDS}s. Raise 'LLM Response Timeout', try a smaller model or turn on 'Compact prompt for small models'.",
                  ("OKBODY", okBody), ("TOKENS", tokens), ("SECONDS", timeoutSeconds)));
         }
         catch (Exception ex)
         {
            return (CrText.T("{=CR_APIKEY_ContextTestFailed}Context test failed"),
               CrText.T("{=CR_APIKEY_ContextFailed}{OKBODY}\n\nBut a request of about {TOKENS} tokens failed: {ERROR}", ("OKBODY", okBody), ("TOKENS", tokens), ("ERROR", ex.Message)));
         }
      }

      private static async Task<(string title, string body)> TestConfiguredModelsAsync(
         Func<string, Task<(bool ok, string err)>> testModel,
         string roleplayModel,
         string successPrefix,
         Func<string> failureAdvice)
      {
         (bool rpOk, string rpErr) = await testModel(roleplayModel).ConfigureAwait(false);

         string consensualModel = ModSettings.CncModel;
         bool hasDistinctConsensual = consensualModel.Length > 0 && !string.Equals(consensualModel, roleplayModel, StringComparison.Ordinal);

         if (!hasDistinctConsensual)
         {
            return rpOk
               ? (CrText.T("{=CR_APIKEY_ConnectionOk}Connection OK"),
                  consensualModel.Length > 0
                     ? CrText.T("{=CR_APIKEY_ModelRespondedCovered}{PREFIX} and the model '{MODEL}' responded. The NSFW model is the same id, so it is covered. You're ready to play.", ("PREFIX", successPrefix), ("MODEL", roleplayModel))
                     : CrText.T("{=CR_APIKEY_ModelResponded}{PREFIX} and the model '{MODEL}' responded. You're ready to play.", ("PREFIX", successPrefix), ("MODEL", roleplayModel)))
               : (CrText.T("{=CR_APIKEY_ModelTestFailed}Model test failed"),
                  CrText.T("{=CR_APIKEY_ModelDidNotWork}The model '{MODEL}' did not work:\n\n{ERROR}\n\n{ADVICE}", ("MODEL", roleplayModel), ("ERROR", rpErr), ("ADVICE", failureAdvice())));
         }

         (bool consensualOk, string consensualErr) = await testModel(consensualModel).ConfigureAwait(false);

         if (rpOk && consensualOk)
            return (CrText.T("{=CR_APIKEY_ConnectionOk}Connection OK"),
               CrText.T("{=CR_APIKEY_BothModelsResponded}{PREFIX}. Roleplay model '{MODEL}' responded. NSFW model '{NSFW}' responded. You're ready to play.",
                  ("PREFIX", successPrefix), ("MODEL", roleplayModel), ("NSFW", consensualModel)));

         var sb = new StringBuilder();
         sb.Append(rpOk
            ? CrText.T("{=CR_APIKEY_RoleplayOk}Roleplay model '{MODEL}': OK.", ("MODEL", roleplayModel))
            : CrText.T("{=CR_APIKEY_RoleplayFailed}Roleplay model '{MODEL}' FAILED:\n{ERROR}", ("MODEL", roleplayModel), ("ERROR", rpErr))).Append('\n');
         sb.Append(consensualOk
            ? CrText.T("{=CR_APIKEY_NsfwOk}NSFW model '{MODEL}': OK.", ("MODEL", consensualModel))
            : CrText.T("{=CR_APIKEY_NsfwFailed}NSFW model '{MODEL}' FAILED:\n{ERROR}", ("MODEL", consensualModel), ("ERROR", consensualErr))).Append('\n');
         sb.Append('\n').Append(failureAdvice());

         return (CrText.T("{=CR_APIKEY_ModelTestFailed}Model test failed"), sb.ToString());
      }

      /// <summary>
      ///   Two-stage OpenRouter test: key introspection (clean 401 separation), then a
      ///   one-token completion against the chosen model so an invalid model id is caught
      ///   and reported with the provider's own error text.
      /// </summary>
      private static async Task RunOpenRouterAsync()
      {
         if (_running) return;

         string key = ResolveKey(CrSettings.Instance?.ApiKey, OpenRouterEnvVar);
         if (string.IsNullOrWhiteSpace(key))
         {
            ShowResult(CrText.T("{=CR_APIKEY_NoKey}No API key"),
               CrText.T("{=CR_APIKEY_PasteOpenRouterKey}Paste your OpenRouter key in the field above first."));

            return;
         }

         string model = CrSettings.Instance?.Model?.Trim();
         if (string.IsNullOrWhiteSpace(model))
         {
            ShowResult(CrText.T("{=CR_APIKEY_NoModel}No model"),
               CrText.T("{=CR_APIKEY_EnterOpenRouterModel}Enter an OpenRouter model id in the Model field first (e.g. x-ai/grok-4.20)."));

            return;
         }

         // AdaletNamluda55 (29/11/2026): the mod's name in the model field came back as "HTTP 401: User not found", read as a bad key.
         // The NSFW model is judged by OpenRouter's rules only when its role goes to OpenRouter (a local NSFW model has no slash).
         ProviderKind nsfwKind = ProviderRolePolicy.ResolveRoleKind(CrSettings.Instance?.CncProvider?.SelectedValue,
                                                                    ProviderRolePolicy.ParseKind(CrSettings.Instance?.Provider?.SelectedValue, ProviderKind.OpenRouter));
         string notAnId = NotAModelId(ProviderKind.OpenRouter, model, true) ?? NotAModelId(nsfwKind, ModSettings.CncModel, false);
         if (notAnId != null)
         {
            ShowResult(CrText.T("{=CR_APIKEY_NotModelId}Not a model id"), notAnId);

            return;
         }

         _running = true;
         MBInformationManager.AddQuickInformation(CrText.Of("{=CR_APIKEY_TestingOpenRouter}Testing OpenRouter connection..."));

         string title,
                body;
         try
         {
            // Stage 1 — key introspection: separates a bad key (401) from a bad model.
            using (var req = new HttpRequestMessage(HttpMethod.Get, OpenRouterAuthUrl))
            {
               req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
               using (HttpResponseMessage resp = await Http.SendAsync(req).ConfigureAwait(false))
               {
                  if (!resp.IsSuccessStatusCode)
                  {
                     var code = (int) resp.StatusCode;
                     ShowResult(CrText.T("{=CR_APIKEY_ConnectionFailed}Connection failed"), code == 401
                        ? CrText.T("{=CR_APIKEY_KeyRejectedOpenRouter}Key rejected (401). It may be wrong, disabled, or revoked. Check it at openrouter.ai/keys.")
                        : CrText.T("{=CR_APIKEY_OpenRouterHttp}OpenRouter returned HTTP {CODE}. Check your key and your account credits.", ("CODE", code)));

                     return;
                  }
               }
            }

            // Stage 2 — a one-token completion per configured model (roleplay, then NSFW when
            // set) confirms the ids actually work before a scene depends on them.
            // The SAME routing the chat sends (Windmolen, 29/09/2026: this test passed with no pin while every chat
            // failed on his pin). The roleplay model rides the roleplay pin; another model the NSFW pin, or the
            // roleplay pin when that is blank, as ModelModePolicy resolves it at runtime.
            string prosePin = ModSettings.OpenRouterProviderPin;
            string nsfwPin = string.IsNullOrWhiteSpace(ModSettings.OpenRouterNsfwProviderPin) ? prosePin : ModSettings.OpenRouterNsfwProviderPin;
            (title, body) = await TestConfiguredModelsAsync(
               m => TestOpenRouterModelAsync(key, m, string.Equals(m, model, StringComparison.Ordinal) ? prosePin : nsfwPin),
               model,
               CrText.T("{=CR_APIKEY_OpenRouterKeyValid}Your OpenRouter key is valid"),
               () => CrText.T("{=CR_APIKEY_OpenRouterAdvice}Your key is valid; check the exact ids at openrouter.ai/models.")).ConfigureAwait(false);
         }
         catch (Exception ex)
         {
            title = CrText.T("{=CR_APIKEY_ConnectionError}Connection error");
            body = CrText.T("{=CR_APIKEY_CouldNotReachOpenRouter}Could not reach OpenRouter: {ERROR}", ("ERROR", ex.Message));
         }
         finally
         {
            _running = false;
         }

         ShowResult(title, body);
      }

      /// <summary>Why a model field cannot hold a model id (ModelIdShapePolicy), in words, or null. A blank NSFW field is fine.</summary>
      private static string NotAModelId(ProviderKind kind, string id, bool isProseField)
      {
         if (string.IsNullOrWhiteSpace(id) && !isProseField) return null;

         string field = isProseField
            ? CrText.T("{=CR_APIKEY_FieldProse}PROSE model")
            : CrText.T("{=CR_APIKEY_FieldNsfw}NSFW model");

         return ModelIdShapePolicy.Problem(kind, id) switch {
            // Never echoed: the player may post this popup, and the log, on Discord.
            ModelIdProblem.LooksLikeKey => CrText.T("{=CR_APIKEY_LooksLikeKey}The {FIELD} field holds what looks like an API key. A key goes in the key field of its provider, never in a model field: move it there, and type the model's id here (on OpenRouter: copy it from openrouter.ai/models, it reads company/model-name). If this key was ever shown in a screenshot, delete it at your provider and make a new one.",
                                                    ("FIELD", field)),
            ModelIdProblem.HasSpace => CrText.T("{=CR_APIKEY_HasSpace}The {FIELD} field holds '{ID}', which is not a model id: a model id has no spaces. Your key was not tested. Copy the id from the model's page (on OpenRouter: openrouter.ai/models, it reads company/model-name), or use Connection setup in Wizards, at the top of the menu.",
                                                ("FIELD", field), ("ID", id.Trim())),
            ModelIdProblem.NoCompany => CrText.T("{=CR_APIKEY_NoCompany}The {FIELD} field holds '{ID}', which is not an OpenRouter id: an OpenRouter id reads company/model-name, for example deepseek/deepseek-v4.1-flash. Your key was not tested. Copy the id from the model's page on openrouter.ai/models.",
                                                 ("FIELD", field), ("ID", id.Trim())),
            _ => null
         };
      }

      private static void ShowResult(string title, string body)
      {
         // The button leaves no other trace: "the Test button no longer works" (Gabriel, 19/10/2026) is answered by
         // this line, or by its absence.
         ModLog.Info($"[API TEST] {title}: {body}");
         try
         {
            InformationManager.ShowInquiry(new InquiryData(
               title, body, true, false, CrText.T("{=CR_COMMON_Ok}OK"), null, null, null));
         }
         catch (Exception ex)
         {
            ModLog.Error($"[API TEST] result popup failed: {ex.Message}");
            try { MBInformationManager.AddQuickInformation(new TextObject($"{title}: {body}")); }
            catch
            {
               /* last resort — nothing more we can do */
            }
         }
      }

      private static async Task TestAsync(string provider, string url, string key, string keyPage)
      {
         string title,
                body;
         try
         {
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
               req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
               using (HttpResponseMessage resp = await Http.SendAsync(req).ConfigureAwait(false))
               {
                  if (resp.IsSuccessStatusCode)
                  {
                     title = CrText.T("{=CR_APIKEY_ConnectionOk}Connection OK");
                     body = CrText.T("{=CR_APIKEY_KeyValid}Your {PROVIDER} API key is valid. You're ready to play.", ("PROVIDER", provider));
                  }
                  else
                  {
                     var code = (int) resp.StatusCode;
                     title = CrText.T("{=CR_APIKEY_ConnectionFailed}Connection failed");
                     body = code == 401
                        ? CrText.T("{=CR_APIKEY_KeyRejected}Key rejected (401). It may be wrong, disabled, or revoked. Check it at {KEYPAGE}.", ("KEYPAGE", keyPage))
                        : CrText.T("{=CR_APIKEY_ProviderHttp}{PROVIDER} returned HTTP {CODE}. Check your key and your account credits.", ("PROVIDER", provider), ("CODE", code));
                  }
               }
            }
         }
         catch (Exception ex)
         {
            title = CrText.T("{=CR_APIKEY_ConnectionError}Connection error");
            body = CrText.T("{=CR_APIKEY_CouldNotReachProvider}Could not reach {PROVIDER}: {ERROR}", ("PROVIDER", provider), ("ERROR", ex.Message));
         }
         finally
         {
            _running = false;
         }

         ShowResult(title, body);
      }

      // The closing advice of a failed Custom test: the key when the server refused it, the shipped advice otherwise, and a
      // line for each failed model whose id belongs to another service (a player on DeepSeek's own API, 05/12/2026).
      private static string CustomAdvice(string url, string proseModel, Dictionary<string, int?> failedStatus)
      {
         string nsfw = ModSettings.CncModel;
         bool distinctNsfw = nsfw.Length > 0 && !string.Equals(nsfw, proseModel, StringComparison.Ordinal);
         failedStatus.TryGetValue(proseModel, out int? rpStatus);
         int? nsfwStatus = null;
         bool nsfwFailed = distinctNsfw && failedStatus.TryGetValue(nsfw, out nsfwStatus);

         var sb = new StringBuilder(CustomTestAdvicePolicy.Advice(new CustomTestFacts {
            RoleplayFailed = failedStatus.ContainsKey(proseModel), RoleplayStatus = rpStatus, NsfwFailed = nsfwFailed, NsfwStatus = nsfwStatus
         }) == CustomTestAdvice.KeyRefused
            ? CrText.T("{=CR_APIKEY_CustomKeyRefused}The server answered but refused the API key. Use a key made on that server's own site: an OpenRouter key does not work on DeepSeek, and the reverse. Check it was copied whole, with no space.")
            : CrText.T("{=CR_APIKEY_CustomAdvice}Make sure the server is running, the URL includes /v1, and the model ids are correct."));

         foreach (KeyValuePair<string, int?> failed in failedStatus)
            if (CustomTestAdvicePolicy.LooksLikeAnotherServicesId(failed.Key, url, failed.Value))
               sb.Append("\n\n").Append(CrText.T("{=CR_APIKEY_OtherServiceId}'{ID}' reads like an OpenRouter id (company/model-name). This server may not serve it: use a model id from your server's own list.",
                  ("ID", failed.Key)));

         return sb.ToString();
      }

      private static async Task<(bool ok, string err, int? status)> TestCustomChatAsync(string chatUrl, string key, string model)
      {
         // Mirror the runtime parameter policy so the test exercises the same wire shape: an OpenAI reasoning
         // model (gpt-5*, o1/o3/o4*) rejects "max_tokens", which is the exact 400 a player saw on this button.
         LlmWireParameters shape = LlmParameterPolicy.Resolve(model, ModSettings.CustomParameterCompatibility);
         string tokenKey = shape.UseMaxCompletionTokens ? "max_completion_tokens" : "max_tokens";
         string payload = "{\"model\":\"" + JsonEscape(model) + "\",\"messages\":[{\"role\":\"user\",\"content\":\"ping\"}],\"" + tokenKey + "\":1}";

         using (var req = new HttpRequestMessage(HttpMethod.Post, chatUrl))
         {
            if (!string.IsNullOrWhiteSpace(key))
               req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            using (HttpResponseMessage resp = await Http.SendAsync(req).ConfigureAwait(false))
            {
               string respBody = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

               return resp.IsSuccessStatusCode
                  ? (true, null, null)
                  : (false, ExtractError(respBody, (int) resp.StatusCode), (int) resp.StatusCode);
            }
         }
      }

      private static async Task<(bool ok, string err)> TestOpenRouterModelAsync(string key, string model, string pin)
      {
         bool fallbacks = ModSettings.AllowOpenRouterProviderFallbacks;
         string payload = "{\"model\":\"" + JsonEscape(model) + "\",\"messages\":[{\"role\":\"user\",\"content\":\"ping\"}],\"max_tokens\":1"
                          + ProviderPinFailurePolicy.RoutingJson(pin, fallbacks) + "}";

         using (var req = new HttpRequestMessage(HttpMethod.Post, OpenRouterChatUrl))
         {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            using (HttpResponseMessage resp = await Http.SendAsync(req).ConfigureAwait(false))
            {
               string respBody = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

               if (resp.IsSuccessStatusCode) return (true, null);

               string err = ExtractError(respBody, (int) resp.StatusCode);

               return (false, ProviderPinFailurePolicy.Explain(respBody, !string.IsNullOrWhiteSpace(pin), fallbacks) ?? err);
            }
         }
      }

      #endregion
   }
}