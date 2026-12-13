// Code written by Gabriel Mailhot, 12/12/2026.
// The one road by which the player rewrites, forgets or adds a character's memory: the Memories panel (Gabriel, 12/12/2026:
// the memories are the player's only road into a character's read of the relationship) and the console commands
// cr.memory_set, cr.forget and cr.memory_add, which did the same three things each in its own words before. Since
// 13/12/2026 also the older days, the paragraph condensing keeps (Gabriel: "la memoire long terme"). What the
// player may do is MemoryEditPolicy's; this applies it to the stored profile. Nothing here asks whether the player may:
// the panel asks the policy first, the console is the expert's lever and asks nothing.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Chat;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Storage;

#endregion

namespace CalradiaRemembers.Memory
{
    /// <summary>Rewrites, forgets or adds one memory of a character's stored profile, on the game thread.</summary>
    internal static class PlayerMemoryEdits
    {
        /// <summary>
        ///   Puts the player's words in place of <paramref name="memory" />'s (found by reference, else by id). Returns the
        ///   memory as now stored, or null when it is no longer there or the words are empty.
        /// </summary>
        internal static NotableEvent Rewrite(INpcMemoryStore store, NpcProfile profile, NotableEvent memory, string words)
        {
            string clean = MemoryEditPolicy.CleanWords(words);
            int index = IndexOf(profile, memory);
            if (store == null || clean == null || index < 0) return null;

            NotableEvent rewritten = MemoryEditPolicy.Rewritten(profile.Events[index], clean);
            profile.Events[index] = rewritten;
            store.Set(profile);
            ModLog.Info($"[MEMORY EDIT] the player rewrote a memory of {profile.Name} (day {rewritten.gameDay}).");

            return rewritten;
        }

        /// <summary>Takes <paramref name="memory" /> out of the profile (by reference, else by id). False when it was not there.</summary>
        internal static bool Forget(INpcMemoryStore store, NpcProfile profile, NotableEvent memory)
        {
            int index = IndexOf(profile, memory);
            if (store == null || index < 0) return false;

            NotableEvent gone = profile.Events[index];
            profile.Events.RemoveAt(index);
            store.Set(profile);
            ModLog.Info($"[MEMORY EDIT] the player had {profile.Name} forget a memory (day {gone.gameDay}, {gone.type}).");

            return true;
        }

        /// <summary>
        ///   Adds a memory of the player's, dated <paramref name="daysAgo" /> days before <paramref name="today" />, and keeps the
        ///   memories in order of their days. Returns it, or null when the words are empty.
        /// </summary>
        internal static NotableEvent Add(INpcMemoryStore store, NpcProfile profile, int today, int daysAgo, string words)
        {
            string clean = MemoryEditPolicy.CleanWords(words);
            if (store == null || profile?.Events == null || clean == null) return null;

            NotableEvent added = MemoryEditPolicy.Added(MemoryEditPolicy.DayOf(today, daysAgo), clean);
            profile.Events.Add(added);
            KeepInOrder(profile);
            store.Set(profile);
            ModLog.Info($"[MEMORY EDIT] the player added a memory to {profile.Name} (day {added.gameDay}).");

            return added;
        }

        /// <summary>
        ///   The player rewrites the older days (the condensed paragraph, NpcProfile.BackgroundContext): their words become a
        ///   memory of their own on the oldest day remembered, first of that day, and the paragraph is emptied so no later
        ///   condensing rewords them (Gabriel, 13/12/2026). Returns the memory, or null when there was nothing to rewrite.
        /// </summary>
        internal static NotableEvent RewriteOlderDays(INpcMemoryStore store, NpcProfile profile, int today, string words)
        {
            string clean = MemoryEditPolicy.CleanWords(words);
            if (store == null || profile?.Events == null || clean == null || string.IsNullOrWhiteSpace(profile.BackgroundContext)) return null;

            int day = MemoryEditPolicy.OlderDaysDay(profile.Events.Where(e => e != null).Select(e => e.gameDay), today);
            NotableEvent kept = MemoryEditPolicy.Added(day, clean);
            profile.Events.Insert(0, kept);
            KeepInOrder(profile);
            profile.BackgroundContext = null;
            store.Set(profile);
            ModLog.Info($"[MEMORY EDIT] the player rewrote {profile.Name}'s older days; kept as their own memory (day {day}).");

            return kept;
        }

        /// <summary>The character forgets the older days (the condensed paragraph). False when there was none.</summary>
        internal static bool ForgetOlderDays(INpcMemoryStore store, NpcProfile profile)
        {
            if (store == null || string.IsNullOrWhiteSpace(profile?.BackgroundContext)) return false;

            profile.BackgroundContext = null;
            store.Set(profile);
            ModLog.Info($"[MEMORY EDIT] the player had {profile.Name} forget their older days.");

            return true;
        }

        // In order of their days, for the panel and the prompt. A stable order: List.Sort is not, and would shuffle the
        // memories of one same day, whose order is the order they happened in.
        private static void KeepInOrder(NpcProfile profile)
        {
            List<NotableEvent> inOrder = profile.Events.OrderBy(e => e?.gameDay ?? 0).ToList();
            profile.Events.Clear();
            profile.Events.AddRange(inOrder);
        }

        private static int IndexOf(NpcProfile profile, NotableEvent memory)
        {
            if (profile?.Events == null || memory == null) return -1;

            int index = profile.Events.FindIndex(e => ReferenceEquals(e, memory));
            if (index < 0 && !string.IsNullOrEmpty(memory.Id)) index = profile.Events.FindIndex(e => e != null && e.Id == memory.Id);

            return index;
        }
    }
}
