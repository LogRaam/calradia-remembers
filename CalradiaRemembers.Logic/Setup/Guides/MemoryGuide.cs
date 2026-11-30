// Code written by Gabriel Mailhot, 29/11/2026.
// The Memory and prompt theme (part of MCM group Prompt & Memory). Every explanation comes from the setting's hint, the player
// report above it in CrSettings.cs, or the code that reads it; the source is named above each setting.

#region

using System.Collections.Generic;
using CalradiaRemembers.Logic.Chat;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>Memory compression, the prompt's memory cap, the reply budget, the timeout, and other mods' use of the connection.</summary>
      public static OptionGuide Memory => new() {
         Id = "memory", Title = SetupText.MemTitle, Intro = SetupText.MemIntro,
         Options = new List<OptionSpec> {
            // source: hint | MemoryCompressionBehavior.cs:56 comment (another mod managing memory)
            Switch("MemoryCompression", "Compress old memories", SetupText.MemMemoryCompression),
            // source: hint | CrSettings.cs:443 comment | MemoryCompressionBehavior.cs:58 (the threshold is read only with compression on)
            NumberWhen(d => On(d, "MemoryCompression"), "MemoryCompressionThreshold", "Compress after (memories)", SetupText.MemMemoryCompressionThreshold, 8, 60,
               N(12, SetupText.MemMemoryCompressionThreshold12),
               N(24, SetupText.MemMemoryCompressionThreshold24),
               N(40, SetupText.MemMemoryCompressionThreshold40)),
            // source: hint | CrSettings.cs:435 comment (avalanche24, every memory stays saved)
            Number("PromptMemoryLimit", "Memories in the prompt", SetupText.MemPromptMemoryLimit, 0, 50,
               N(0, SetupText.MemPromptMemoryLimit0),
               N(20, SetupText.MemPromptMemoryLimit20),
               N(10, SetupText.MemPromptMemoryLimit10)),
            // source: hint | CrSettings.cs comment (fkasad 17/10/2026, a setting for players fitting a local model) | ChatTemperaturePolicy
            Decimal("ChatTemperature", "Chat Temperature", SetupText.MemChatTemperature, ChatTemperaturePolicy.Min, ChatTemperaturePolicy.Max,
               D(0.4, SetupText.MemChatTemperature040),
               D(0.7, SetupText.MemChatTemperature070),
               D(1.0, SetupText.MemChatTemperature100)),
            // source: hint | CrSettings.cs:463 comment (avalanche24) | ReplyShapePolicy.cs:15-32 (Auto 0, Min 500, Max 16000)
            Number("ReplyTokenBudget", "Reply Token Budget", SetupText.MemReplyTokenBudget, 0, 16000,
               N(0, SetupText.MemReplyTokenBudget0),
               N(6000, SetupText.MemReplyTokenBudget6000),
               N(16000, SetupText.MemReplyTokenBudget16000)),
            // source: hint | CrSettings.cs comment (avalanche24 03/11/2026: "the presence penalty is killing my model's thought process") | PresencePenaltyPolicy
            Decimal("PresencePenalty", "Presence Penalty", SetupText.MemPresencePenalty, PresencePenaltyPolicy.Min, PresencePenaltyPolicy.Max,
               D(0.0, SetupText.MemPresencePenalty000),
               D(0.5, SetupText.MemPresencePenalty050),
               D(0.8, SetupText.MemPresencePenalty080)),
            // source: hint | LetterGenerationService.cs:363 (a timed-out letter is skipped) | BackgroundCallTimeout.cs:15 (floor)
            Number("LlmTimeoutSeconds", "LLM Response Timeout (s)", SetupText.MemLlmTimeoutSeconds, 15, 600,
               N(60, SetupText.MemLlmTimeoutSeconds60),
               N(120, SetupText.MemLlmTimeoutSeconds120),
               N(300, SetupText.MemLlmTimeoutSeconds300)),
            // source: hint | CrLlm.cs:116-118
            Switch("AllowOtherModsLlm", "Other mods may use my connection", SetupText.MemAllowOtherModsLlm),
            // source: hint | CrSettings.cs comment (the Prompt Composer, Gabriel 11/10/2026) | PromptProfileService (the list is
            // filled with the profiles found, so the guide asks it only when there are two or more)
            ChoiceFromTheMenu("PromptProfile", "Prompt Profile", SetupText.MemPromptProfile)
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Memory: title and button.</summary>
      public static readonly SetupLine MemTitle = L("MemTitle", "Memory and prompt setup");

      /// <summary>Memory: the opening window.</summary>
      public static readonly SetupLine MemIntro = L("MemIntro",
         "This guide sets how much of their past characters read before they answer, how long a reply may be, how long the mod waits for " +
         "one, and whether other mods may use your connection. (Everything a character reads before answering is called the prompt.)\n\n" +
         "These matter most when the AI runs on your own computer, above all a small or slow model. On a cloud model the defaults are " +
         "usually right.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Compress old memories.</summary>
      public static readonly SetupLine MemMemoryCompression = L("MemMemoryCompression",
         "Characters sum up their old, outdated memories of you in a short outline, so a long campaign doesn't make every reply heavier. " +
         "First meetings, recent events and grave moments are never dropped. It is on by default.\n\n" +
         "Keep it on if the AI runs on your own computer: a growing prompt is the usual reason replies get slow there. Turn it off if " +
         "another mod manages characters' memories, so Calradia Remembers does not sum up what that mod wrote.");

      /// <summary>Compress after (memories).</summary>
      public static readonly SetupLine MemMemoryCompressionThreshold = L("MemMemoryCompressionThreshold",
         "When a character holds this many memories of you, the old, outdated ones are summed up in a few lines, so they don't slow every " +
         "reply. The default is 24.\n\n" +
         "Change it if replies get slow as your campaign grows: a lower number sums up sooner.\n\n" +
         "Each summary is one small extra call to your AI.");

      /// <summary>Compress after: 12.</summary>
      public static readonly SetupLine MemMemoryCompressionThreshold12 = L("MemMemoryCompressionThreshold12", "Sum up early: shorter prompts for a local model, more extra calls.");

      /// <summary>Compress after: 24.</summary>
      public static readonly SetupLine MemMemoryCompressionThreshold24 = L("MemMemoryCompressionThreshold24", "(default) The usual balance.");

      /// <summary>Compress after: 40.</summary>
      public static readonly SetupLine MemMemoryCompressionThreshold40 = L("MemMemoryCompressionThreshold40", "Sum up late: fewer extra calls, longer prompts.");

      /// <summary>Memories in the prompt.</summary>
      public static readonly SetupLine MemPromptMemoryLimit = L("MemPromptMemoryLimit",
         "The most memories of you a character reads before each reply; the latest are kept. 0 means all of them (the Compact prompt keeps 6 " +
         "at most). Every memory stays saved: this only limits what is read.\n\n" +
         "Lower it if a small model on your own computer gets lost in a long campaign's history. The default is 0, all.");

      /// <summary>Memories in the prompt: 0.</summary>
      public static readonly SetupLine MemPromptMemoryLimit0 = L("MemPromptMemoryLimit0", "(default) All memories.");

      /// <summary>Memories in the prompt: 20.</summary>
      public static readonly SetupLine MemPromptMemoryLimit20 = L("MemPromptMemoryLimit20", "The latest 20.");

      /// <summary>Memories in the prompt: 10.</summary>
      public static readonly SetupLine MemPromptMemoryLimit10 = L("MemPromptMemoryLimit10", "The latest 10, for a small local model.");

      /// <summary>Reply Token Budget.</summary>
      public static readonly SetupLine MemReplyTokenBudget = L("MemReplyTokenBudget",
         "How long a character's reply may be, counted in tokens (small pieces of words). 0 is Auto: 3000, or 1200 with the Compact prompt; " +
         "below 500 counts as 500.\n\n" +
         "Change it if replies stop in the middle of a sentence: some models \"think\" before they answer, and that thinking uses the same " +
         "room. On a local server this room is shared with everything the character reads.\n\n" +
         "More room can cost a little more per reply.");

      /// <summary>Reply Token Budget: 0.</summary>
      public static readonly SetupLine MemReplyTokenBudget0 = L("MemReplyTokenBudget0", "(default) Auto: 3000, or 1200 in Compact.");

      /// <summary>Reply Token Budget: 6000.</summary>
      public static readonly SetupLine MemReplyTokenBudget6000 = L("MemReplyTokenBudget6000", "More room for a model that thinks before it answers.");

      /// <summary>Reply Token Budget: 16000.</summary>
      public static readonly SetupLine MemReplyTokenBudget16000 = L("MemReplyTokenBudget16000", "The most the menu allows.");

      /// <summary>LLM Response Timeout (s).</summary>
      public static readonly SetupLine MemLlmTimeoutSeconds = L("MemLlmTimeoutSeconds",
         "How many seconds the mod waits for an answer from your AI, in conversations and for letters and summaries. Letters and summaries " +
         "never wait less than 60. The default is 120.\n\n" +
         "Raise it if your AI is slow (a model on your own computer, or one that thinks before it answers) and its replies get given up: a " +
         "letter that runs out of time is skipped. Lower it to give up sooner. It applies immediately.");

      /// <summary>LLM Response Timeout: 60.</summary>
      public static readonly SetupLine MemLlmTimeoutSeconds60 = L("MemLlmTimeoutSeconds60", "Give up sooner, for a quick cloud model.");

      /// <summary>LLM Response Timeout: 120.</summary>
      public static readonly SetupLine MemLlmTimeoutSeconds120 = L("MemLlmTimeoutSeconds120", "(default) Two minutes.");

      /// <summary>LLM Response Timeout: 300.</summary>
      public static readonly SetupLine MemLlmTimeoutSeconds300 = L("MemLlmTimeoutSeconds300", "Five minutes, for a slow local model or one that thinks first.");

      /// <summary>Other mods may use my connection.</summary>
      public static readonly SetupLine MemAllowOtherModsLlm = L("MemAllowOtherModsLlm",
         "A mod built on Calradia Remembers (a diplomacy mod, say) can send its own requests to your AI, through your connection and key. " +
         "Each request is written in the log with the mod's name. It is on by default.\n\n" +
         "Turn it off if you don't want other mods using your AI and key. Off, none can, and they are told so.");

      /// <summary>Chat Temperature.</summary>
      public static readonly SetupLine MemChatTemperature = L("MemChatTemperature",
         "How varied characters' replies are. The default is 0.70.\n\n" +
         "Lower it if replies wander or a local model loses its character (above 1.0 it may). Raise it if replies feel so steady they repeat. " +
         "Reasoning models ignore it.\n\nIt applies at once.");

      /// <summary>Chat Temperature: 0.40.</summary>
      public static readonly SetupLine MemChatTemperature040 = L("MemChatTemperature040", "Steadier, more repetitive.");

      /// <summary>Chat Temperature: 0.70.</summary>
      public static readonly SetupLine MemChatTemperature070 = L("MemChatTemperature070", "(default) The usual balance.");

      /// <summary>Chat Temperature: 1.00.</summary>
      public static readonly SetupLine MemChatTemperature100 = L("MemChatTemperature100", "More surprising; past this a local model may lose its character.");

      /// <summary>Presence Penalty.</summary>
      public static readonly SetupLine MemPresencePenalty = L("MemPresencePenalty",
         "How hard replies avoid repeating the same words. The default is 0.50.\n\n" +
         "Set it to 0 on a local model, where it hurts: 0 sends none. Raise it if characters repeat themselves, but too high and a model may " +
         "drift off names. Reasoning models ignore it.");

      /// <summary>Presence Penalty: 0.00.</summary>
      public static readonly SetupLine MemPresencePenalty000 = L("MemPresencePenalty000", "None sent: for a local model.");

      /// <summary>Presence Penalty: 0.50.</summary>
      public static readonly SetupLine MemPresencePenalty050 = L("MemPresencePenalty050", "(default) The usual balance.");

      /// <summary>Presence Penalty: 0.80.</summary>
      public static readonly SetupLine MemPresencePenalty080 = L("MemPresencePenalty080", "More varied; may drift off names.");

      /// <summary>Prompt Profile.</summary>
      public static readonly SetupLine MemPromptProfile = L("MemPromptProfile",
         "Which set of instructions shapes what characters read before answering: the stock one, your own (in Custom/Prompts), or one " +
         "another mod ships (cr_prompts).\n\n" +
         "Change it if you or a mod wrote a profile you want to use. Stock (Calradia Remembers) is the reset: pick it to undo any profile.\n\n" +
         "The console command cr.prompt_check lists what each profile changes.");
   }
}
