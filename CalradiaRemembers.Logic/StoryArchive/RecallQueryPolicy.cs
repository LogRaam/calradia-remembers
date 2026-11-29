// Code written by Gabriel Mailhot, 29/11/2026.
// Bhelogan (Discord, 29/11/2026): "Round table turns and composed openings pass null, so Long Memory is skipped. The topic or
// last few lines could be the query." A round-table turn answers the talk under way, not a player's line: what was just said
// is what the speaker would remember earlier words about. A composed opening is left without a query: nothing has been said
// yet, and its premise is written by the model in the same call, so there is nothing to search with before it.
//
// If this is wrong: at the round table a character never recalls what was said to them in an earlier talk, however plainly the
// table speaks of it; or a query too long drowns the search in every word of the evening.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.StoryArchive
{
   /// <summary>What a turn with no player line searches earlier words with. Pure.</summary>
   public static class RecallQueryPolicy
   {
      /// <summary>The last lines of the talk under way that make the query: about one exchange around the table.</summary>
      public const int RecentLines = 3;

      /// <summary>The last <see cref="RecentLines" /> lines said, oldest first, one per line; null when nothing has been said.</summary>
      public static string FromRecentLines(IEnumerable<string> lines)
      {
         List<string> said = (lines ?? Enumerable.Empty<string>()).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();

         return said.Count == 0 ? null : string.Join("\n", said.Skip(System.Math.Max(0, said.Count - RecentLines)));
      }
   }
}
