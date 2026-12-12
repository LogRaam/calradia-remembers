// Code written by Gabriel Mailhot, 12/12/2026.
// Player report (Dutch [CHIM], Discord 10/12/2026): "you can get one letter that references the most recent letter you
// wrote, then another letter that comes later and references a thing that you did/wrote way before", and "NPCs should,
// when writing a letter, reference the last letter". A letter was written from the writer's memories alone, where a
// letter is one summarised memory among a year of others; the letters themselves never reached the writer. This picks
// the latest letters of the exchange the writer knew of when writing, and words them for the instruction
// (LetterPromptBuilder.WithCorrespondence adds the heading and the rule against repeating them).

#region

using System.Collections.Generic;
using System.Linq;
using System.Text;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Letters
{
    /// <summary>What decides which letters of an exchange a writer is shown.</summary>
    public sealed class LetterCorrespondenceFacts
    {
        /// <summary>The whole exchange with this character, oldest first (LetterThreadAssembler.Build with no cap).</summary>
        public IReadOnlyList<LetterThreadEntry> Thread { get; init; }

        /// <summary>
        ///   The last day the writer knew of: the day a sealed envelope was sent (it is written when opened, from what its
        ///   sender knew that day), today for a reply. A letter dated after it is one the writer had not seen.
        /// </summary>
        public int KnownThroughDay { get; init; }

        /// <summary>The letter this one answers, already quoted in the instruction; left out so it is not read twice. Null for none.</summary>
        public string Answering { get; init; }

        /// <summary>The prompt is compact (a small model): fewer letters, shorter.</summary>
        public bool Compact { get; init; }
    }

    /// <summary>The latest letters of an exchange, as a writer is shown them before writing the next. Pure.</summary>
    public static class LetterCorrespondencePolicy
    {
        /// <summary>TUNE: letters shown, the newest kept: enough for the last exchange and the one before it.</summary>
        public const int MaxLetters = 4;

        /// <summary>TUNE: letters shown on a compact prompt.</summary>
        public const int CompactMaxLetters = 2;

        /// <summary>TUNE: characters kept of each letter; a letter runs two or three paragraphs, its gist sits in the first.</summary>
        public const int MaxCharsPerLetter = 500;

        /// <summary>TUNE: characters kept of each letter on a compact prompt.</summary>
        public const int CompactMaxCharsPerLetter = 220;

        /// <summary>
        ///   The player's letters that had reached the writer by <paramref name="knownThroughDay" />: a letter counts from the
        ///   day it arrived, not the day it was sent, or a letter still on the road when an envelope was sealed is answered in
        ///   it, and the real answer comes after (the "mixed up" letters). A letter with no arrival day counts from its sending.
        ///   The thread's entries carry the sending day only, so this is applied to the letters before the thread is built.
        /// </summary>
        public static IEnumerable<PlayerLetter> ArrivedBy(IEnumerable<PlayerLetter> letters, int knownThroughDay)
            => letters?.Where(l => l != null && (l.DeliveryDay > 0 ? l.DeliveryDay : l.SentOnDay) <= knownThroughDay)
               ?? Enumerable.Empty<PlayerLetter>();

        /// <summary>The letters shown, oldest first: known to the writer, not the one being answered, the newest kept.</summary>
        public static IReadOnlyList<LetterThreadEntry> Pick(LetterCorrespondenceFacts f)
        {
            if (f?.Thread == null) return new List<LetterThreadEntry>();

            string answering = Flat(f.Answering);
            List<LetterThreadEntry> known = f.Thread
                .Where(e => e != null && !string.IsNullOrWhiteSpace(e.Body) && e.Day <= f.KnownThroughDay)
                .Where(e => answering.Length == 0 || Flat(e.Body) != answering)
                .ToList();
            int cap = f.Compact ? CompactMaxLetters : MaxLetters;

            return known.Count > cap ? known.Skip(known.Count - cap).ToList() : known;
        }

        /// <summary>
        ///   One line per letter, oldest first ("- summer 3, 1084, you wrote: "..."" or "... Aldric wrote: "...""), dated
        ///   as the letter's own date line is; null when there is none to show.
        /// </summary>
        public static string Lines(LetterCorrespondenceFacts f, string playerName)
        {
            IReadOnlyList<LetterThreadEntry> picked = Pick(f);
            if (picked.Count == 0) return null;

            string player = string.IsNullOrWhiteSpace(playerName) ? "the player" : playerName.Trim();
            int max = f.Compact ? CompactMaxCharsPerLetter : MaxCharsPerLetter;
            var sb = new StringBuilder();
            foreach (LetterThreadEntry e in picked)
            {
                string who = e.IsIncoming ? "you wrote" : player + " wrote";
                string when = e.Day > 0 ? ChronicleCalendar.GameDateOf(e.Day) + ", " : "";
                sb.AppendLine($"- {when}{who}: \"{Excerpt(e.Body, max)}\"");
            }

            return sb.ToString().TrimEnd();
        }

        /// <summary>The letter on one line, cut at a word before <paramref name="max" /> characters, "..." when cut.</summary>
        public static string Excerpt(string body, int max)
        {
            string flat = Flat(body);
            if (flat.Length <= max) return flat;

            int cut = flat.LastIndexOf(' ', max);

            return (cut > max / 2 ? flat.Substring(0, cut) : flat.Substring(0, max)).TrimEnd() + "...";
        }

        // Paragraphs and runs of spaces to single spaces: a letter is quoted on one line.
        private static string Flat(string s)
            => string.IsNullOrWhiteSpace(s) ? "" : string.Join(" ", s.Split((char[]) null, System.StringSplitOptions.RemoveEmptyEntries));
    }
}
