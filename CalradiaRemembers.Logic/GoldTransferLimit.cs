// Code written by Gabriel Mailhot, 21/09/2026.
// The most gold one action may move, in ONE place.
//
// Found by reading docs/maps/constants.md with a critical eye (21/09/2026): the number 10000 lived in five places
// under four spellings. Two were bare literals in the bridge (give_gold and take_gold), which is where the rule is
// actually enforced; three were named constants in policies that only MIRROR it (BastardBlackmailPolicy,
// GoldPledgePolicy, HushMoneyPolicy). The blackmail policy's own doc explains why that is dangerous: a demand above
// what one take_gold can carry is structurally impayable, so the player's gold is taken and no silence is bought.
// Raising the literal in the bridge alone, or lowering it, was that bug waiting for somebody to need a bigger number.
//
// Each policy keeps its own constant, because each asks its own question (the most a pledge may be, the most a hush
// payment may be) and may one day want a LOWER ceiling. What they may never do is exceed this, and now they cannot
// drift from it without saying so.

namespace CalradiaRemembers.Logic
{
   /// <summary>The ceiling on a single gold transfer, enforced by the bridge and mirrored by every policy that prices one.</summary>
   public static class GoldTransferLimit
   {
      /// <summary>
      ///   The largest amount one take_gold, player's payment, pledge or levy may move: it stops a hallucinated figure from
      ///   emptying a purse, and a player from extracting a fortune in roleplay (Gabriel, 01/11/2026). What a character
      ///   gives away is bounded by GiftCeilingPolicy, and a sale by the worth of what is sold.
      /// </summary>
      public const int MaxSingleTransfer = 10000;

      /// <summary>
      ///   The words added to a transfer line when the ceiling, not the purse, held the sum back (tashmetu, Nexus,
      ///   16/10/2026: a player asked to give 20,000, gave 10,000, and thought the rest had gone missing). Empty
      ///   when the whole sum went, or when the purse was the limit.
      /// </summary>
      public static string CappedNote(int asked, int given)
         => IsCapped(asked, given) ? $", the most that can change hands at once" : "";

      /// <summary>Whether the ceiling, not the purse, held the sum back: what <see cref="CappedNote" /> says, as a key for an edge to word in the player's language.</summary>
      public static bool IsCapped(int asked, int given) => asked > MaxSingleTransfer && given == MaxSingleTransfer;
   }
}
