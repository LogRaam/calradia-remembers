// Code written by Gabriel Mailhot, 29/11/2026.
// The Chat window theme: the look and the sizes of the chat and council windows. Every explanation comes from the setting's
// hint in CrSettings.cs; none of these change what characters say.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>The chat and council windows: style, window sizes and text sizes.</summary>
      public static OptionGuide ChatWindow => new() {
         Id = "chatwindow", Title = SetupText.WindowTitle, Intro = SetupText.WindowIntro,
         Options = new List<OptionSpec> {
            // source: hint + default at CrSettings.cs:67
            Choice("ChatSkin", "Chat Window Style", SetupText.WindowChatSkin,
               Pick("ChatSkin", "Origin", "Origin", SetupText.WindowChatSkinOrigin),
               Pick("ChatSkin", "DarkLeather", "Dark Leather", SetupText.WindowChatSkinDarkLeather)),
            // source: hint
            Number("ChatTextSizePercent", "Chat Text Size (%)", SetupText.WindowChatTextSizePercent, 70, 130,
               N(85, SetupText.WindowChatTextSizePercent85), N(100, SetupText.WindowChatTextSizePercent100), N(115, SetupText.WindowChatTextSizePercent115)),
            // source: hint ("No effect on the Origin skin", hence asked only with Dark Leather)
            NumberWhen(d => Is(d, "ChatSkin", "Dark Leather"), "DarkLeatherZoomPercent", "Dark Leather Size (%)", SetupText.WindowDarkLeatherZoomPercent, 80, 140,
               N(100, SetupText.WindowDarkLeatherZoomPercent100), N(120, SetupText.WindowDarkLeatherZoomPercent120), N(140, SetupText.WindowDarkLeatherZoomPercent140)),
            // source: hint
            Number("CouncilZoomPercent", "Council Size (%)", SetupText.WindowCouncilZoomPercent, 60, 140,
               N(80, SetupText.WindowCouncilZoomPercent80), N(100, SetupText.WindowCouncilZoomPercent100), N(120, SetupText.WindowCouncilZoomPercent120)),
            // source: hint
            Number("CouncilTextSizePercent", "Council Text Size (%)", SetupText.WindowCouncilTextSizePercent, 70, 130,
               N(85, SetupText.WindowCouncilTextSizePercent85), N(100, SetupText.WindowCouncilTextSizePercent100), N(115, SetupText.WindowCouncilTextSizePercent115))
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Chat window: title and button.</summary>
      public static readonly SetupLine WindowTitle = L("WindowTitle", "Chat window setup");

      /// <summary>Chat window: the opening window.</summary>
      public static readonly SetupLine WindowIntro = L("WindowIntro",
         "This guide goes through the look of the conversation window and the council window: their style, their size on your screen, and the " +
         "size of their text.\n\n" +
         "None of these change how characters behave. They change only the window, so it fits your screen and reads easily.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Chat Window Style.</summary>
      public static readonly SetupLine WindowChatSkin = L("WindowChatSkin",
         "Chat Window Style is the look of the conversation window. Both styles are the same conversation, only the look differs.\n\n" +
         "Why change it: to pick the look you prefer. Dark Leather, the illuminated leather book, is the default; Origin is the original panel. " +
         "Applies on your next conversation.");

      /// <summary>Chat Window Style: Origin.</summary>
      public static readonly SetupLine WindowChatSkinOrigin = L("WindowChatSkinOrigin", "The original panel.");

      /// <summary>Chat Window Style: Dark Leather.</summary>
      public static readonly SetupLine WindowChatSkinDarkLeather = L("WindowChatSkinDarkLeather", "The illuminated leather book (default).");

      /// <summary>Chat Text Size (%).</summary>
      public static readonly SetupLine WindowChatTextSizePercent = L("WindowChatTextSizePercent",
         "Chat Text Size scales only the dialogue text in the chat window, not the window itself.\n\n" +
         "Why change it: a smaller value fits more words per line, a larger one reads easier. 100 is the shipped size. Applies on your next " +
         "conversation.");

      /// <summary>Chat Text Size: 85.</summary>
      public static readonly SetupLine WindowChatTextSizePercent85 = L("WindowChatTextSizePercent85", "Smaller: more words per line.");

      /// <summary>Chat Text Size: 100.</summary>
      public static readonly SetupLine WindowChatTextSizePercent100 = L("WindowChatTextSizePercent100", "The shipped size (default).");

      /// <summary>Chat Text Size: 115.</summary>
      public static readonly SetupLine WindowChatTextSizePercent115 = L("WindowChatTextSizePercent115", "Larger: reads easier.");

      /// <summary>Dark Leather Size (%).</summary>
      public static readonly SetupLine WindowDarkLeatherZoomPercent = L("WindowDarkLeatherZoomPercent",
         "Dark Leather Size scales the Dark Leather chat window. It has no effect on the Origin style, so it is asked only with Dark Leather.\n\n" +
         "Why change it: raise it on a high-resolution screen (1440p or more) if the book feels small or cramped. 100 is the shipped size.");

      /// <summary>Dark Leather Size: 100.</summary>
      public static readonly SetupLine WindowDarkLeatherZoomPercent100 = L("WindowDarkLeatherZoomPercent100", "The shipped size (default).");

      /// <summary>Dark Leather Size: 120.</summary>
      public static readonly SetupLine WindowDarkLeatherZoomPercent120 = L("WindowDarkLeatherZoomPercent120", "Larger, for a 1440p or larger screen.");

      /// <summary>Dark Leather Size: 140.</summary>
      public static readonly SetupLine WindowDarkLeatherZoomPercent140 = L("WindowDarkLeatherZoomPercent140", "The largest the menu allows.");

      /// <summary>Council Size (%).</summary>
      public static readonly SetupLine WindowCouncilZoomPercent = L("WindowCouncilZoomPercent",
         "Council Size scales the council window, independently of the chat window's size.\n\n" +
         "Why change it: the council book is wider, so on a 1440p or larger screen it can feel too big. Lower it if it overflows, raise it if " +
         "it feels small. 100 is the shipped size.");

      /// <summary>Council Size: 80.</summary>
      public static readonly SetupLine WindowCouncilZoomPercent80 = L("WindowCouncilZoomPercent80", "Smaller, if the council overflows your screen.");

      /// <summary>Council Size: 100.</summary>
      public static readonly SetupLine WindowCouncilZoomPercent100 = L("WindowCouncilZoomPercent100", "The shipped size (default).");

      /// <summary>Council Size: 120.</summary>
      public static readonly SetupLine WindowCouncilZoomPercent120 = L("WindowCouncilZoomPercent120", "Larger, if the council feels small.");

      /// <summary>Council Text Size (%).</summary>
      public static readonly SetupLine WindowCouncilTextSizePercent = L("WindowCouncilTextSizePercent",
         "Council Text Size scales only the dialogue text in the council (round-table) window, independently of the chat text size.\n\n" +
         "Why change it: to set the council's text apart from the chat's, smaller or larger. 100 is the shipped size. Applies to the next " +
         "council.");

      /// <summary>Council Text Size: 85.</summary>
      public static readonly SetupLine WindowCouncilTextSizePercent85 = L("WindowCouncilTextSizePercent85", "Smaller text.");

      /// <summary>Council Text Size: 100.</summary>
      public static readonly SetupLine WindowCouncilTextSizePercent100 = L("WindowCouncilTextSizePercent100", "The shipped size (default).");

      /// <summary>Council Text Size: 115.</summary>
      public static readonly SetupLine WindowCouncilTextSizePercent115 = L("WindowCouncilTextSizePercent115", "Larger text.");
   }
}
