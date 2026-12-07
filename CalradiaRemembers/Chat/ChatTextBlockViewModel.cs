// Code written by Gabriel Mailhot, 06/12/2026.
// One block of the player's laid-out text, in the review panel or in his sent bubble (Modslave, Discord 06/12/2026,
// "format parity"; Gabriel's ruling the same day: Shift+Enter makes paragraphs, "les asterix creent un nouveau bloc de
// texte violet"). Colour inside one text widget is impossible, so each block is a text widget of its own with its own
// colour. The blocks come from Logic.Chat.PlayerTextLayoutPolicy.Blocks.

#region

using CalradiaRemembers.Foundation;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Chat
{
   /// <summary>One coloured block of the player's text, shown as its own text widget.</summary>
   public sealed class ChatTextBlockViewModel : ViewModel
   {
      /// <summary>The gap above a block that starts a new paragraph.</summary>
      internal const float ParagraphGap = 12f;

      private string _text;
      private string _color;
      private float _topGap;

      public ChatTextBlockViewModel(string text, string color, float topGap)
      {
         _text = text ?? "";
         _color = color;
         _topGap = topGap;
      }

      /// <summary>The block's text.</summary>
      [DataSourceProperty]
      public string Text
      {
         get => _text;
         set
         {
            if (_text == value) return;
            _text = value;
            OnPropertyChangedWithValue(value);
         }
      }

      /// <summary>The block's colour (speech or gesture).</summary>
      [DataSourceProperty]
      public string Color
      {
         get => _color;
         set
         {
            if (_color == value) return;
            _color = value;
            OnPropertyChangedWithValue(value);
         }
      }

      /// <summary>The space above the block: a paragraph gap, or none.</summary>
      [DataSourceProperty]
      public float TopGap
      {
         get => _topGap;
         set
         {
            if (_topGap == value) return;
            _topGap = value;
            OnPropertyChangedWithValue(value);
         }
      }

      /// <summary>The Origin skin's sized message brush (the same as the line's, see ChatMessageViewModel).</summary>
      [DataSourceProperty]
      public string ClassicMessageFontBrush => "CR.ChatText.Classic." + ModSettings.ChatTextSizeStep;

      /// <summary>The Dark Leather skin's sized message brush.</summary>
      [DataSourceProperty]
      public string ManuscriptMessageFontBrush => "CR.ChatText.Manuscript." + ModSettings.ChatTextSizeStep;

      /// <summary>The council window's sized message brush.</summary>
      [DataSourceProperty]
      public string CouncilMessageFontBrush => "CR.ChatText.Council." + ModSettings.CouncilTextSizeStep;
   }
}
