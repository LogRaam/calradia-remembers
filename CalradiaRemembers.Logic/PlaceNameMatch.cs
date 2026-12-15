// Code written by Gabriel Mailhot, 15/12/2026.
// CamelThumb (Discord, 11/12/2026, again 15/12/2026): lords answered as if Lageta had no port. The port fix of 12/12
// (SettlementKindWording) only reaches a place the player names EXACTLY, and he wrote "Legata": the map says "Lageta",
// so nothing was found and the model fell back on the Calradia it knew before War Sails. A typed place name now finds
// the map's name when it is one or two letters off. Kept tight so ordinary words do not turn into towns: the word must
// be written with a capital (a name, not "pretend" for Pravend), share the first letter, and be at most one letter
// longer or shorter.

#region

using System;

#endregion

namespace CalradiaRemembers.Logic
{
    /// <summary>Pure: whether a word the player typed is a misspelling of a place name on the map.</summary>
    public static class PlaceNameMatch
    {
        /// <summary>Shorter words are never matched loosely: "Ortys" may be Ortysia, "Amar" is too short to tell.</summary>
        public const int MinLooseLength = 5;

        /// <summary>
        ///   True when <paramref name="typed" /> reads as <paramref name="name" /> misspelt: capitalised as a name, same first
        ///   letter, length within one, and at most one edit for a name under 6 letters, two from 6 (a swap of two letters
        ///   counts as one edit). An exact match (case and accents aside) is true too. Both strings are compared folded.
        /// </summary>
        public static bool IsNear(string typed, string name)
        {
            if (string.IsNullOrWhiteSpace(typed) || string.IsNullOrWhiteSpace(name)) return false;
            if (!char.IsUpper(typed[0])) return false;

            string a = NameNormalization.Fold(typed).ToLowerInvariant();
            string b = NameNormalization.Fold(name).ToLowerInvariant();
            if (a == b) return true;
            if (a.Length < MinLooseLength || b.Length < MinLooseLength) return false;
            if (a[0] != b[0] || Math.Abs(a.Length - b.Length) > 1) return false;

            return Edits(a, b) <= (b.Length >= 6 ? 2 : 1);
        }

        /// <summary>The edit distance where a swap of two neighbouring letters counts as one edit.</summary>
        public static int Edits(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                        d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            }

            return d[a.Length, b.Length];
        }
    }
}
