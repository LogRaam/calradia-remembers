// Code written by Gabriel Mailhot, 05/12/2026.
// A player's Test button on a Custom endpoint (screenshot, 05/12/2026): "Roleplay model 'deepseek-v4-pro' FAILED: HTTP 401:
// Authentication Fails, Your api key: ****46c3 is invalid", the same for "NSFW model 'x-ai/grok-4.20'", then our advice
// "Make sure the server is running, the URL includes /v1, and the model ids are correct." The server had answered: it was
// DeepSeek's own API refusing the key, so the advice sent him after the URL instead of the key. And his NSFW model was an
// OpenRouter id, which DeepSeek does not serve: it would have failed with a good key too. Gabriel (05/12/2026): "oui" to
// both fixes. This decides which advice the failed test gives, and when a failed model's id reads like another service's.

#region

using System;

#endregion

namespace CalradiaRemembers.Logic.Providers
{
   /// <summary>What the Custom endpoint test learned, read once every configured model was tried.</summary>
   public sealed class CustomTestFacts
   {
      /// <summary>The PROSE model's call failed.</summary>
      public bool RoleplayFailed { get; init; }

      /// <summary>The HTTP status of the PROSE model's failed call; null when no answer came (unreachable, timeout).</summary>
      public int? RoleplayStatus { get; init; }

      /// <summary>A distinct NSFW model was tried and its call failed.</summary>
      public bool NsfwFailed { get; init; }

      /// <summary>The HTTP status of the NSFW model's failed call; null when no answer came.</summary>
      public int? NsfwStatus { get; init; }
   }

   /// <summary>The advice a failed Custom endpoint test closes on.</summary>
   public enum CustomTestAdvice
   {
      /// <summary>The server, the /v1 path and the model ids: the shipped advice.</summary>
      General,

      /// <summary>The server answered and refused the key (401 or 403 on every failed call).</summary>
      KeyRefused
   }

   /// <summary>Chooses the advice of a failed Custom endpoint test, and flags an id that belongs to another service.</summary>
   public static class CustomTestAdvicePolicy
   {
      // First-party APIs whose own model ids never hold a slash: a "company/model" id sent there cannot be one of theirs.
      private static readonly string[] SlashlessHosts = {"api.deepseek.com", "api.openai.com", "api.x.ai", "api.mistral.ai", "api.anthropic.com"};

      // Services that name models "company/model" themselves: an id with a slash is theirs, never a stray.
      private static readonly string[] CompanySlashHosts = {"openrouter.ai", "nano-gpt.com"};

      /// <summary>KeyRefused when at least one call failed and every failed call was answered 401 or 403; General otherwise.</summary>
      public static CustomTestAdvice Advice(CustomTestFacts f)
      {
         if (f == null || (!f.RoleplayFailed && !f.NsfwFailed)) return CustomTestAdvice.General;

         bool rpRefused = !f.RoleplayFailed || IsAuth(f.RoleplayStatus);
         bool nsfwRefused = !f.NsfwFailed || IsAuth(f.NsfwStatus);

         return rpRefused && nsfwRefused ? CustomTestAdvice.KeyRefused : CustomTestAdvice.General;
      }

      /// <summary>
      ///   True when a model that FAILED reads like an id from another service ("x-ai/grok-4.20", OpenRouter's company/model
      ///   form) sent to an endpoint that would not serve it: always on a first-party API whose ids have no slash; on any other
      ///   remote server only when it answered "no such model" (400 or 404), since many of them name models with a slash too.
      ///   Never for OpenRouter or NanoGPT, nor for a local server, which names its models freely.
      /// </summary>
      public static bool LooksLikeAnotherServicesId(string modelId, string endpointUrl, int? status)
      {
         string id = (modelId ?? "").Trim();
         if (id.IndexOf('/') <= 0 || id.EndsWith("/", StringComparison.Ordinal)) return false;

         string host = Host(endpointUrl);
         if (host == null || IsLocal(host) || Matches(host, CompanySlashHosts)) return false;
         if (Matches(host, SlashlessHosts)) return true;

         return status == 400 || status == 404;
      }

      private static bool IsAuth(int? status) => status == 401 || status == 403;

      private static string Host(string url)
         => Uri.TryCreate((url ?? "").Trim(), UriKind.Absolute, out Uri uri) ? uri.Host.ToLowerInvariant() : null;

      private static bool IsLocal(string host)
         => host == "localhost" || host.StartsWith("127.", StringComparison.Ordinal) || host.StartsWith("192.168.", StringComparison.Ordinal)
            || host.StartsWith("10.", StringComparison.Ordinal) || host.EndsWith(".local", StringComparison.Ordinal);

      private static bool Matches(string host, string[] hosts)
      {
         foreach (string h in hosts)
            if (host == h || host.EndsWith("." + h, StringComparison.Ordinal)) return true;

         return false;
      }
   }
}
