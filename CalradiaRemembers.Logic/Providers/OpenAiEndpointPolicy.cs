// Code written by Gabriel Mailhot, 17/08/2026.
// 03/12/2026: WithApiPath (LICH.ab, LM Studio at http://127.0.0.1:1234 with no /v1: every call refused in 57 ms).

#region

using System;

#endregion

namespace CalradiaRemembers.Logic.Providers
{
    /// <summary>
    ///   Resolves which OpenAI-Compatible endpoint URL a service role should call. Phase 2 lets each role (prose,
    ///   NSFW, interpreter) pick the OpenAI-Compatible provider, but a single shared endpoint sent every such role
    ///   to the same local server. A player running two machines (one model each) wants to split the roles across
    ///   two servers, so a role may carry its OWN endpoint override; blank means "use the shared endpoint". Pure so
    ///   the fallback and trimming rules are the same everywhere the endpoint is resolved.
    /// </summary>
    public static class OpenAiEndpointPolicy
    {
        /// <summary>
        ///   The endpoint a role should use: its own <paramref name="roleOverride" /> when set (non-blank), else the
        ///   <paramref name="sharedEndpoint" />. Both are trimmed; a whitespace-only value counts as unset, and the
        ///   result is trimmed so a stray space never corrupts the URL.
        /// </summary>
        public static string Resolve(string sharedEndpoint, string roleOverride)
        {
            if (!string.IsNullOrWhiteSpace(roleOverride)) return WithApiPath(roleOverride);

            return WithApiPath(sharedEndpoint);
        }

        /// <summary>
        ///   The address with <c>/v1</c> added when it has no path at all (<c>http://127.0.0.1:1234</c>). Every
        ///   OpenAI-compatible server (LM Studio, Ollama, llama.cpp, vLLM) answers under <c>/v1</c>, and the client
        ///   adds only <c>/chat/completions</c>: a bare host and port can never be right, and LM Studio answers it with
        ///   HTTP 200 and an error body, so the player saw "no message content" (LICH.ab, Discord 03/12/2026). An
        ///   address with any path of its own is kept as written (a proxy may serve another one). Trimmed; blank stays
        ///   empty; text that is not an http(s) address is returned trimmed, untouched.
        /// </summary>
        public static string WithApiPath(string endpoint)
        {
            string trimmed = endpoint?.Trim() ?? string.Empty;
            if (trimmed.Length == 0) return trimmed;
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri uri)) return trimmed;
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return trimmed;
            if (uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0) return trimmed;

            return trimmed.TrimEnd('/') + "/v1";
        }
    }
}
