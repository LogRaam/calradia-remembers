// Code written by Gabriel Mailhot, 29/11/2026.
// The MCM fields the two setup guides read and write (Gabriel, 29/11/2026: "le wizard complet avec le choix de toutes
// les options concernées"), each named by the MCM id and English label it carries in CrSettings, so the summary shows
// the name the player sees in the menu and a translation of the menu translates it too. Values are kept as the text
// the settings hold (provider values, "(default)", McmChoice values, "true"/"false", numbers); the glue converts.
// SetupFieldsTests checks every id and label against CrSettings.cs.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   /// <summary>A setting a setup guide may write.</summary>
   public enum SetupField
   {
      /// <summary>Roleplay / Prose provider.</summary>
      ProseProvider,

      /// <summary>PROSE model.</summary>
      ProseModel,

      /// <summary>OpenRouter API Key.</summary>
      OpenRouterKey,

      /// <summary>NanoGPT API Key.</summary>
      NanoGptKey,

      /// <summary>Endpoint URL (Prose / shared).</summary>
      LocalUrl,

      /// <summary>API Key (optional), the local server's.</summary>
      LocalKey,

      /// <summary>Local model context (tokens).</summary>
      LocalContext,

      /// <summary>Compact prompt for small models.</summary>
      Compact,

      /// <summary>Interpret provider.</summary>
      InterpretProvider,

      /// <summary>Interpret model.</summary>
      InterpretModel,

      /// <summary>Endpoint URL (Interpret).</summary>
      InterpretUrl,

      /// <summary>API Key (Interpret).</summary>
      InterpretKey,

      /// <summary>NSFW provider.</summary>
      NsfwProvider,

      /// <summary>NSFW model.</summary>
      NsfwModel,

      /// <summary>Endpoint URL (NSFW).</summary>
      NsfwUrl,

      /// <summary>API Key (NSFW).</summary>
      NsfwKey,

      /// <summary>Background provider.</summary>
      BackgroundProvider,

      /// <summary>Background model.</summary>
      BackgroundModel,

      /// <summary>Endpoint URL (Background).</summary>
      BackgroundUrl,

      /// <summary>API Key (Background).</summary>
      BackgroundKey,

      /// <summary>Dramaturge provider.</summary>
      DramaturgeProvider,

      /// <summary>Dramaturge model.</summary>
      DramaturgeModel,

      /// <summary>Endpoint URL (Dramaturge).</summary>
      DramaturgeUrl,

      /// <summary>API Key (Dramaturge).</summary>
      DramaturgeKey,

      /// <summary>Chat Composition.</summary>
      Composition,

      /// <summary>Reasoning Effort (PROSE).</summary>
      ReasoningEffort,

      /// <summary>Reasoning Effort (NSFW).</summary>
      NsfwReasoningEffort,

      /// <summary>Composed opening scene.</summary>
      ComposedOpening,

      /// <summary>Characters Set The Scene (the composed opening needs it).</summary>
      CharactersSetTheScene,

      /// <summary>Scene Narration (the composed opening needs it).</summary>
      SceneNarration,

      /// <summary>Lasting memory of meetings.</summary>
      MeetingMemory,

      /// <summary>Deeper characters.</summary>
      GeneratedDepth,

      /// <summary>Narrative style.</summary>
      NarrativeStyle
   }

   /// <summary>A role other than the prose one.</summary>
   public enum SetupRole
   {
      /// <summary>Reads what was done.</summary>
      Interpret,

      /// <summary>Explicit content.</summary>
      Nsfw,

      /// <summary>Summaries and memory.</summary>
      Background,

      /// <summary>Dramaturge mode.</summary>
      Dramaturge
   }

   /// <summary>What a field is called in the menu, and whether it is a secret.</summary>
   public sealed class SetupFieldInfo
   {
      /// <summary>The field.</summary>
      public SetupField Field { get; init; }

      /// <summary>Its label as the menu shows it (CrSettings' own id and English).</summary>
      public SetupLine Label { get; init; }

      /// <summary>A key: never shown in full, never logged.</summary>
      public bool IsSecret { get; init; }

      /// <summary>A yes/no field ("true"/"false").</summary>
      public bool IsSwitch { get; init; }
   }

   /// <summary>The fields, their menu labels, and each role's four fields.</summary>
   public static class SetupFields
   {
      /// <summary>Every field in the order the summary lists them.</summary>
      public static readonly IReadOnlyList<SetupFieldInfo> All = new List<SetupFieldInfo> {
         F(SetupField.ProseProvider, "CR_MCM_Provider", "Roleplay / Prose provider"),
         F(SetupField.ProseModel, "CR_MCM_Model", "PROSE model"),
         F(SetupField.OpenRouterKey, "CR_MCM_ApiKey", "OpenRouter API Key", secret: true),
         F(SetupField.NanoGptKey, "CR_MCM_NanoGptApiKey", "NanoGPT API Key", secret: true),
         F(SetupField.LocalUrl, "CR_MCM_CustomEndpointUrl", "Endpoint URL (Prose / shared)"),
         F(SetupField.LocalKey, "CR_MCM_CustomApiKey", "API Key (optional)", secret: true),
         F(SetupField.LocalContext, "CR_MCM_LocalContextTokens", "Local model context (tokens)"),
         F(SetupField.Compact, "CR_MCM_LeanPrompt", "Compact prompt for small models", isSwitch: true),
         F(SetupField.InterpretProvider, "CR_MCM_ActionInterpreterProvider", "Interpret provider"),
         F(SetupField.InterpretModel, "CR_MCM_ActionInterpreterModel", "Interpret model"),
         F(SetupField.InterpretUrl, "CR_MCM_CustomEndpointUrlInterpret", "Endpoint URL (Interpret)"),
         F(SetupField.InterpretKey, "CR_MCM_CustomApiKeyInterpret", "API Key (Interpret)", secret: true),
         F(SetupField.NsfwProvider, "CR_MCM_CncProvider", "NSFW provider"),
         F(SetupField.NsfwModel, "CR_MCM_CncModel", "NSFW model"),
         F(SetupField.NsfwUrl, "CR_MCM_CustomEndpointUrlNsfw", "Endpoint URL (NSFW)"),
         F(SetupField.NsfwKey, "CR_MCM_CustomApiKeyNsfw", "API Key (NSFW)", secret: true),
         F(SetupField.BackgroundProvider, "CR_MCM_HousekeepingProvider", "Background provider"),
         F(SetupField.BackgroundModel, "CR_MCM_HousekeepingModel", "Background model"),
         F(SetupField.BackgroundUrl, "CR_MCM_CustomEndpointUrlHousekeeping", "Endpoint URL (Background)"),
         F(SetupField.BackgroundKey, "CR_MCM_CustomApiKeyHousekeeping", "API Key (Background)", secret: true),
         F(SetupField.DramaturgeProvider, "CR_MCM_DramaturgeProvider", "Dramaturge provider"),
         F(SetupField.DramaturgeModel, "CR_MCM_DramaturgeModel", "Dramaturge model"),
         F(SetupField.DramaturgeUrl, "CR_MCM_CustomEndpointUrlDramaturge", "Endpoint URL (Dramaturge)"),
         F(SetupField.DramaturgeKey, "CR_MCM_CustomApiKeyDramaturge", "API Key (Dramaturge)", secret: true),
         F(SetupField.Composition, "CR_MCM_ChatCompositionModeSetting", "Chat Composition"),
         F(SetupField.ReasoningEffort, "CR_MCM_ReasoningEffort", "Reasoning Effort (PROSE)"),
         F(SetupField.NsfwReasoningEffort, "CR_MCM_NsfwReasoningEffort", "Reasoning Effort (NSFW)"),
         F(SetupField.ComposedOpening, "CR_MCM_ComposedOpening", "Composed opening scene", isSwitch: true),
         F(SetupField.CharactersSetTheScene, "CR_MCM_CharactersSetTheScene", "Characters Set The Scene", isSwitch: true),
         F(SetupField.SceneNarration, "CR_MCM_SceneNarration", "Scene Narration", isSwitch: true),
         F(SetupField.MeetingMemory, "CR_MCM_MeetingMemory", "Lasting memory of meetings", isSwitch: true),
         F(SetupField.GeneratedDepth, "CR_MCM_GeneratedDepth", "Deeper characters", isSwitch: true),
         F(SetupField.NarrativeStyle, "CR_MCM_NarrativeStyle", "Narrative style")
      };

      /// <summary>The roles, in the order the guide goes through them.</summary>
      public static readonly IReadOnlyList<SetupRole> Roles = new[] {SetupRole.Interpret, SetupRole.Nsfw, SetupRole.Background, SetupRole.Dramaturge};

      /// <summary>The menu label and secrecy of a field.</summary>
      public static SetupFieldInfo Info(SetupField field) => All.First(i => i.Field == field);

      /// <summary>A role's provider field.</summary>
      public static SetupField Provider(SetupRole role) => role switch {
         SetupRole.Interpret => SetupField.InterpretProvider,
         SetupRole.Nsfw => SetupField.NsfwProvider,
         SetupRole.Background => SetupField.BackgroundProvider,
         _ => SetupField.DramaturgeProvider
      };

      /// <summary>A role's model field.</summary>
      public static SetupField Model(SetupRole role) => role switch {
         SetupRole.Interpret => SetupField.InterpretModel,
         SetupRole.Nsfw => SetupField.NsfwModel,
         SetupRole.Background => SetupField.BackgroundModel,
         _ => SetupField.DramaturgeModel
      };

      /// <summary>A role's own local server address field.</summary>
      public static SetupField Url(SetupRole role) => role switch {
         SetupRole.Interpret => SetupField.InterpretUrl,
         SetupRole.Nsfw => SetupField.NsfwUrl,
         SetupRole.Background => SetupField.BackgroundUrl,
         _ => SetupField.DramaturgeUrl
      };

      /// <summary>A role's own local server key field.</summary>
      public static SetupField Key(SetupRole role) => role switch {
         SetupRole.Interpret => SetupField.InterpretKey,
         SetupRole.Nsfw => SetupField.NsfwKey,
         SetupRole.Background => SetupField.BackgroundKey,
         _ => SetupField.DramaturgeKey
      };

      /// <summary>The role's name, as the guide says it.</summary>
      public static SetupLine Name(SetupRole role) => role switch {
         SetupRole.Interpret => SetupText.RoleNameInterpret,
         SetupRole.Nsfw => SetupText.RoleNameNsfw,
         SetupRole.Background => SetupText.RoleNameBackground,
         _ => SetupText.RoleNameDramaturge
      };

      /// <summary>What the role does, as the guide explains it.</summary>
      public static SetupLine Explanation(SetupRole role) => role switch {
         SetupRole.Interpret => SetupText.RoleInterpret,
         SetupRole.Nsfw => SetupText.RoleNsfw,
         SetupRole.Background => SetupText.RoleBackground,
         _ => SetupText.RoleDramaturge
      };

      private static SetupFieldInfo F(SetupField field, string id, string english, bool secret = false, bool isSwitch = false)
         => new() {Field = field, Label = new SetupLine(id, english), IsSecret = secret, IsSwitch = isSwitch};
   }

   /// <summary>The value of every field, as text. A copy is the draft the guide edits; nothing reaches the game until written.</summary>
   public sealed class SetupSettings
   {
      private readonly Dictionary<SetupField, string> _values = new();

      /// <summary>The field's value; empty when unset.</summary>
      public string this[SetupField field]
      {
         get => _values.TryGetValue(field, out string v) ? v ?? "" : "";
         set => _values[field] = value ?? "";
      }

      /// <summary>An independent copy.</summary>
      public SetupSettings Copy()
      {
         var copy = new SetupSettings();
         foreach (KeyValuePair<SetupField, string> kv in _values) copy._values[kv.Key] = kv.Value;

         return copy;
      }
   }

   /// <summary>One model the guide offers, as measured (docs/discord/getting-started.md, "What it costs").</summary>
   public sealed class SetupModel
   {
      /// <summary>Its name as the cost table writes it.</summary>
      public string Name { get; init; }

      /// <summary>Its OpenRouter id.</summary>
      public string Id { get; init; }

      /// <summary>One ordinary reply's cost, as the table writes it.</summary>
      public string Cost { get; init; }

      /// <summary>The wait, in seconds, as the table writes it.</summary>
      public string Seconds { get; init; }

      /// <summary>Refuses Explicit and Hardcore scenes (getting-started.md: mainstream GPT models).</summary>
      public bool RefusesAdult { get; init; }
   }

   /// <summary>
   ///   The models offered on OpenRouter, from the measured table; SetupCatalogTests reads the table to keep them equal. NanoGPT is
   ///   offered the same ids: each was found under the same name in nano-gpt.com/api/v1/models on 29/11/2026.
   /// </summary>
   public static class SetupModelCatalog
   {
      /// <summary>The interpreter measured best (cost bench 24/10/2026: 291 of 296 readings right), shipped as the Interpret default.</summary>
      public const string RecommendedInterpretId = "deepseek/deepseek-v4.1-flash";

      /// <summary>Its name as offered.</summary>
      public const string RecommendedInterpretName = "DeepSeek V4.1 Flash";

      /// <summary>The prose models of the cost table, measured on v2.7.20 with the default interpreter.</summary>
      public static readonly IReadOnlyList<SetupModel> Prose = new List<SetupModel> {
         new() {Name = "Grok 4.20 (default)", Id = "x-ai/grok-4.20", Cost = "$0.0044", Seconds = "3"},
         new() {Name = "Gemini 3.8 Flash", Id = "google/gemini-3.8-flash", Cost = "$0.0030", Seconds = "5"},
         new() {Name = "DeepSeek V4.1 Flash", Id = "deepseek/deepseek-v4.1-flash", Cost = "$0.0008", Seconds = "2"},
         new() {Name = "GPT-6 Luna", Id = "openai/gpt-6-luna", Cost = "$0.0006", Seconds = "3", RefusesAdult = true},
         new() {Name = "Gemma 4 31B", Id = "google/gemma-4-31b-it", Cost = "$0.0025", Seconds = "12"},
         new() {Name = "GLM 4.6", Id = "z-ai/glm-4.6", Cost = "$0.0037", Seconds = "23"}
      };
   }
}
