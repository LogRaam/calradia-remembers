// Code written by Gabriel Mailhot, 06/12/2026.
// WHY: Modslave (Discord 06/12/2026): "I'd at least like to have the ability to provide format parity" with the NPC's
// paragraphed, coloured replies; his own text was one line with everything in asterisks. Bannerlord's text box cannot
// be multi-line (Gabriel tested it long ago), so Gabriel's ruling (06/12/2026): Shift+Enter puts a visible paragraph
// mark in the box, the review panel and the sent bubble show the text in blocks, "les asterix creent un nouveau bloc de
// texte violet", and what is sent is the box's content. This reads that content: the form sent to the transcript and
// the model (marks turned into real paragraph breaks), the blocks a panel or a bubble shows, and whether a message is
// an observation (`+plus signs+`, the player's senses, never an NPC beat: Gabriel 06/12/2026, built with 3.0.0).

#region

using System.Collections.Generic;
using System.Text;

#endregion

namespace CalradiaRemembers.Logic.Chat
{
   /// <summary>What a block of the player's text is.</summary>
   public enum PlayerTextBlockKind
   {
      /// <summary>What the player's character says (or anything outside asterisks).</summary>
      Speech,

      /// <summary>An *asterisk span*: what the player's character does.</summary>
      Gesture,

      /// <summary>A +plus span+: what the player observes, answered by his senses and never by a character.</summary>
      Observation
   }

   /// <summary>One block of the player's text as a panel or a bubble shows it.</summary>
   public sealed class PlayerTextBlock
   {
      /// <summary>Speech or gesture.</summary>
      public PlayerTextBlockKind Kind { get; init; }

      /// <summary>The block's text, trimmed, asterisks removed.</summary>
      public string Text { get; init; }

      /// <summary>True for the first block of a paragraph after the first one (a gap is shown above it).</summary>
      public bool StartsParagraph { get; init; }
   }

   /// <summary>What a message the player sends is, by its observation spans.</summary>
   public enum PlayerMessageKind
   {
      /// <summary>An ordinary turn of the conversation.</summary>
      Conversation,

      /// <summary>Only `+observation+` spans: it goes to the player's senses, never to an NPC.</summary>
      Observation,

      /// <summary>An observation with speech or a gesture beside it: only the observation can be sent.</summary>
      Mixed
   }

   /// <summary>Reads the player's typed text: paragraph marks, asterisk blocks and observation spans.</summary>
   public static class PlayerTextLayoutPolicy
   {
      /// <summary>The mark Shift+Enter puts in the box; it becomes a paragraph break when the message is sent.</summary>
      public const char ParagraphMark = '\u00B6';

      /// <summary>
      ///   The same mark where the game's font has no pilcrow (the Chinese, Japanese and Korean fonts have none, but all
      ///   have the vertical bar). Read as a paragraph break in every language: nobody types a bare bar in a role-play.
      /// </summary>
      public const char NarrowFontParagraphMark = '|';

      // The game's fonts with no pilcrow glyph (read in GUI/GauntletUI/Fonts, game 1.5.7: Galahad and the Fira Sans faces
      // have it; these three, mapped in for Korean, Japanese and Chinese, do not).
      private static readonly string[] FontsWithoutPilcrow = {"NanumGothicKR", "SourceHanSansJP", "simkai"};

      /// <summary>
      ///   The mark Shift+Enter should type in a box drawn with <paramref name="fontName" /> (the font the game maps in for
      ///   the current language): the pilcrow, or the vertical bar where the font cannot draw it.
      /// </summary>
      public static char MarkForFont(string fontName)
      {
         foreach (string f in FontsWithoutPilcrow)
            if (string.Equals(f, fontName, System.StringComparison.OrdinalIgnoreCase))
               return NarrowFontParagraphMark;

         return ParagraphMark;
      }

      /// <summary>
      ///   The text as it is sent (the transcript, the model, the bubble): each run of paragraph marks becomes one blank
      ///   line, spaces around it dropped, the ends trimmed. Text without a mark comes back trimmed, otherwise unchanged.
      /// </summary>
      public static string ToSent(string typed)
      {
         if (string.IsNullOrEmpty(typed)) return typed ?? "";
         if (typed.IndexOf(ParagraphMark) < 0 && typed.IndexOf(NarrowFontParagraphMark) < 0) return typed.Trim();

         var paragraphs = new List<string>();
         foreach (string part in typed.Split(ParagraphMark, NarrowFontParagraphMark))
         {
            string p = part.Trim();
            if (p.Length > 0) paragraphs.Add(p);
         }

         return string.Join("\n\n", paragraphs);
      }

      /// <summary>
      ///   The blocks to show for <paramref name="text" /> (typed, with marks, or sent, with line breaks): each paragraph cut
      ///   at its asterisk spans into speech and gesture blocks, in order. An asterisk still open (the player is typing
      ///   the gesture) makes the rest of its paragraph a gesture. Empty spans and empty paragraphs leave no block.
      /// </summary>
      public static IReadOnlyList<PlayerTextBlock> Blocks(string text)
      {
         var blocks = new List<PlayerTextBlock>();
         if (string.IsNullOrWhiteSpace(text)) return blocks;

         bool firstParagraph = true;
         foreach (string paragraph in Paragraphs(text))
         {
            bool startsParagraph = !firstParagraph;
            bool any = false;
            var current = new StringBuilder();
            bool inGesture = false;
            bool inObservation = false;

            void Flush()
            {
               string t = current.ToString().Trim();
               current.Clear();
               if (t.Length == 0) return;
               blocks.Add(new PlayerTextBlock
               {
                  Kind = inObservation ? PlayerTextBlockKind.Observation : inGesture ? PlayerTextBlockKind.Gesture : PlayerTextBlockKind.Speech,
                  Text = t,
                  StartsParagraph = startsParagraph && !any
               });
               any = true;
            }

            for (int k = 0; k < paragraph.Length; k++)
            {
               char c = paragraph[k];
               // A plus opens an observation where a word starts ("+I watch"), never inside "2+2" or before a space;
               // the next plus closes it. One still open (the player is typing it) runs to the paragraph's end.
               if (c == '+' && !inGesture && (inObservation || ((k == 0 || char.IsWhiteSpace(paragraph[k - 1])) && k + 1 < paragraph.Length && char.IsLetter(paragraph[k + 1]))))
               {
                  Flush();
                  inObservation = !inObservation;
                  continue;
               }

               if (c == '*' && !inObservation)
               {
                  Flush();
                  inGesture = !inGesture;
                  continue;
               }

               current.Append(c);
            }

            Flush();
            if (any) firstParagraph = false;
         }

         return blocks;
      }

      /// <summary>
      ///   True when the text needs blocks to be shown as written: more than one block, or a gesture. A plain one-paragraph
      ///   line keeps the ordinary single text.
      /// </summary>
      public static bool NeedsBlocks(string text)
      {
         IReadOnlyList<PlayerTextBlock> blocks = Blocks(text);

         return blocks.Count > 1 || (blocks.Count == 1 && blocks[0].Kind != PlayerTextBlockKind.Speech);
      }

      /// <summary>
      ///   Whether a message is a conversation turn, an observation, or both. An observation span opens on a plus sign at
      ///   the start of the text or after a space, closes on the next plus sign, and holds at least one letter: "2+2",
      ///   "+1" or a lone plus are not observations.
      /// </summary>
      public static PlayerMessageKind KindOf(string text)
      {
         if (string.IsNullOrWhiteSpace(text)) return PlayerMessageKind.Conversation;

         string rest = WithoutObservations(text, out int found);
         if (found == 0) return PlayerMessageKind.Conversation;

         return ToSent(rest).Trim().Length == 0 ? PlayerMessageKind.Observation : PlayerMessageKind.Mixed;
      }

      /// <summary>The observation spans of <paramref name="text" />, plus signs removed, joined by a space ("" when none).</summary>
      public static string ObservationPart(string text)
      {
         var parts = new List<string>();
         foreach ((int open, int close) in ObservationSpans(text ?? ""))
            parts.Add(text.Substring(open + 1, close - open - 1).Trim());

         return string.Join(" ", parts);
      }

      #region private

      private static IEnumerable<string> Paragraphs(string text)
      {
         string normalized = text.Replace("\r\n", "\n").Replace(ParagraphMark, '\n').Replace(NarrowFontParagraphMark, '\n');
         foreach (string p in normalized.Split('\n'))
            if (p.Trim().Length > 0)
               yield return p;
      }

      private static string WithoutObservations(string text, out int found)
      {
         var sb = new StringBuilder();
         int at = 0;
         found = 0;
         foreach ((int open, int close) in ObservationSpans(text))
         {
            sb.Append(text, at, open - at);
            at = close + 1;
            found++;
         }

         sb.Append(text, at, text.Length - at);

         return sb.ToString();
      }

      private static IEnumerable<(int open, int close)> ObservationSpans(string text)
      {
         int i = 0;
         while (i < text.Length)
         {
            int open = text.IndexOf('+', i);
            if (open < 0) yield break;

            bool opensHere = open == 0 || char.IsWhiteSpace(text[open - 1]) || text[open - 1] == ParagraphMark
                             || text[open - 1] == NarrowFontParagraphMark;
            int close = opensHere ? text.IndexOf('+', open + 1) : -1;
            if (close < 0)
            {
               i = open + 1;
               continue;
            }

            if (!HasLetter(text, open + 1, close))
            {
               i = open + 1;
               continue;
            }

            yield return (open, close);
            i = close + 1;
         }
      }

      private static bool HasLetter(string text, int from, int to)
      {
         for (int k = from; k < to; k++)
            if (char.IsLetter(text[k]))
               return true;

         return false;
      }

      #endregion
   }
}
