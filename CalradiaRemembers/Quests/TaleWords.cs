// Code written by Gabriel Mailhot, 02/12/2026.

#region

using System;
using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.AuthoredQuests;

#endregion

namespace CalradiaRemembers.Quests
{
   /// <summary>
   ///   A written tale's words as the player reads them, in the game's language when a std_*.xml carries that tale's id
   ///   (TaleTextIds) and in the tale's own English when not. The tale's {role} names are handed to the game's text
   ///   engine as variables (it matches them without regard to case), so a translator keeps every {role} where it fits
   ///   the sentence. Built when shown, never kept.
   /// </summary>
   internal static class TaleWords
   {
      /// <summary>The line with this id, names filled; the English as written when the player's language has no text for the id.</summary>
      internal static string Of(AuthoredQuestRun run, string id, string english)
      {
         if (string.IsNullOrWhiteSpace(english)) return english;

         (string, object)[] names = run?.BoundNames?.Select(kv => (kv.Key, (object) kv.Value)).ToArray() ?? Array.Empty<(string, object)>();

         return CrText.T("{=" + id + "}" + english, names);
      }

      /// <summary>The tale's name, as the journal and the popups show it.</summary>
      internal static string Title(AuthoredQuest q) => Of(null, TaleTextIds.Title(q.Id), q.Title);
   }
}
