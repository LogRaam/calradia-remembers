// Code written by Gabriel Mailhot, 04/07/2026.
// Appreciations pillar, pure foundation: qualitative, numberless chronicler prose, the positive mirror of
// GrudgeNarrator. The encyclopedia and the prompt both speak in words, never digits. Unlike a grudge,
// there is no concealment register here: an unvoiced appreciation is not "hidden" out of coldness, it is
// simply a quiet warmth the NPC has not put into words yet.

namespace CalradiaRemembers.Logic.Appreciations
{
    /// <summary>The four bands of warmth, from barely worth mentioning to a lasting gratitude.</summary>
    public enum WarmthBand
    {
        /// <summary>"a fleeting warmth".</summary>
        Fleeting,

        /// <summary>"a small kindness remembered".</summary>
        SmallKindness,

        /// <summary>"a genuine debt of gratitude".</summary>
        GenuineDebt,

        /// <summary>"a deep and lasting gratitude".</summary>
        DeepGratitude
    }

    /// <summary>
    ///   One kindness line of the encyclopedia as a key: the page words it in the player's language (Mapping/GrudgeText),
    ///   <see cref="AppreciationNarrator.DisplayLine" /> is the English. The stored cause is data and stays as it was written.
    /// </summary>
    public sealed class AppreciationDisplay
    {
        /// <summary>How warm it is.</summary>
        public WarmthBand Band { get; init; }

        /// <summary>The kindness is toward the player ("you"); otherwise it names the target, or says "them" when the name is missing.</summary>
        public bool TowardThePlayer { get; init; }

        /// <summary>The target's name when it is neither the player nor missing; null when the page says "them".</summary>
        public string TargetName { get; init; }

        /// <summary>The stored cause made ready to sit mid-sentence (trailing punctuation trimmed, a leading article lowered); null when none is stored.</summary>
        public string Cause { get; init; }

        /// <summary>How many times it happened; one or less tells nothing.</summary>
        public int Occurrences { get; init; }
    }

    /// <summary>Pure, numberless text for an appreciation: the warmth band word and the one-sentence prompt line.</summary>
    public static class AppreciationNarrator
    {
        // ── Warmth bands ─────────────────────────────────────────────────────

        /// <summary>Tuning: effective magnitude at/below this band reads as barely worth mentioning.</summary>
        public const int FleetingCeiling = 10;

        /// <summary>Tuning: effective magnitude at/below this band reads as a small kindness remembered.</summary>
        public const int SmallKindnessCeiling = 35;

        /// <summary>Tuning: effective magnitude at/below this band reads as a genuine debt of gratitude.</summary>
        public const int GenuineDebtCeiling = 70;

        /// <summary>
        ///   The qualitative word for an effective magnitude, four bands from "barely worth mentioning" to
        ///   "a deep and lasting gratitude" — never a number, the same discipline as GrudgeNarrator.RigidityWord.
        /// </summary>
        public static string WarmthWord(int effectiveMagnitude)
        {
            switch (BandOf(effectiveMagnitude))
            {
                case WarmthBand.Fleeting: return "a fleeting warmth";
                case WarmthBand.SmallKindness: return "a small kindness remembered";
                case WarmthBand.GenuineDebt: return "a genuine debt of gratitude";
                default: return "a deep and lasting gratitude";
            }
        }

        /// <summary>The band of an effective magnitude: the key behind <see cref="WarmthWord" />.</summary>
        public static WarmthBand BandOf(int effectiveMagnitude)
        {
            if (effectiveMagnitude <= FleetingCeiling) return WarmthBand.Fleeting;
            if (effectiveMagnitude <= SmallKindnessCeiling) return WarmthBand.SmallKindness;
            if (effectiveMagnitude <= GenuineDebtCeiling) return WarmthBand.GenuineDebt;

            return WarmthBand.DeepGratitude;
        }

        // ── Prompt line ──────────────────────────────────────────────────────

        /// <summary>Fallback cause text when the caller has not (yet) supplied one.</summary>
        private const string FallbackCause = "a kindness you can no longer quite place";

        /// <summary>
        ///   One sentence for the NPC prompt, colouring the exchange warmly, separate from raw regard. An
        ///   appreciation fully faded (<paramref name="effectiveMagnitude" /> at or below zero) yields no
        ///   line at all. Otherwise mirrors the knownness flag: a KNOWN appreciation may be named openly by
        ///   the NPC; an unvoiced one still colours their manner quietly, without ever being named.
        /// </summary>
        public static string PromptLine(Appreciation appreciation, bool knownToPlayer, int effectiveMagnitude)
        {
            if (appreciation == null || effectiveMagnitude <= 0) return null;

            string word = WarmthWord(effectiveMagnitude);
            string cause = EmbedCause(appreciation.CauseSummary, FallbackCause)
                         + RepetitionClause(AppreciationPolicy.OccurrenceCount(appreciation));

            return knownToPlayer
                ? $"You feel {word} toward them for {cause}, and you may name it openly if the moment calls for it."
                : $"You privately feel {word} toward them for {cause}; you have said nothing of it, but it warms how you treat them all the same.";
        }

        // ── Repetition ───────────────────────────────────────────────────────

        /// <summary>Tuning: past this many occurrences the exact count stops being told apart and reads simply as "many".</summary>
        public const int ManyTimesThreshold = 6;

        /// <summary>
        ///   The clause naming how often the same kindness happened, appended after the cause ("a tender
        ///   moment you shared, three times over"). Empty for a single occurrence, so an ordinary kindness
        ///   reads exactly as it always did. Spelled in WORDS, never digits: this pillar's prose discipline
        ///   (see this file's header) is that the encyclopedia and the prompt both speak in words.
        /// </summary>
        public static string RepetitionClause(int occurrences)
        {
            if (occurrences <= 1) return string.Empty;
            if (occurrences > ManyTimesThreshold) return ", many times over";

            switch (occurrences)
            {
                case 2:  return ", twice over";
                case 3:  return ", three times over";
                case 4:  return ", four times over";
                case 5:  return ", five times over";
                default: return ", six times over";
            }
        }

        // ── Display line (encyclopedia, third person) ───────────────────────

        /// <summary>Fallback cause text for the display line when the caller has not (yet) supplied one.</summary>
        private const string DisplayFallbackCause = "a kindness from before";

        /// <summary>
        ///   One third-person chronicler sentence for the encyclopedia's "Kindnesses"/"Debts of gratitude"
        ///   section: no numbers, ever. Null when there is nothing worth showing a player, either because
        ///   the appreciation is null or fully faded today (<paramref name="effectiveMagnitude" /> at or
        ///   below zero). Names the target as "you" when <paramref name="targetIsPlayer" />, else by
        ///   <paramref name="targetName" /> (falls back to "them" if that name is missing). Causes are
        ///   stored as full first-person sentences (they double as prompt text), so trailing punctuation is
        ///   trimmed before embedding to avoid a double period, the same fix GrudgeNarrator carries.
        /// </summary>
        public static string DisplayLine(Appreciation appreciation, bool targetIsPlayer, string targetName, int effectiveMagnitude)
        {
            AppreciationDisplay key = DisplayKey(appreciation, targetIsPlayer, targetName, effectiveMagnitude);
            if (key == null) return null;

            string word = WarmthWord(effectiveMagnitude);
            string verb = DisplayVerbFor(word);
            string target = key.TowardThePlayer ? "you" : key.TargetName ?? "them";
            string cause = (key.Cause ?? DisplayFallbackCause) + RepetitionClause(key.Occurrences);

            return $"{verb} {word} toward {target}, for {cause}.";
        }

        /// <summary>
        ///   The same line as a key (null where <see cref="DisplayLine" /> is null): the encyclopedia words it in the player's
        ///   language.
        /// </summary>
        public static AppreciationDisplay DisplayKey(Appreciation appreciation, bool targetIsPlayer, string targetName, int effectiveMagnitude)
        {
            if (appreciation == null || effectiveMagnitude <= 0) return null;

            return new AppreciationDisplay {
                Band = BandOf(effectiveMagnitude), TowardThePlayer = targetIsPlayer,
                TargetName = targetIsPlayer || string.IsNullOrWhiteSpace(targetName) ? null : targetName,
                Cause = EmbedCause(appreciation.CauseSummary, null), Occurrences = AppreciationPolicy.OccurrenceCount(appreciation)
            };
        }

        // ── Embedding a stored cause mid-sentence ────────────────────────────

        /// <summary>
        ///   Leading words that are never a name, so lowering their case can only ever be correct. Anything
        ///   outside this list keeps the author's capital: turning "Gabriel's men freed me" into "gabriel's"
        ///   would be a worse bug than the one this fixes.
        /// </summary>
        private static readonly System.Collections.Generic.HashSet<string> SafeToLowerLeadingWords =
            new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal) {
                "A", "An", "The", "My", "Our", "Your", "Their", "His", "Her", "Its", "You", "They", "We", "When", "What", "That", "This", "Being", "Having", "Standing", "Coming", "Going"
            };

        /// <summary>
        ///   Prepares a stored cause for embedding mid-sentence. Causes are authored as complete first-person
        ///   sentences because they double as prompt text ("A tender moment we shared."), so pasting one after
        ///   "for" produced a capital letter in the middle of a sentence, plainly visible to players in the
        ///   encyclopedia. Trailing punctuation is trimmed (the host sentence supplies its own) and the first
        ///   word is lowered ONLY when it is one that can never be a name.
        /// </summary>
        private static string EmbedCause(string cause, string fallback)
        {
            if (string.IsNullOrWhiteSpace(cause)) return fallback;

            string trimmed = cause.Trim().TrimEnd('.', '!', '?');

            if (trimmed.Length == 0) return fallback;

            int end = trimmed.IndexOf(' ');
            string firstWord = end < 0 ? trimmed : trimmed.Substring(0, end);

            if (!SafeToLowerLeadingWords.Contains(firstWord)) return trimmed;

            return char.ToLowerInvariant(trimmed[0]) + trimmed.Substring(1);
        }

        /// <summary>A verb keyed to the warmth band, so the sentence reads naturally at every band.</summary>
        private static string DisplayVerbFor(string warmthWord)
        {
            switch (warmthWord)
            {
                case "a fleeting warmth":               return "Feels";
                case "a small kindness remembered":      return "Carries";
                case "a genuine debt of gratitude":      return "Holds";
                default:                                 return "Cherishes"; // "a deep and lasting gratitude"
            }
        }
    }
}
