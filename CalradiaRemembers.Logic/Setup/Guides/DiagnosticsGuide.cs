// Code written by Gabriel Mailhot, 29/11/2026.
// The Diagnostics theme (MCM group Diagnostics). Every explanation comes from the setting's own hint in CrSettings.cs; the
// "why" is the one the hint gives (a bug report, watching the mod live, reading a campaign back) and nothing more.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>Logs, reports and transcripts.</summary>
      public static OptionGuide Diagnostics => new() {
         Id = "diagnostics", Title = SetupText.DiagTitle, Intro = SetupText.DiagIntro,
         Options = new List<OptionSpec> {
            Switch("EnableLogging", "Enable File Logging", SetupText.DiagEnableLogging),
            Switch("VerboseLogging", "Verbose Logging", SetupText.DiagVerboseLogging, d => On(d, "EnableLogging")),
            Switch("EnableScreenLogging", "Enable On-Screen Logging", SetupText.DiagEnableScreenLogging),
            Switch("ShowReportButton", "Report button in the chat", SetupText.DiagShowReportButton),
            Switch("WriteConversationLog", "Write a conversation log", SetupText.DiagWriteConversationLog),
            Switch("StoryLogging", "Story Log", SetupText.DiagStoryLogging),
            Switch("ReportUnsupportedActions", "Report unsupported actions", SetupText.DiagReportUnsupportedActions)
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Diagnostics: title and button.</summary>
      public static readonly SetupLine DiagTitle = L("DiagTitle", "Diagnostics setup");

      /// <summary>Diagnostics: the opening window.</summary>
      public static readonly SetupLine DiagIntro = L("DiagIntro",
         "This guide goes through what Calradia Remembers writes down about itself: its log, the report button, and the transcripts of your talks.\n\n" +
         "None of these change how characters behave. They help when something goes wrong, or when you want to read your campaign back.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Enable File Logging.</summary>
      public static readonly SetupLine DiagEnableLogging = L("DiagEnableLogging",
         "Enable File Logging writes what the mod does to CalradiaRemembers.log, in your Logs folder. Only the last two sessions are kept, so the file " +
         "never grows without bound.\n\nWhy turn it on: to send a bug report. The log is what lets a problem be found. It is off by default.");

      /// <summary>Verbose Logging.</summary>
      public static readonly SetupLine DiagVerboseLogging = L("DiagVerboseLogging",
         "Verbose Logging also writes the full prompt and the full reply of every exchange into the log. It needs Enable File Logging.\n\n" +
         "Why turn it on: when a report must show exactly what a character was told. It floods the log, so turn it off again once the report is sent.");

      /// <summary>Enable On-Screen Logging.</summary>
      public static readonly SetupLine DiagEnableScreenLogging = L("DiagEnableScreenLogging",
         "Enable On-Screen Logging also prints the mod's diagnostics as messages at the top left of the screen.\n\n" +
         "Why turn it on: to watch the mod live. The stream can crowd the screen during play, and the file log is the better channel for a bug report, " +
         "so it is off by default.");

      /// <summary>Report button in the chat.</summary>
      public static readonly SetupLine DiagShowReportButton = L("DiagShowReportButton",
         "The Report button in the chat window lets you describe a problem; you then see the whole report (the conversation, prompts, replies and log), " +
         "saved to a file you can share on Discord and written into the log. Nothing is sent by itself.\n\n" +
         "It is on by default. Why turn it off: if you never report problems and want the chat window without it.");

      /// <summary>Write a conversation log.</summary>
      public static readonly SetupLine DiagWriteConversationLog = L("DiagWriteConversationLog",
         "Write a conversation log saves each chat, when it closes, to a Markdown file in the \"CR Conversations\" folder beside the log: the scene, then " +
         "why each turn went as it did (models, cost, deeds done or refused, fallbacks). No keys, no prompts.\n\n" +
         "Why turn it on: to understand why a talk went as it did, or to share one without its prompts. Off by default.");

      /// <summary>Story Log.</summary>
      public static readonly SetupLine DiagStoryLogging = L("DiagStoryLogging",
         "Story Log writes a clean transcript of every conversation and letter to CalradiaRemembers_story.log in your Logs folder. No timestamps, no " +
         "noise: it reads like a novel.\n\nWhy turn it on: to keep your campaign's talks and letters as a story you can read later. Off by default.");

      /// <summary>Report unsupported actions.</summary>
      public static readonly SetupLine DiagReportUnsupportedActions = L("DiagReportUnsupportedActions",
         "Report unsupported actions shows a note in the chat when a character tries a deed the mod does not support yet. Every such attempt is logged " +
         "to CalradiaRemembers_unknown_actions.log either way.\n\n" +
         "Why turn it on: to see when it happens, and send that log to ask for the deed to be supported. Off by default.");
   }
}
