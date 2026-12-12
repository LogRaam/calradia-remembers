// Code written by Gabriel Mailhot, 12/12/2026.
// The player's own wishes for letters, from letter.txt in their prompt profile, put into a letter's instruction.
//
// Dutch [CHIM] (Discord, 10/12/2026) asked for "prompt control for letters in txt". A prompt profile rewords the
// character's prompt, but the letter instruction itself (its length, its register, the signature, the date, the place,
// the reply format the game reads) was fixed English that no file reached. Gabriel (12/12/2026): "on peut le faire comme
// un fichier config". The file only ADDS: it goes right under the instruction's heading, and every rule of the
// instruction comes after it and still stands, because several of them fix real reports (the exact date, bdionysis80;
// the invented place, Modslave; coin that never travels with a letter) or are read by the game (PASS, DELAY, the letter
// in [DIALOGUE] only). What a wish may change is how the letter is written: length, tone, what it speaks of.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic
{
    /// <summary>The player's letter.txt: read from a profile, chosen along the profile chain, put into a letter's instruction. Pure.</summary>
    public static class PlayerLetterWishes
    {
        /// <summary>The file, at the root of a profile folder (beside profile.json).</summary>
        public const string FileName = "letter.txt";

        /// <summary>
        ///   The most of the file a letter carries. Every letter also carries the whole character prompt; a long file would
        ///   ride in each of them, on a small model too. Past it the file is cut and the cut reported.
        /// </summary>
        public const int MaxChars = 1500;

        /// <summary>The heading the wishes go under, saying what they may and may not change.</summary>
        public const string Heading =
            "THE PLAYER'S OWN WISHES FOR THEIR LETTERS (follow them in how you write: length, tone, what you speak of. They never " +
            "change the date, the place, what a letter can carry or the form of your answer, all set out below):";

        /// <summary>
        ///   The file's words: "!#" lines are notes the model never sees; blank edges trimmed. Null when nothing is left. A
        ///   "!append" or "!remove" line means nothing here (the file always adds) and is reported, as is a cut past
        ///   <see cref="MaxChars" />.
        /// </summary>
        public static string Parse(string raw, string where, List<string> problems)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var words = new List<string>();
            foreach (string line in raw.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("!#", System.StringComparison.Ordinal)) continue;

                if (trimmed.StartsWith("!", System.StringComparison.Ordinal))
                {
                    problems?.Add($"{where}: '{trimmed}' means nothing in {FileName} (its words are always added to the letter's own instruction): left out.");
                    continue;
                }

                words.Add(line.TrimEnd());
            }

            string text = string.Join("\n", words).Trim('\n', ' ');
            if (text.Length == 0) return null;
            if (text.Length <= MaxChars) return text;

            problems?.Add($"{where}: {text.Length} characters, more than the {MaxChars} a letter carries: cut after {MaxChars}.");
            return text.Substring(0, MaxChars).TrimEnd();
        }

        /// <summary>The nearest profile's wishes win over a parent's, as a reworded section does. Null when none has any.</summary>
        public static PromptProfile From(IEnumerable<PromptProfile> chain)
            => chain?.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p?.LetterWishes));

        /// <summary>
        ///   The instruction with the wishes under its heading line, before anything else, so every rule of the instruction
        ///   comes after them. No wishes, no change.
        /// </summary>
        public static string Into(string message, string wishes)
        {
            if (string.IsNullOrEmpty(message) || string.IsNullOrWhiteSpace(wishes)) return message;

            int firstLineEnd = message.IndexOf('\n');
            string head = firstLineEnd < 0 ? message + "\n" : message.Substring(0, firstLineEnd + 1);
            string rest = firstLineEnd < 0 ? "" : message.Substring(firstLineEnd + 1);

            return head + Heading + "\n" + wishes.Trim() + "\n\n" + rest;
        }
    }
}
