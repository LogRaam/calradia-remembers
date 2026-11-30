// Code written by Gabriel Mailhot, 29/11/2026.
// Every sentence of the two setup guides (Connection setup, Chat setup), each with the id a translator's file reaches it
// by. AdaletNamluda55 (Discord, 29/11/2026) asked "could you set up a fresh installation for someone who's completely new
// to this process?"; Gabriel: a guide opened from MCM that explains each step and fills the fields, "le wizard complet
// avec le choix de toutes les options concernées". The English template translators copy is generated from All()
// (SetupStringsTests), so a new line can never be left out of it. Shown text is never compared: answers are values.

#region

using System.Collections.Generic;
using System.Linq;
using System.Reflection;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   /// <summary>One translatable sentence: its id in the language files and its English text ({NAME} marks a variable).</summary>
   public sealed class SetupLine
   {
      /// <summary>A line with its id and English text.</summary>
      public SetupLine(string id, string english)
      {
         Id = id;
         English = english;
      }

      /// <summary>The id a language file gives this line's translation under.</summary>
      public string Id { get; }

      /// <summary>The English text; a {NAME} is filled in when shown.</summary>
      public string English { get; }

      /// <summary>The form the game's TextObject reads: the id, then the English text.</summary>
      public string Tagged => "{=" + Id + "}" + English;
   }

   /// <summary>The lines of the two setup guides. Ids open on CR_WIZ_.</summary>
   public static partial class SetupText
   {
      #region buttons and titles

      /// <summary>Title of the connection guide.</summary>
      public static readonly SetupLine ConnectionTitle = L("ConnectionTitle", "Connection setup");

      /// <summary>Title of the chat guide.</summary>
      public static readonly SetupLine ChatTitle = L("ChatTitle", "Chat setup");

      /// <summary>Button: on to the next step.</summary>
      public static readonly SetupLine Next = L("Next", "Next");

      /// <summary>Button: the step before.</summary>
      public static readonly SetupLine Back = L("Back", "Back");

      /// <summary>Button: leave the guide, nothing written.</summary>
      public static readonly SetupLine Quit = L("Quit", "Quit");

      /// <summary>Button: close the last window.</summary>
      public static readonly SetupLine Close = L("Close", "Close");

      /// <summary>Marks the choice the menu holds now.</summary>
      public static readonly SetupLine CurrentMark = L("CurrentMark", "(current)");

      /// <summary>Button: run the connection test.</summary>
      public static readonly SetupLine TestNow = L("TestNow", "Test the connection");

      #endregion

      #region connection guide

      /// <summary>The connection guide's first window.</summary>
      public static readonly SetupLine ConnectionIntro = L("ConnectionIntro",
         "This guide sets how Calradia Remembers reaches its AI, step by step: the provider, your key, and the model for each role.\n\n" +
         "Nothing changes until the last step, where you see every change before it is written. You can go back at any step, or quit here.");

      /// <summary>Which provider writes the prose.</summary>
      public static readonly SetupLine ProviderAsk = L("ProviderAsk",
         "Which provider will write what the characters say? It is also the provider every other role uses unless you choose otherwise.");

      /// <summary>Choice: OpenRouter.</summary>
      public static readonly SetupLine ProviderOpenRouter = L("ProviderOpenRouter", "OpenRouter (recommended to start)");

      /// <summary>Hint for OpenRouter.</summary>
      public static readonly SetupLine ProviderOpenRouterHint = L("ProviderOpenRouterHint", "One key, hundreds of models, pay as you go. A few dollars of credit last a long time.");

      /// <summary>Choice: NanoGPT.</summary>
      public static readonly SetupLine ProviderNanoGpt = L("ProviderNanoGpt", "NanoGPT");

      /// <summary>Hint for NanoGPT.</summary>
      public static readonly SetupLine ProviderNanoGptHint = L("ProviderNanoGptHint", "The same idea as OpenRouter, another shop.");

      /// <summary>Choice: a local server.</summary>
      public static readonly SetupLine ProviderLocal = L("ProviderLocal", "Your own server or another API (OpenAI-Compatible)");

      /// <summary>Hint for a local server.</summary>
      public static readonly SetupLine ProviderLocalHint = L("ProviderLocalHint",
         "A model on your PC (LM Studio, Ollama, KoboldCpp: free, but it needs a strong graphics card), or a cloud API that speaks the OpenAI format with its own key (DeepSeek, OpenAI).");

      /// <summary>How to get and paste an OpenRouter key.</summary>
      public static readonly SetupLine OpenRouterKeyAsk = L("OpenRouterKeyAsk",
         "Your OpenRouter key.\n\n1. Create an account on openrouter.ai and add a few dollars of credit.\n2. Create a key at openrouter.ai/keys and copy it.\n" +
         "3. Paste it below (Ctrl+V).\n\nYour key is like a credit card: it stays on this PC. Never post a screenshot of it.");

      /// <summary>How to get and paste a NanoGPT key.</summary>
      public static readonly SetupLine NanoGptKeyAsk = L("NanoGptKeyAsk",
         "Your NanoGPT key.\n\n1. Create an account on nano-gpt.com and add credit.\n2. Create an API key there and copy it.\n3. Paste it below (Ctrl+V).\n\n" +
         "Your key is like a credit card: it stays on this PC. Never post a screenshot of it.");

      /// <summary>A key already set may be kept.</summary>
      public static readonly SetupLine KeyKeep = L("KeyKeep", "Leave the field empty to keep the key you already have (it ends with {END}).");

      /// <summary>A key is missing.</summary>
      public static readonly SetupLine KeyNeeded = L("KeyNeeded", "Paste your key.");

      /// <summary>The local server's address.</summary>
      public static readonly SetupLine LocalUrlAsk = L("LocalUrlAsk",
         "The address of your server, with /v1 at the end.\n\nLM Studio: http://localhost:1234/v1\nOllama: http://localhost:11434/v1\n" +
         "A cloud API: the base address its documentation gives (DeepSeek: https://api.deepseek.com/v1).\n\n" +
         "A local server must be running with a model loaded before you test the connection.");

      /// <summary>An address must open on http.</summary>
      public static readonly SetupLine UrlProblem = L("UrlProblem", "An address starts with http:// or https://.");

      /// <summary>Whether the local server needs a key.</summary>
      public static readonly SetupLine LocalKeyAsk = L("LocalKeyAsk",
         "Does your server need an API key? A cloud API does: paste it here (Ctrl+V). Most local servers (LM Studio, Ollama) do not: then leave the field empty.");

      /// <summary>A local key already set is kept by an empty field.</summary>
      public static readonly SetupLine LocalKeyKeep = L("LocalKeyKeep", "Leave the field empty to keep the key already set (it ends with {END}).");

      /// <summary>The local model's context length.</summary>
      public static readonly SetupLine LocalContextAsk = L("LocalContextAsk",
         "On your own PC: the context length your server loads the model with, in tokens (for example 8192 or 32768). Calradia Remembers trims each request to fit it. " +
         "For a cloud API, write 0: no limit is needed.");

      /// <summary>Not a whole number in range.</summary>
      public static readonly SetupLine NumberProblem = L("NumberProblem", "Write a whole number from 0 to 262144.");

      /// <summary>Whether to use the compact prompt.</summary>
      public static readonly SetupLine CompactAsk = L("CompactAsk",
         "Compact prompt for small models?\n\nA small model with a short context (4k to 8k tokens) may stay silent under the full prompt. " +
         "The compact prompt fits it, but characters then offer fewer tasks.");

      /// <summary>Advice for a short context.</summary>
      public static readonly SetupLine CompactAdvised = L("CompactAdvised", "Your context is {CONTEXT} tokens: the compact prompt is advised.");

      /// <summary>Advice for a long enough context.</summary>
      public static readonly SetupLine FullAdvised = L("FullAdvised", "Your context is {CONTEXT} tokens: the full prompt should fit.");

      /// <summary>Choice: compact prompt.</summary>
      public static readonly SetupLine CompactOn = L("CompactOn", "Compact prompt");

      /// <summary>Hint: compact prompt.</summary>
      public static readonly SetupLine CompactOnHint = L("CompactOnHint", "For 4k to 8k models, or if the AI stays silent.");

      /// <summary>Choice: full prompt.</summary>
      public static readonly SetupLine CompactOff = L("CompactOff", "Full prompt");

      /// <summary>Hint: full prompt.</summary>
      public static readonly SetupLine CompactOffHint = L("CompactOffHint", "When the full prompt fits your model's context.");

      /// <summary>Which model writes the prose.</summary>
      public static readonly SetupLine ProseModelAsk = L("ProseModelAsk",
         "Which model writes what the characters say? It matters most for the quality of the roleplay.\n\n" +
         "Each choice shows the cost and the wait of one ordinary reply, measured on v2.7.20: a guide, not a quote. OpenRouter's Activity page shows your real bill.");

      /// <summary>Which model writes the prose, on NanoGPT (the costs were measured on OpenRouter).</summary>
      public static readonly SetupLine ProseModelAskNanoGpt = L("ProseModelAskNanoGpt",
         "Which model writes what the characters say? It matters most for the quality of the roleplay.\n\n" +
         "These are the models we measured for the mod. NanoGPT serves them under the same names, at its own prices: nano-gpt.com shows them.");

      /// <summary>A measured model's hint, on NanoGPT.</summary>
      public static readonly SetupLine ModelOnNanoGpt = L("ModelOnNanoGpt", "{ID}: one of the models we measured.");

      /// <summary>One measured model's hint.</summary>
      public static readonly SetupLine ModelMeasured = L("ModelMeasured", "{ID}: about {COST} a reply, {SECONDS} s wait.");

      /// <summary>A note on mainstream models and adult scenes.</summary>
      public static readonly SetupLine ModelRefusesAdult = L("ModelRefusesAdult", "Writes well, but refuses Explicit and Hardcore scenes.");

      /// <summary>Choice: keep the model already set.</summary>
      public static readonly SetupLine KeepCurrent = L("KeepCurrent", "Keep the current one: {ID}");

      /// <summary>Choice: type a model id.</summary>
      public static readonly SetupLine TypeOwn = L("TypeOwn", "Type another model id");

      /// <summary>Hint: where an OpenRouter id is found.</summary>
      public static readonly SetupLine TypeOwnHint = L("TypeOwnHint", "Copy the id from the model's page on openrouter.ai/models: it reads company/model-name.");

      /// <summary>Hint: where a NanoGPT id is found.</summary>
      public static readonly SetupLine TypeOwnHintNanoGpt = L("TypeOwnHintNanoGpt", "Copy the id from nano-gpt.com/models.");

      /// <summary>Typing an OpenRouter id.</summary>
      public static readonly SetupLine TypedOpenRouter = L("TypedOpenRouter",
         "The OpenRouter model id. Copy it from the model's page on openrouter.ai/models: it reads company/model-name, for example deepseek/deepseek-v4.1-flash.");

      /// <summary>Typing a NanoGPT id.</summary>
      public static readonly SetupLine TypedNanoGpt = L("TypedNanoGpt", "The NanoGPT model id, as nano-gpt.com writes it (for example deepseek/deepseek-v4.1-flash).");

      /// <summary>Typing a local model's name.</summary>
      public static readonly SetupLine TypedLocal = L("TypedLocal",
         "The model's name as your server knows it (for example llama3.1:8b in Ollama, or the name LM Studio shows for the loaded model).");

      /// <summary>The field is empty.</summary>
      public static readonly SetupLine IdEmpty = L("IdEmpty", "Write a model id.");

      /// <summary>A name, not an id.</summary>
      public static readonly SetupLine IdHasSpace = L("IdHasSpace", "A model id has no spaces: this looks like a name. Copy the id itself.");

      /// <summary>A key pasted where the model goes.</summary>
      public static readonly SetupLine IdLooksLikeKey = L("IdLooksLikeKey", "This looks like your API key: it goes in the key field, not here. Type the model's id.");

      /// <summary>An OpenRouter id without its company.</summary>
      public static readonly SetupLine IdNoCompany = L("IdNoCompany", "An OpenRouter id reads company/model-name, with a slash.");

      /// <summary>Whether to go through the other roles.</summary>
      public static readonly SetupLine RolesAsk = L("RolesAsk",
         "Calradia Remembers can give other jobs to other models: the Interpret model reads what was done in each reply, the NSFW model writes explicit " +
         "scenes the prose model will not, the Background model writes summaries and memory, and the Dramaturge model directs Dramaturge mode. Each already has a sensible default.");

      /// <summary>Choice: leave the roles as they are.</summary>
      public static readonly SetupLine RolesKeep = L("RolesKeep", "Leave the other roles as they are");

      /// <summary>Hint: leave the roles.</summary>
      public static readonly SetupLine RolesKeepHint = L("RolesKeepHint", "Recommended for a first setup.");

      /// <summary>Choice: set each role.</summary>
      public static readonly SetupLine RolesSet = L("RolesSet", "Go through each role");

      /// <summary>Hint: set each role.</summary>
      public static readonly SetupLine RolesSetHint = L("RolesSetHint", "Choose a provider and a model for each one.");

      /// <summary>The Interpret role.</summary>
      public static readonly SetupLine RoleInterpret = L("RoleInterpret",
         "The Interpret model reads each reply once more to find what was really done (a gift, a promise, a quest, a duel) so the game can carry it out. " +
         "Enhanced and Dramaturge modes only. It must be accurate more than eloquent: a cheap, fast model does very well.");

      /// <summary>The NSFW role.</summary>
      public static readonly SetupLine RoleNsfw = L("RoleNsfw", "The NSFW model writes explicit content when the prose model will not.");

      /// <summary>The Background role.</summary>
      public static readonly SetupLine RoleBackground = L("RoleBackground",
         "The Background model writes summaries and folds old memories. A cheaper model is fine; on a local server, a separate small model keeps the prose model's cache.");

      /// <summary>The Dramaturge role.</summary>
      public static readonly SetupLine RoleDramaturge = L("RoleDramaturge",
         "The Dramaturge model directs Dramaturge mode: the inner life, the keeper, the events. The tests favour the PROSE model.");

      /// <summary>Name of the Interpret role.</summary>
      public static readonly SetupLine RoleNameInterpret = L("RoleNameInterpret", "Interpret");

      /// <summary>Name of the NSFW role.</summary>
      public static readonly SetupLine RoleNameNsfw = L("RoleNameNsfw", "NSFW");

      /// <summary>Name of the Background role.</summary>
      public static readonly SetupLine RoleNameBackground = L("RoleNameBackground", "Background");

      /// <summary>Name of the Dramaturge role.</summary>
      public static readonly SetupLine RoleNameDramaturge = L("RoleNameDramaturge", "Dramaturge");

      /// <summary>Which provider a role goes to.</summary>
      public static readonly SetupLine RoleProviderAsk = L("RoleProviderAsk", "Which provider does the {ROLE} model go to?");

      /// <summary>Choice: the prose provider.</summary>
      public static readonly SetupLine RoleSameProvider = L("RoleSameProvider", "The same as PROSE ({PROVIDER})");

      /// <summary>Which model a role uses.</summary>
      public static readonly SetupLine RoleModelAsk = L("RoleModelAsk", "Which model is the {ROLE} model?");

      /// <summary>Choice: the prose model.</summary>
      public static readonly SetupLine RoleSameModel = L("RoleSameModel", "The same as the PROSE model");

      /// <summary>Hint: follows the prose model.</summary>
      public static readonly SetupLine RoleSameModelHint = L("RoleSameModelHint", "Follows the PROSE model if you change it later.");

      /// <summary>Hint: the measured interpreter.</summary>
      public static readonly SetupLine InterpretRecommended = L("InterpretRecommended",
         "Recommended: right on 291 of 296 readings in our bench, about $0.0004 and under a second each.");

      /// <summary>Hint: the measured interpreter, on NanoGPT (its cost and speed were measured on OpenRouter).</summary>
      public static readonly SetupLine InterpretRecommendedNanoGpt = L("InterpretRecommendedNanoGpt", "Recommended: right on 291 of 296 readings in our bench.");

      /// <summary>Whether a local role shares the server.</summary>
      public static readonly SetupLine RoleServerAsk = L("RoleServerAsk", "The {ROLE} model goes to a local server: the same one as the others ({URL}), or a different one?");

      /// <summary>Choice: the same server.</summary>
      public static readonly SetupLine RoleServerSame = L("RoleServerSame", "The same server");

      /// <summary>Choice: another server.</summary>
      public static readonly SetupLine RoleServerOther = L("RoleServerOther", "A different server");

      /// <summary>The role's own server address.</summary>
      public static readonly SetupLine RoleUrlAsk = L("RoleUrlAsk", "The address of the server for the {ROLE} model, with /v1 at the end.");

      /// <summary>The role's own server key.</summary>
      public static readonly SetupLine RoleKeyAsk = L("RoleKeyAsk", "The API key for that server, if it needs one (leave the field empty if not).");

      #endregion

      #region chat guide

      /// <summary>The chat guide's first window.</summary>
      public static readonly SetupLine ChatIntro = L("ChatIntro",
         "This guide sets how each reply is made: the chat composition, and how hard the model thinks before it answers.\n\n" +
         "Nothing changes until the last step, where you see every change before it is written.");

      /// <summary>The choice of a composition; the next window explains the one picked (Gabriel, 29/11/2026).</summary>
      public static readonly SetupLine CompositionAsk = L("CompositionAsk",
         "How should each reply be made? Pick a mode: the next window explains its idea and how it works, and you can come back to pick another.\n\n" +
         "You can also switch it in the chat window.");

      /// <summary>Standard explained.</summary>
      public static readonly SetupLine ModeStandard = L("ModeStandard",
         "Standard: one voice does everything.\n\nThe idea: the fewest calls, for the lowest cost and the quickest replies. It suits a small or local model best.\n\n" +
         "How it works: for each reply, the PROSE model plays the character and, in the same answer, marks the deeds it does: gold handed over, a promise, leaving the talk. " +
         "The game acts on those marks. One call per reply.\n\n" +
         "The price: a model that writes a scene and fills in the marks at the same time writes a little less freely, and now and then forgets to mark a deed it described, " +
         "or marks one it only offered.\n\nNext: how hard the model thinks before it replies.");

      /// <summary>Enhanced explained.</summary>
      public static readonly SetupLine ModeEnhanced = L("ModeEnhanced",
         "Enhanced (the default): two minds, each to its own craft.\n\nThe idea: the character's voice is never bent by bookkeeping, and the game acts only on what " +
         "really happened.\n\nHow it works: the PROSE model only plays the character and writes freely, with nothing to mark. Then the Interpret model, a cheap and fast " +
         "reader, reads that reply and decides what was truly done: was the gold handed over, or only offered? The game acts on that reading alone. Two calls per reply; " +
         "the second is small.\n\nThe price: a little more cost, and a second or two more per reply than Standard.\n\nNext: how hard the model thinks before it replies.");

      /// <summary>Dramaturge explained.</summary>
      public static readonly SetupLine ModeDramaturge = L("ModeDramaturge",
         "Dramaturge (experimental): the scene as a play, with a director.\n\nThe idea: a character who feels before speaking, a scene that holds together, and a story " +
         "that can move by itself, always from what is true in the game.\n\nHow it works: everything Enhanced does, and with every reply:\n" +
         "- an inner life: a cheap reader follows what the character feels and wants, what they hide and how close they are to acting on it, and the next reply is written from it;\n" +
         "- a keeper: before you see a reply, it checks it for a lie, a repeat, a contradiction or an invention, and has it written again once if it finds one;\n" +
         "- a dramaturge: it may bring a true event of the world into the scene, or close the scene once it has run its course; in a group, a judge decides who speaks next.\n\n" +
         "The price: two or three cheap calls more per reply, and replies a little slower. It is new: what you see helps it grow.\n\n" +
         "Next: the Dramaturge model, then the scene options that serve this mode, then how hard the model thinks.");

      /// <summary>The composed opening scene, asked in Dramaturge mode.</summary>
      public static readonly SetupLine OpeningAsk = L("OpeningAsk",
         "Composed opening scene. Should every chat open on a scene composed from what the game knows (the place, the hour, the season, how you arrive, what you " +
         "have just lived through), in place of the game's own opening lines?\n\nOne cheap check more per chat. It needs Characters Set The Scene and Scene Narration: " +
         "turning it on turns those on too.");

      /// <summary>Lasting memory of meetings, asked in Dramaturge mode.</summary>
      public static readonly SetupLine MeetingsAsk = L("MeetingsAsk",
         "Lasting memory of meetings. When a chat closes, should one background call (Background model) note what changed in the character toward you, where you " +
         "stand and what is left unsettled, so the next chat starts from it?\n\nIn the tests it was the largest gain on a second meeting. One call per chat.");

      /// <summary>Deeper characters, asked in Dramaturge mode.</summary>
      public static readonly SetupLine DepthAsk = L("DepthAsk",
         "Deeper characters. The first time you talk with a character, should one background call (Background model) give them a voice, a mask, a fear, a limit and " +
         "a private secret, kept for good?\n\nA character known only from the game's sheet speaks flatter; this gives the inner life something to work with. One call per " +
         "character, once. It shows from your next talk.");

      /// <summary>Narrative style, asked in Dramaturge mode.</summary>
      public static readonly SetupLine StyleAsk = L("StyleAsk",
         "Narrative style. Roleplay keeps gestures in *asterisks*, in the first person. Novel writes speech in quotes and gestures as plain third-person prose, like a " +
         "book.\n\nYou write either way: your *asterisks* stay your acts. Captive scenes keep their own style.");

      /// <summary>Choice: Roleplay style.</summary>
      public static readonly SetupLine StyleRoleplay = L("StyleRoleplay", "Roleplay (asterisks, first person)");

      /// <summary>Choice: Novel style.</summary>
      public static readonly SetupLine StyleNovel = L("StyleNovel", "Novel (third person, quoted speech)");

      /// <summary>Choice: Standard.</summary>
      public static readonly SetupLine CompositionStandard = L("CompositionStandard", "Standard");

      /// <summary>Hint: Standard.</summary>
      public static readonly SetupLine CompositionStandardHint = L("CompositionStandardHint", "One call: cheapest, fastest.");

      /// <summary>Choice: Enhanced.</summary>
      public static readonly SetupLine CompositionEnhanced = L("CompositionEnhanced", "Enhanced (default)");

      /// <summary>Hint: Enhanced.</summary>
      public static readonly SetupLine CompositionEnhancedHint = L("CompositionEnhancedHint", "The prose, then the interpreter: the richest.");

      /// <summary>Choice: Dramaturge.</summary>
      public static readonly SetupLine CompositionDramaturge = L("CompositionDramaturge", "Dramaturge (experimental)");

      /// <summary>Hint: Dramaturge.</summary>
      public static readonly SetupLine CompositionDramaturgeHint = L("CompositionDramaturgeHint", "Enhanced plus the scene engine: a few calls more per reply.");

      /// <summary>How hard the prose model thinks.</summary>
      public static readonly SetupLine ReasoningAsk = L("ReasoningAsk",
         "How hard should the PROSE model think before it replies?\n\nThinking can give finer dialogue, but replies are slower, cost more, are cut off more often and refuse " +
         "adult content more. Low or Medium is the usual choice. Grok 4 only thinks or not: Low means off there.");

      /// <summary>How hard the NSFW model thinks.</summary>
      public static readonly SetupLine NsfwReasoningAsk = L("NsfwReasoningAsk",
         "And in NSFW scenes? Lower or Off makes a reasoning model far less prone to moralizing refusals, and speeds up scenes.");

      /// <summary>Choice: same as prose.</summary>
      public static readonly SetupLine EffortSameAsProse = L("EffortSameAsProse", "Same as prose (default)");

      /// <summary>Choice: the model's default.</summary>
      public static readonly SetupLine EffortDefault = L("EffortDefault", "Default: the model decides");

      /// <summary>Choice: off.</summary>
      public static readonly SetupLine EffortOff = L("EffortOff", "Off: fastest and cheapest");

      /// <summary>Choice: minimal.</summary>
      public static readonly SetupLine EffortMinimal = L("EffortMinimal", "Minimal");

      /// <summary>Choice: low.</summary>
      public static readonly SetupLine EffortLow = L("EffortLow", "Low (default for prose)");

      /// <summary>Choice: medium.</summary>
      public static readonly SetupLine EffortMedium = L("EffortMedium", "Medium");

      /// <summary>Choice: high.</summary>
      public static readonly SetupLine EffortHigh = L("EffortHigh", "High: slowest");

      #endregion

      #region summary and end

      /// <summary>The summary's opening.</summary>
      public static readonly SetupLine SummaryAsk = L("SummaryAsk", "These settings will be written:");

      /// <summary>Nothing would change.</summary>
      public static readonly SetupLine SummaryNone = L("SummaryNone", "Nothing would change: every answer matches what is already set.");

      /// <summary>One change.</summary>
      public static readonly SetupLine SummaryRow = L("SummaryRow", "{FIELD}: {OLD} -> {NEW}");

      /// <summary>A blank value.</summary>
      public static readonly SetupLine Blank = L("Blank", "(blank)");

      /// <summary>A key, never shown in full.</summary>
      public static readonly SetupLine KeyMasked = L("KeyMasked", "(a key ending with {END})");

      /// <summary>On.</summary>
      public static readonly SetupLine On = L("On", "On");

      /// <summary>Off.</summary>
      public static readonly SetupLine Off = L("Off", "Off");

      /// <summary>Choice: write.</summary>
      public static readonly SetupLine SummaryWrite = L("SummaryWrite", "Write these settings");

      /// <summary>Choice: go back.</summary>
      public static readonly SetupLine SummaryBack = L("SummaryBack", "Go back");

      /// <summary>Choice: quit.</summary>
      public static readonly SetupLine SummaryQuit = L("SummaryQuit", "Quit without writing");

      /// <summary>The settings were written.</summary>
      public static readonly SetupLine Written = L("Written", "The settings are written and saved. When you leave this menu, click Done.");

      /// <summary>The test offered after the connection guide.</summary>
      public static readonly SetupLine WrittenTest = L("WrittenTest", "You can test the connection now: it sends a one-word request, a fraction of a cent.");

      /// <summary>The settings could not be saved.</summary>
      public static readonly SetupLine WriteFailed = L("WriteFailed", "The settings could not be saved ({REASON}). Nothing was lost: set them by hand in this menu.");

      #endregion

      /// <summary>Every line, in a stable order (declaration order), for the generated template.</summary>
      /// <summary>A number the menu holds that no suggested value matches.</summary>
      public static readonly SetupLine OptionKeep = L("OptionKeep", "Keep {VALUE}");

      /// <summary>Typing a number of one's own.</summary>
      public static readonly SetupLine OptionType = L("OptionType", "Type another value");

      /// <summary>The bounds of a typed number, asked and refused alike.</summary>
      public static readonly SetupLine OptionNumber = L("OptionNumber", "Write a whole number from {MIN} to {MAX}.");

      /// <summary>A theme guide's last window, after the summary.</summary>
      public static readonly SetupLine OptionConfirm = L("OptionConfirm", "Write the changes listed?");

      /// <summary>Every line of the guides, in declaration order (the template's order).</summary>
      public static IReadOnlyList<SetupLine> All()
         => typeof(SetupText).GetFields(BindingFlags.Public | BindingFlags.Static)
                             .Where(f => f.FieldType == typeof(SetupLine))
                             .OrderBy(f => f.MetadataToken)
                             .Select(f => (SetupLine) f.GetValue(null))
                             .ToList();

      private static SetupLine L(string name, string english) => new("CR_WIZ_" + name, english);
   }
}
