// Code written by Gabriel Mailhot, 15/12/2026.
// What the inline-regard detector of regard-decisions.md counts. Its count is a WALL at zero (RatchetTests): one inline
// regard threshold and the suite is red. A false positive therefore does not cost a line of noise, it forces a rewrite of
// code that was right: RelationshipsBuilder.Build(sibling).IndexOf(clause) >= 0 was read as a regard threshold on
// 15/12/2026 because the builder's name holds "Relation", and it was rewritten with Contains to get past it. A false
// negative lets a duplicated rung back in unseen. Both directions are planted here.

#region

using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class RegardDecisionsMapTests
   {
      private const string Glue = @"
namespace CalradiaRemembers.Mapping
{
   internal sealed class Planted
   {
      private bool Position(Hero sibling, string clause) => RelationshipsBuilder.Build(sibling).IndexOf(clause) >= 0;
      private bool Counted(List<int> relations) => relations.Count() > 2;
      private bool Ordered(string relationA, string relationB) => relationA.CompareTo(relationB) < 0;
      private bool Ledger(NpcProfile profile) => profile.ReputationWithPlayer < -20;
      private bool Named(int relation) => relation >= 30;
   }
}";

      private static List<string> Found()
         => RegardDecisionsMap.InlineRegardComparisons(new[] {new SourceFile(Layer.Mod, "CalradiaRemembers/Mapping/Planted.cs", Glue)}).ToList();

      // STAKE: a position, a count or an order is never a point on the regard scale; counted as one, the wall at zero forces
      // a rewrite of right code (IndexOf to Contains, 15/12/2026) to get past a detector that misread a name.
      [Test]
      public void GIVEN_a_position_count_or_order_off_a_value_named_for_relation_WHEN_counted_THEN_it_is_not_a_regard_threshold()
      {
         List<string> found = Found();

         found.Should().NotContain(f => f.Contains("Planted.Position", StringComparison.Ordinal));
         found.Should().NotContain(f => f.Contains("Planted.Counted", StringComparison.Ordinal));
         found.Should().NotContain(f => f.Contains("Planted.Ordered", StringComparison.Ordinal));
      }

      // STAKE: a rung written in place (a ledger member or a value named for regard against a bare number) is the duplication
      // the wall exists to stop; the fix for the false positive must not blind it.
      [Test]
      public void GIVEN_regard_compared_inline_with_a_bare_number_WHEN_counted_THEN_each_is_found_with_how_it_was_recognised()
      {
         List<string> found = Found();

         found.Should().Contain("`Planted.Ledger`: `profile.ReputationWithPlayer < -20` (ledger)");
         found.Should().Contain("`Planted.Named`: `relation >= 30` (named)");
      }
   }
}
