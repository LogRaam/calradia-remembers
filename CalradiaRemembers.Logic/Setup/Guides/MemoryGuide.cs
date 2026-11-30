// Code written by Gabriel Mailhot, 29/11/2026.
// The Memory and prompt theme (part of MCM group Prompt & Memory). Every explanation comes from the setting's hint, the player
// report above it in CrSettings.cs, or the code that reads it; the source is named above each setting.

#region

using System.Collections.Generic;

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
            // source: hint | CrSettings.cs:463 comment (avalanche24) | ReplyShapePolicy.cs:15-32 (Auto 0, Min 500, Max 16000)
            Number("ReplyTokenBudget", "Reply Token Budget", SetupText.MemReplyTokenBudget, 0, 16000,
               N(0, SetupText.MemReplyTokenBudget0),
               N(6000, SetupText.MemReplyTokenBudget6000),
               N(16000, SetupText.MemReplyTokenBudget16000)),
            // source: hint | LetterGenerationService.cs:363 (a timed-out letter is skipped) | BackgroundCallTimeout.cs:15 (floor)
            Number("LlmTimeoutSeconds", "LLM Response Timeout (s)", SetupText.MemLlmTimeoutSeconds, 15, 600,
               N(60, SetupText.MemLlmTimeoutSeconds60),
               N(120, SetupText.MemLlmTimeoutSeconds120),
               N(300, SetupText.MemLlmTimeoutSeconds300)),
            // source: hint | CrLlm.cs:116-118
            Switch("AllowOtherModsLlm", "Other mods may use my connection", SetupText.MemAllowOtherModsLlm)
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Memory: title and button.</summary>
      public static readonly SetupLine MemTitle = L("MemTitle", "Memory and prompt setup");

      /// <summary>Memory: the opening window.</summary>
      public static readonly SetupLine MemIntro = L("MemIntro",
         "This guide goes through how much of their past characters read before they answer, how long a reply may be, how long the mod waits for one, " +
         "and whether other mods may use your connection.\n\n" +
         "These matter most on a small or slow local model. On a cloud model the defaults are usually right.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Compress old memories.</summary>
      public static readonly SetupLine MemMemoryCompression = L("MemMemoryCompression",
         "Compress old memories lets characters fold old, superseded memories into a short outline, so a long campaign stops inflating every prompt. " +
         "First meetings, recent events and grave moments are never dropped. It is on by default.\n\n" +
         "Why change it: a growing prompt is the usual cause of slow replies on a local model, so keep it on there. Turn it off if you hand memory " +
         "management to another mod, so Calradia Remembers does not fold what that mod wrote.");

      /// <summary>Compress after (memories).</summary>
      public static readonly SetupLine MemMemoryCompressionThreshold = L("MemMemoryCompressionThreshold",
         "Compress after sets how many memories a character holds before old, superseded ones are folded into an outline. The default is 24.\n\n" +
         "Why change it: a player on a local model found that 24 came too late, the prompt had already grown too long. Lower keeps prompts short. " +
         "Each fold costs one background call to your model.");

      /// <summary>Compress after: 12.</summary>
      public static readonly SetupLine MemMemoryCompressionThreshold12 = L("MemMemoryCompressionThreshold12", "Fold early: short prompts for a local model, more background calls.");

      /// <summary>Compress after: 24.</summary>
      public static readonly SetupLine MemMemoryCompressionThreshold24 = L("MemMemoryCompressionThreshold24", "(default) The usual balance.");

      /// <summary>Compress after: 40.</summary>
      public static readonly SetupLine MemMemoryCompressionThreshold40 = L("MemMemoryCompressionThreshold40", "Fold late: fewer background calls, longer prompts.");

      /// <summary>Memories in the prompt.</summary>
      public static readonly SetupLine MemPromptMemoryLimit = L("MemPromptMemoryLimit",
         "Memories in the prompt is the most memories of you a character reads in each prompt; the latest are kept. 0 means all of them (the Compact " +
         "prompt keeps 6 at most). It only trims the prompt: every memory stays saved.\n\n" +
         "Why change it: a player's local model drowned in a long history past 16k. Lower it if a small local model struggles with a long " +
         "campaign. The default is 0, all.");

      /// <summary>Memories in the prompt: 0.</summary>
      public static readonly SetupLine MemPromptMemoryLimit0 = L("MemPromptMemoryLimit0", "(default) All memories.");

      /// <summary>Memories in the prompt: 20.</summary>
      public static readonly SetupLine MemPromptMemoryLimit20 = L("MemPromptMemoryLimit20", "The latest 20.");

      /// <summary>Memories in the prompt: 10.</summary>
      public static readonly SetupLine MemPromptMemoryLimit10 = L("MemPromptMemoryLimit10", "The latest 10, for a small local model.");

      /// <summary>Reply Token Budget.</summary>
      public static readonly SetupLine MemReplyTokenBudget = L("MemReplyTokenBudget",
         "Reply Token Budget is the most tokens a conversation reply may use. 0 is Auto: 3000, or 1200 with the Compact prompt. A value below 500 is " +
         "raised to 500.\n\n" +
         "Why change it: a reasoning model counts its thinking in this budget. A player's local reasoning model was cut off mid-thought at 1200. " +
         "Raise it if replies stop mid-thought. On a local server it shares the context window with the prompt.");

      /// <summary>Reply Token Budget: 0.</summary>
      public static readonly SetupLine MemReplyTokenBudget0 = L("MemReplyTokenBudget0", "(default) Auto: 3000, or 1200 in Compact.");

      /// <summary>Reply Token Budget: 6000.</summary>
      public static readonly SetupLine MemReplyTokenBudget6000 = L("MemReplyTokenBudget6000", "More room for a reasoning model's thinking.");

      /// <summary>Reply Token Budget: 16000.</summary>
      public static readonly SetupLine MemReplyTokenBudget16000 = L("MemReplyTokenBudget16000", "The most the menu allows.");

      /// <summary>LLM Response Timeout (s).</summary>
      public static readonly SetupLine MemLlmTimeoutSeconds = L("MemLlmTimeoutSeconds",
         "LLM Response Timeout is how long the mod waits for a reply, in seconds, in conversations and for letters and summaries. Letters and summaries " +
         "never wait less than 60. The default is 120.\n\n" +
         "Why change it: raise it for a slow local or reasoning model, whose replies would otherwise be given up (a letter that times out is skipped). " +
         "Lower it to fail fast. It applies immediately.");

      /// <summary>LLM Response Timeout: 60.</summary>
      public static readonly SetupLine MemLlmTimeoutSeconds60 = L("MemLlmTimeoutSeconds60", "Fail fast on a quick cloud model.");

      /// <summary>LLM Response Timeout: 120.</summary>
      public static readonly SetupLine MemLlmTimeoutSeconds120 = L("MemLlmTimeoutSeconds120", "(default) Two minutes.");

      /// <summary>LLM Response Timeout: 300.</summary>
      public static readonly SetupLine MemLlmTimeoutSeconds300 = L("MemLlmTimeoutSeconds300", "Five minutes, for a slow local or reasoning model.");

      /// <summary>Other mods may use my connection.</summary>
      public static readonly SetupLine MemAllowOtherModsLlm = L("MemAllowOtherModsLlm",
         "Other mods may use my connection lets a mod built on Calradia Remembers (a diplomacy mod, say) send its own requests through your model and " +
         "key. Each request is logged with the mod's name. It is on by default.\n\n" +
         "Why turn it off: if you do not want other mods sending requests through your model and key. Off, none can, and they are told so.");
   }
}
