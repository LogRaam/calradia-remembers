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
         "This guide sets the look of the conversation window and the council window: their style, their size on your screen, and the size " +
         "of their text.\n\n" +
         "None of these change how characters behave. They only make the window fit your screen and read easily.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Chat Window Style.</summary>
      public static readonly SetupLine WindowChatSkin = L("WindowChatSkin",
         "The look of the conversation window. Both styles show the same conversation; only the look differs. Dark Leather, the illuminated " +
         "leather book, is the default; Origin is the original panel.\n\n" +
         "Change it to pick the look you prefer. It applies on your next conversation.");

      /// <summary>Chat Window Style: Origin.</summary>
      public static readonly SetupLine WindowChatSkinOrigin = L("WindowChatSkinOrigin", "The original panel.");

      /// <summary>Chat Window Style: Dark Leather.</summary>
      public static readonly SetupLine WindowChatSkinDarkLeather = L("WindowChatSkinDarkLeather", "The illuminated leather book (default).");

      /// <summary>Chat Text Size (%).</summary>
      public static readonly SetupLine WindowChatTextSizePercent = L("WindowChatTextSizePercent",
         "Makes the dialogue text in the chat window smaller or larger. The window itself keeps its size.\n\n" +
         "Go smaller to fit more words on each line, larger to read more easily. 100 is the shipped size. It applies on your next " +
         "conversation.");

      /// <summary>Chat Text Size: 85.</summary>
      public static readonly SetupLine WindowChatTextSizePercent85 = L("WindowChatTextSizePercent85", "Smaller: more words per line.");

      /// <summary>Chat Text Size: 100.</summary>
      public static readonly SetupLine WindowChatTextSizePercent100 = L("WindowChatTextSizePercent100", "The shipped size (default).");

      /// <summary>Chat Text Size: 115.</summary>
      public static readonly SetupLine WindowChatTextSizePercent115 = L("WindowChatTextSizePercent115", "Larger: easier to read.");

      /// <summary>Dark Leather Size (%).</summary>
      public static readonly SetupLine WindowDarkLeatherZoomPercent = L("WindowDarkLeatherZoomPercent",
         "Makes the whole Dark Leather chat window smaller or larger. It has no effect on the Origin style, so it is asked only with Dark " +
         "Leather.\n\n" +
         "Raise it if the book looks small or cramped on a high-resolution screen (1440p or more). 100 is the shipped size.");

      /// <summary>Dark Leather Size: 100.</summary>
      public static readonly SetupLine WindowDarkLeatherZoomPercent100 = L("WindowDarkLeatherZoomPercent100", "The shipped size (default).");

      /// <summary>Dark Leather Size: 120.</summary>
      public static readonly SetupLine WindowDarkLeatherZoomPercent120 = L("WindowDarkLeatherZoomPercent120", "Larger, for a 1440p or larger screen.");

      /// <summary>Dark Leather Size: 140.</summary>
      public static readonly SetupLine WindowDarkLeatherZoomPercent140 = L("WindowDarkLeatherZoomPercent140", "The largest the menu allows.");

      /// <summary>Council Size (%).</summary>
      public static readonly SetupLine WindowCouncilZoomPercent = L("WindowCouncilZoomPercent",
         "Makes the council window smaller or larger, separately from the chat window.\n\n" +
         "The council book is wider, so on a 1440p or larger screen it can feel too big. Lower it if it spills off your screen, raise it if " +
         "it feels small. 100 is the shipped size.");

      /// <summary>Council Size: 80.</summary>
      public static readonly SetupLine WindowCouncilZoomPercent80 = L("WindowCouncilZoomPercent80", "Smaller, if the council spills off your screen.");

      /// <summary>Council Size: 100.</summary>
      public static readonly SetupLine WindowCouncilZoomPercent100 = L("WindowCouncilZoomPercent100", "The shipped size (default).");

      /// <summary>Council Size: 120.</summary>
      public static readonly SetupLine WindowCouncilZoomPercent120 = L("WindowCouncilZoomPercent120", "Larger, if the council feels small.");

      /// <summary>Council Text Size (%).</summary>
      public static readonly SetupLine WindowCouncilTextSizePercent = L("WindowCouncilTextSizePercent",
         "Makes the dialogue text in the council (round-table) window smaller or larger, separately from the chat text.\n\n" +
         "Change it if you want the council's text smaller or larger than the chat's. 100 is the shipped size. It applies to the next " +
         "council.");

      /// <summary>Council Text Size: 85.</summary>
      public static readonly SetupLine WindowCouncilTextSizePercent85 = L("WindowCouncilTextSizePercent85", "Smaller text.");

      /// <summary>Council Text Size: 100.</summary>
      public static readonly SetupLine WindowCouncilTextSizePercent100 = L("WindowCouncilTextSizePercent100", "The shipped size (default).");

      /// <summary>Council Text Size: 115.</summary>
      public static readonly SetupLine WindowCouncilTextSizePercent115 = L("WindowCouncilTextSizePercent115", "Larger text.");
   }
}
