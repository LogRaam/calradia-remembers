// Code written by Gabriel Mailhot, 06/12/2026.
// PlayerTextLayoutPolicy reads what the player typed in the one-line chat box: Shift+Enter's paragraph marks, the
// *asterisk* gestures shown as blocks of their own, and the `+observation+` spans that go to the player's senses instead
// of an NPC. Modslave (Discord 06/12/2026) wanted "format parity" with the NPC's paragraphed replies; Gabriel ruled the
// marks, the blocks and the observations the same evening. If the sent form is wrong, the model reads stray pilcrows or
// a run-on line; if the blocks are wrong, the panel and the bubble show the player's text cut in the wrong places; if
// the observation reading is wrong, a thought reaches an NPC, or "2+2" stops being an ordinary line.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.Chat;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Chat
{
   [TestFixture]
   public sealed class PlayerTextLayoutPolicyTests
   {
      private const char P = PlayerTextLayoutPolicy.ParagraphMark;

      // STAKE: the model and the transcript would read the pilcrows themselves instead of paragraphs.
      [Test]
      public void GIVEN_paragraph_marks_WHEN_the_message_is_sent_THEN_each_becomes_one_blank_line()
      {
         string sent = PlayerTextLayoutPolicy.ToSent($"Hello there. {P} *I lean back* {P}{P} Well?");

         sent.Should().Be("Hello there.\n\n*I lean back*\n\nWell?");
      }

      // STAKE: a mark pressed by habit at the start or the end would send empty paragraphs.
      [Test]
      public void GIVEN_marks_at_the_ends_WHEN_the_message_is_sent_THEN_no_empty_paragraph_is_left()
      {
         PlayerTextLayoutPolicy.ToSent($"{P} Hello {P}").Should().Be("Hello");
      }

      // STAKE: Chinese, Japanese and Korean fonts have no pilcrow; their players must get the same breaks.
      [Test]
      public void GIVEN_the_narrow_font_mark_WHEN_the_message_is_sent_THEN_it_breaks_the_paragraph_too()
      {
         PlayerTextLayoutPolicy.ToSent("Hello|*I nod*").Should().Be("Hello\n\n*I nod*");
      }

      // STAKE: a pilcrow typed in a font that cannot draw it shows the player nothing where his break is.
      [Test]
      public void GIVEN_the_font_of_the_language_WHEN_the_mark_is_chosen_THEN_fonts_without_a_pilcrow_get_the_bar()
      {
         PlayerTextLayoutPolicy.MarkForFont("Galahad").Should().Be(PlayerTextLayoutPolicy.ParagraphMark);
         PlayerTextLayoutPolicy.MarkForFont("simkai").Should().Be(PlayerTextLayoutPolicy.NarrowFontParagraphMark);
         PlayerTextLayoutPolicy.MarkForFont("SourceHanSansJP").Should().Be(PlayerTextLayoutPolicy.NarrowFontParagraphMark);
      }

      // STAKE: an ordinary line must reach the model exactly as typed.
      [Test]
      public void GIVEN_no_mark_WHEN_the_message_is_sent_THEN_it_is_only_trimmed()
      {
         PlayerTextLayoutPolicy.ToSent("  *I nod* Fine.  ").Should().Be("*I nod* Fine.");
      }

      // STAKE: Gabriel's ruling: "les asterix creent un nouveau bloc"; the gesture must stand apart, in order.
      [Test]
      public void GIVEN_speech_around_a_gesture_WHEN_cut_into_blocks_THEN_the_gesture_is_its_own_block_in_order()
      {
         var blocks = PlayerTextLayoutPolicy.Blocks("Hello. *I nod slowly* Fine.");

         blocks.Select(b => (b.Kind, b.Text)).Should().Equal(
            (PlayerTextBlockKind.Speech, "Hello."),
            (PlayerTextBlockKind.Gesture, "I nod slowly"),
            (PlayerTextBlockKind.Speech, "Fine."));
         blocks.Should().OnlyContain(b => !b.StartsParagraph);
      }

      // STAKE: the panel and a resumed chat read the sent form; paragraphs must show with a gap either way.
      [Test]
      public void GIVEN_two_paragraphs_typed_or_sent_WHEN_cut_into_blocks_THEN_the_second_starts_a_paragraph()
      {
         foreach (string text in new[] {$"Hello.{P}*I sit*", "Hello.\n\n*I sit*"})
         {
            var blocks = PlayerTextLayoutPolicy.Blocks(text);

            blocks.Select(b => (b.Kind, b.Text, b.StartsParagraph)).Should().Equal(
               (PlayerTextBlockKind.Speech, "Hello.", false),
               (PlayerTextBlockKind.Gesture, "I sit", true));
         }
      }

      // STAKE: while the player is typing a gesture, the panel must already show it as one.
      [Test]
      public void GIVEN_an_asterisk_still_open_WHEN_cut_into_blocks_THEN_the_rest_of_the_paragraph_is_a_gesture()
      {
         var blocks = PlayerTextLayoutPolicy.Blocks("Hello. *I reach for the");

         blocks.Last().Kind.Should().Be(PlayerTextBlockKind.Gesture);
         blocks.Last().Text.Should().Be("I reach for the");
      }

      // STAKE: a stray pair of asterisks or blank paragraphs would show empty bubbles.
      [Test]
      public void GIVEN_empty_spans_and_paragraphs_WHEN_cut_into_blocks_THEN_they_leave_nothing()
      {
         PlayerTextLayoutPolicy.Blocks($"** {P}{P} Hi").Select(b => b.Text).Should().Equal("Hi");
      }

      // STAKE: a plain line must keep the ordinary bubble; only a laid-out one takes blocks.
      [Test]
      public void GIVEN_a_plain_line_or_a_laid_out_one_WHEN_asked_if_it_needs_blocks_THEN_only_the_laid_out_one_does()
      {
         PlayerTextLayoutPolicy.NeedsBlocks("Good evening, my lord.").Should().BeFalse();
         PlayerTextLayoutPolicy.NeedsBlocks("*I bow*").Should().BeTrue();
         PlayerTextLayoutPolicy.NeedsBlocks("Good evening.\n\nMy lord.").Should().BeTrue();
      }

      // STAKE: an observation alone goes to the player's senses, never to an NPC (Gabriel 06/12/2026).
      [Test]
      public void GIVEN_only_an_observation_WHEN_its_kind_is_read_THEN_it_is_an_observation_and_its_words_are_kept()
      {
         const string text = "+I look around, is there a weapon I could use?+";

         PlayerTextLayoutPolicy.KindOf(text).Should().Be(PlayerMessageKind.Observation);
         PlayerTextLayoutPolicy.ObservationPart(text).Should().Be("I look around, is there a weapon I could use?");
      }

      // STAKE: Gabriel: "le ++ ne devrait pas se melanger a la conversation"; a mixed message must be caught before sending.
      [Test]
      public void GIVEN_an_observation_beside_speech_WHEN_its_kind_is_read_THEN_it_is_mixed()
      {
         PlayerTextLayoutPolicy.KindOf("+Is Bob nervous?+ *I step back* \"Calm down, Bob.\"").Should().Be(PlayerMessageKind.Mixed);
      }

      // STAKE: arithmetic or a "+1" in an ordinary line must not turn it into an observation.
      [Test]
      public void GIVEN_plus_signs_that_open_no_observation_WHEN_its_kind_is_read_THEN_it_stays_a_conversation()
      {
         PlayerTextLayoutPolicy.KindOf("Two+two is four, +1 to that.").Should().Be(PlayerMessageKind.Conversation);
         PlayerTextLayoutPolicy.KindOf("A lone + here.").Should().Be(PlayerMessageKind.Conversation);
         PlayerTextLayoutPolicy.KindOf("+ 3 +").Should().Be(PlayerMessageKind.Conversation);
      }

      // STAKE: the review panel shows the observation apart, in its own colour, before it is sent (Gabriel: "le ++ ne devrait pas se melanger").
      [Test]
      public void GIVEN_an_observation_beside_speech_WHEN_it_is_laid_out_THEN_the_observation_is_its_own_block()
      {
         IReadOnlyList<PlayerTextBlock> blocks = PlayerTextLayoutPolicy.Blocks("Hello there. +I watch his hands+");

         blocks.Select(b => b.Kind).Should().Equal(PlayerTextBlockKind.Speech, PlayerTextBlockKind.Observation);
         blocks[1].Text.Should().Be("I watch his hands");
         PlayerTextLayoutPolicy.NeedsBlocks("+I look around+").Should().BeTrue();
      }

      // STAKE: arithmetic and stray plus signs in an ordinary line must stay speech, not turn grey-green.
      [Test]
      public void GIVEN_plus_signs_that_open_no_observation_WHEN_laid_out_THEN_the_line_stays_speech()
      {
         PlayerTextLayoutPolicy.Blocks("Two+two is four, and + 3 more.").Should().OnlyContain(b => b.Kind == PlayerTextBlockKind.Speech);
      }
   }
}
