// Code written by Gabriel Mailhot, 08/12/2026.
// The director channel's recogniser (Wendy, Discord 08/12/2026): a typed [OOC: ...] is the player stepping out to ask the
// story's omniscient voice. What breaks if it is wrong: an in-character line read as an OOC query (the scene stops for a
// look that should have been a beat), or a real [OOC: ...] missed (the player's question falls back to an ordinary reply
// and the feature never fires). These pin the bracket-and-tag recognition, the "[OOColor]" false positive it must reject,
// and the question it pulls out.

#region

using CalradiaRemembers.Logic.Perception;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Perception
{
   [TestFixture]
   public sealed class DirectorQueryPolicyTests
   {
      // STAKE: the whole feature fires on this. A bracketed, OOC-tagged line is a director query, in any case and with stray
      // spaces, or the player's "[OOC: ...]" (which Wendy found works) would be treated as ordinary speech.
      [TestCase("[OOC: what is he plotting?]")]
      [TestCase("[ooc: where did he go after he left?]")]
      [TestCase("[OOC what passed while I slept]")]
      [TestCase("   [OOC: x]   ")]
      public void GIVEN_a_bracketed_ooc_line_WHEN_asked_THEN_it_is_a_director_query(string line)
      {
         DirectorQueryPolicy.IsDirectorQuery(line).Should().BeTrue();
      }

      // STAKE: an in-character line, plain speech, or a bracket that only starts with the letters OOC ("[OOColor]") must NOT
      // be hijacked as a director query, or ordinary play would keep dropping into the OOC channel.
      [TestCase("+I glance at his face+")]
      [TestCase("Hello there.")]
      [TestCase("[not a query]")]
      [TestCase("[OOColor of the sky]")]
      [TestCase("")]
      [TestCase(null)]
      public void GIVEN_anything_but_an_ooc_line_WHEN_asked_THEN_it_is_not_a_director_query(string line)
      {
         DirectorQueryPolicy.IsDirectorQuery(line).Should().BeFalse();
      }

      // STAKE: the director must be handed the real question, with the wrapper stripped, however it was punctuated.
      [TestCase("[OOC: what is he plotting?]", "what is he plotting?")]
      [TestCase("[ooc where did he go]", "where did he go")]
      [TestCase("  [OOC:   trimmed  ]  ", "trimmed")]
      public void GIVEN_a_director_query_WHEN_extracting_THEN_the_question_comes_out_clean(string line, string expected)
      {
         DirectorQueryPolicy.Extract(line).Should().Be(expected);
      }

      // STAKE: an empty [OOC:] (or a non-query) yields no question, so the caller sends nothing blank to the director.
      [TestCase("[OOC:]")]
      [TestCase("[OOC: ]")]
      [TestCase("ordinary speech")]
      [TestCase(null)]
      public void GIVEN_no_question_WHEN_extracting_THEN_it_returns_null(string line)
      {
         DirectorQueryPolicy.Extract(line).Should().BeNull();
      }
   }
}
