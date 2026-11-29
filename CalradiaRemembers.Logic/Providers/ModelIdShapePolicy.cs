// Code written by Gabriel Mailhot, 29/11/2026.
// AdaletNamluda55 (Discord, 29/11/2026, game in Turkish): "When I set the OpenRouter key in the Calradia Remembers
// settings, I get an error." The Test button said "The model 'Calradia Hatırlıyor' did not work: HTTP 401: User not
// found." His key was fine: he had typed the mod's own name into the PROSE model field, and OpenRouter answers an
// unknown id with a 401 that reads like a bad key. Only what is provably not a model id is refused here: a blank field,
// a name with spaces, and, on OpenRouter, an id without the "company/" part every OpenRouter id carries. A local server
// names its models freely ("llama3.1:8b"), so it is held only to the first two. A key pasted where the model goes
// ("sk-...") is named as a key on every provider, so it is never shown back in a popup the player may screenshot.

#region

using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Providers
{
   /// <summary>Why a model field cannot be a model id.</summary>
   public enum ModelIdProblem
   {
      /// <summary>It may be a model id (the provider is the judge).</summary>
      None,

      /// <summary>The field is blank.</summary>
      Empty,

      /// <summary>It holds a space: a name, a sentence, never an id.</summary>
      HasSpace,

      /// <summary>An OpenRouter id always reads "company/model"; this one has no slash.</summary>
      NoCompany,

      /// <summary>It reads like an API key ("sk-..."): it belongs in the key field, and must never be echoed.</summary>
      LooksLikeKey
   }

   /// <summary>Refuses only what cannot be a model id for the provider it goes to; anything else is left to the provider.</summary>
   public static class ModelIdShapePolicy
   {
      /// <summary>What is wrong with <paramref name="id" /> as a model id for <paramref name="kind" />, or None.</summary>
      public static ModelIdProblem Problem(ProviderKind kind, string id)
      {
         string trimmed = (id ?? "").Trim();
         if (trimmed.Length == 0) return ModelIdProblem.Empty;
         if (trimmed.StartsWith("sk-", System.StringComparison.OrdinalIgnoreCase)) return ModelIdProblem.LooksLikeKey;
         if (trimmed.Any(char.IsWhiteSpace)) return ModelIdProblem.HasSpace;
         if (kind == ProviderKind.OpenRouter && trimmed.IndexOf('/') <= 0) return ModelIdProblem.NoCompany;

         return ModelIdProblem.None;
      }
   }
}
