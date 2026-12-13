// Code written by Gabriel Mailhot, 12/12/2026.
// What the player may do to a character's memories from the chat's Memories panel. Coffee (Discord, 12/12/2026) asked for a
// relationship read in the character's own voice, "and it can be editable"; Gabriel ruled that the read itself is never
// edited, only the memories it is drawn from ("c'est avec la modification de la memoire du NPC qu'on arrive a modifier
// indirectement le contenu"), then dropped the free player note ("conserver uniquement l'edition des souvenirs"). So the
// memories are the player's only road, and the panel must offer rewriting, forgetting and adding, as the console
// commands cr.memory_set, cr.forget and cr.memory_add already did for those who knew them.
//
// Two limits, defaults taken by Claude (12/12/2026), each for a reason the code gives:
// - a first meeting, a captivity and a farewell are never forgotten from the panel: the game reads them (have we met,
//   compression, the input lock), EXTENSION_API.md "Kinds you cannot spoof"; forgetting a first meeting would make a
//   known character a stranger again. Their words may still be rewritten.
// - a memory another mod wrote is never rewritten: that mod takes it back by its exact words (CrNpcMemory.RemoveMemory),
//   so a rewrite would leave it there for good. It may still be forgotten.
//
// The older days (Gabriel, 13/12/2026: "Pour la memoire long terme, elle devrait probablement s'afficher aussi dans le
// panneau", then "oui fait-le"). When old memories are condensed, what they held becomes one paragraph the character keeps
// (NpcProfile.BackgroundContext), rewritten by each later condensing. It is shown first in the panel, and may be rewritten or
// forgotten. A rewrite cannot stay that paragraph: the next condensing would reword it, and the player's words would be
// lost against the promise that what they write is theirs. So the player's words become a memory of their own, dated to the
// oldest day the character remembers, and the paragraph is emptied; the next condensing starts a new one.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Chat
{
   /// <summary>What the panel knows of the memory the player selected.</summary>
   public sealed class MemoryEditFacts
   {
      /// <summary>A real memory is selected (not the "no memories yet" line, not nothing).</summary>
      public bool IsAMemory { get; init; }

      /// <summary>The memory's kind (NotableEvent.type).</summary>
      public NotableEventType Kind { get; init; }

      /// <summary>Another mod wrote it (its SourceMod names a mod other than CR).</summary>
      public bool FromAnotherMod { get; init; }
   }

   /// <summary>Decides what the player may do to a memory from the Memories panel, and shapes what they write.</summary>
   public static class MemoryEditPolicy
   {
      /// <summary>
      ///   The longest memory a player may write. Higher than a fed world event's cap (ExternalEventRules.MaxSummaryChars, 300):
      ///   a memory CR wrote itself can run longer, and rewriting it must not cut it. Still a bound on the save.
      /// </summary>
      public const int MaxChars = 1000;

      /// <summary>The oldest a memory added from the panel may be dated, in days before today (twenty game years).</summary>
      public const int MaxDaysAgo = 84 * 20;

      /// <summary>The player may rewrite the memory's words: any memory but one another mod wrote.</summary>
      public static bool MayRewrite(MemoryEditFacts f) => f is {IsAMemory: true, FromAnotherMod: false};

      /// <summary>The player may forget the memory: any memory but the kinds the game itself reads.</summary>
      public static bool MayForget(MemoryEditFacts f) => f is {IsAMemory: true} && !IsReadByTheGame(f.Kind);

      /// <summary>A first meeting, a captivity and a farewell drive the game (have we met, compression, the input lock).</summary>
      public static bool IsReadByTheGame(NotableEventType kind)
         => kind is NotableEventType.FirstMeeting or NotableEventType.Captivity or NotableEventType.Farewell;

      /// <summary>The words as they will be kept: trimmed and bounded; null when nothing is left to keep.</summary>
      public static string CleanWords(string words)
      {
         if (string.IsNullOrWhiteSpace(words)) return null;

         string trimmed = words.Trim();

         return trimmed.Length <= MaxChars ? trimmed : trimmed.Substring(0, MaxChars);
      }

      /// <summary>"How many days ago" as the player typed it, or null when it is not a whole number from 0 to <see cref="MaxDaysAgo" />.</summary>
      public static int? ReadDaysAgo(string typed)
         => int.TryParse(typed?.Trim(), out int days) && days >= 0 && days <= MaxDaysAgo ? days : null;

      /// <summary>The game day a memory dated <paramref name="daysAgo" /> lands on: never before day 1.</summary>
      public static int DayOf(int today, int daysAgo) => Math.Max(1, today - Math.Max(0, daysAgo));

      /// <summary>
      ///   The memory with the player's words: everything else kept (its id, picture, kind, date), marked as the player's own
      ///   so compression never folds it away, and given an id when it had none so a compression pass in flight keeps the new
      ///   wording (cr.memory_set, Icezera 15/11/2026).
      /// </summary>
      public static NotableEvent Rewritten(NotableEvent memory, string words)
      {
         NotableEvent rewritten = memory with {summary = words, IsPlayerWritten = true};

         return string.IsNullOrEmpty(rewritten.Id) ? rewritten.Identified() : rewritten;
      }

      /// <summary>
      ///   The day the older days are kept on once the player rewrites them: the oldest day the character remembers anything,
      ///   since they come before every memory still listed; today when nothing else is remembered.
      /// </summary>
      public static int OlderDaysDay(IEnumerable<int> memoryDays, int today)
      {
         List<int> days = memoryDays?.Where(d => d > 0).ToList() ?? new List<int>();

         return days.Count == 0 ? Math.Max(1, today) : days.Min();
      }

      /// <summary>A memory the player adds: a plain one, on its day, the player's own, with an id.</summary>
      public static NotableEvent Added(int gameDay, string words)
         => new NotableEvent(gameDay, NotableEventType.Other, words) {IsPlayerWritten = true}.Identified();
   }
}
