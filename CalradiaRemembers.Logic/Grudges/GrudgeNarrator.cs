// Code written by Gabriel Mailhot, 03/07/2026.
// Grudges pillar, pure foundation: qualitative, numberless chronicler prose — the encyclopedia and the
// prompt both speak in words, never digits (ROADMAP: "narrative text, no numbers, the cause + a
// qualitative rigidity word ... the resolution hint only if discovered"). The same knownness flag that
// gates encyclopedia surfacing drives the prompt in mirror: named openly when known, concealed when not.

namespace CalradiaRemembers.Logic.Grudges
{
    /// <summary>The five bands of rigidity, from barely worth mentioning to no path.</summary>
    public enum RigidityBand
    {
        /// <summary>"a passing grievance".</summary>
        Passing,

        /// <summary>"a fresh wound".</summary>
        FreshWound,

        /// <summary>"an old bitterness".</summary>
        OldBitterness,

        /// <summary>"a deep grudge".</summary>
        DeepGrudge,

        /// <summary>"unforgivable".</summary>
        Unforgivable
    }

    /// <summary>Who a grievance is held against, as the page names them.</summary>
    public enum GrudgeTargetKind
    {
        /// <summary>The player: "you".</summary>
        You,

        /// <summary>Someone, by name.</summary>
        Named,

        /// <summary>Someone whose name is missing: "them".</summary>
        Unnamed
    }

    /// <summary>
    ///   One grievance line of the encyclopedia as a key: the page words it in the player's language (Mapping/GrudgeText),
    ///   <see cref="GrudgeNarrator.DisplayLine" /> is the English. The stored cause is data and stays as it was written.
    /// </summary>
    public sealed class GrudgeDisplay
    {
        /// <summary>How deep it runs.</summary>
        public RigidityBand Band { get; init; }

        /// <summary>Who it is held against.</summary>
        public GrudgeTargetKind Target { get; init; }

        /// <summary>The target's name when <see cref="Target" /> is Named.</summary>
        public string TargetName { get; init; }

        /// <summary>The stored cause with its closing punctuation trimmed; null when none is stored (the page says "an old matter").</summary>
        public string Cause { get; init; }

        /// <summary>The stored cause is a whole sentence (it ends in its own punctuation), so it follows a colon rather than "over".</summary>
        public bool CauseIsSentence { get; init; }

        /// <summary>The resolution hint to add, or null (not yet discovered, or none for this kind).</summary>
        public GrudgeResolutionKind? Hint { get; init; }
    }

    /// <summary>Pure, numberless text for a grudge: the rigidity band word and the one-sentence prompt line.</summary>
    public static class GrudgeNarrator
    {
        // ── Rigidity bands ───────────────────────────────────────────────────

        /// <summary>Tuning: rigidity at/below this band reads as barely worth mentioning.</summary>
        public const int PassingCeiling = 15;

        /// <summary>Tuning: rigidity at/below this band still stings, freshly.</summary>
        public const int FreshWoundCeiling = 40;

        /// <summary>Tuning: rigidity at/below this band has settled into a long-carried resentment.</summary>
        public const int OldBitternessCeiling = 65;

        /// <summary>
        ///   The qualitative word for a rigidity value, five bands from "barely worth mentioning" to
        ///   "no path exists" — never a number, per the ROADMAP's encyclopedia surfacing rule.
        /// </summary>
        public static string RigidityWord(int rigidity)
        {
            switch (BandOf(rigidity))
            {
                case RigidityBand.Unforgivable: return "unforgivable";
                case RigidityBand.Passing: return "a passing grievance";
                case RigidityBand.FreshWound: return "a fresh wound";
                case RigidityBand.OldBitterness: return "an old bitterness";
                default: return "a deep grudge";
            }
        }

        /// <summary>The band of a rigidity value: the key behind <see cref="RigidityWord" />.</summary>
        public static RigidityBand BandOf(int rigidity)
        {
            if (rigidity >= GrudgePolicy.VendettaRigidity) return RigidityBand.Unforgivable;
            if (rigidity <= PassingCeiling) return RigidityBand.Passing;
            if (rigidity <= FreshWoundCeiling) return RigidityBand.FreshWound;
            if (rigidity <= OldBitternessCeiling) return RigidityBand.OldBitterness;

            return RigidityBand.DeepGrudge;
        }

        // ── Prompt line ──────────────────────────────────────────────────────

        /// <summary>Fallback cause text when the caller has not (yet) supplied one.</summary>
        private const string FallbackCause = "something unspoken between you";

        /// <summary>
        ///   One sentence for the NPC prompt, colouring the exchange separately from warmth. A grudge
        ///   fully decayed or resolved (<paramref name="effectiveMagnitude" /> at or below zero) yields
        ///   no line at all: it no longer tints anything. Otherwise, mirrors the knownness flag: a KNOWN
        ///   grudge may be named openly; a HIDDEN one instructs concealment, courteous but cold (the
        ///   validated assassin register), never naming the true cause.
        /// </summary>
        public static string PromptLine(Grudge grudge, bool knownToPlayer, int effectiveMagnitude)
        {
            if (grudge == null || effectiveMagnitude <= 0) return null;

            string word = RigidityWord(grudge.Rigidity);
            string cause = string.IsNullOrWhiteSpace(grudge.CauseSummary) ? FallbackCause : grudge.CauseSummary;

            // ANSWERED: the grievance keeps all its weight and the holder knows what was said. The instruction that
            // mattered was the permissive "you may name it openly", which, read fresh every conversation, let the
            // model raise the same question as though it had never been answered (Zivkyn, 18/09/2026).
            if (knownToPlayer && GrudgePolicy.IsAnswered(grudge) && !string.IsNullOrWhiteSpace(grudge.PlayerAccount))
                return $"You nurse {word} toward them over {cause}. You have already heard their account of it: "
                       + $"\"{grudge.PlayerAccount.TrimEnd('.')}.\" It undid nothing. Do not ask them again why, and do not "
                       + "demand an explanation they have already given. Speak from what you now know: whether you "
                       + "believe them, and what it changes between you, if anything.";

            return knownToPlayer
                ? $"You nurse {word} toward them over {cause}, and you may name it openly if the moment calls for it."
                : $"You privately nurse {word} toward them over {cause}, but you conceal it: stay courteous and cold, never name the true cause, and never hint at it either, no allusions, no knowing references, no veiled phrases that point at it; if pressed about your coolness, deflect to some other plausible irritation.";
        }

        // ── Display line (encyclopedia, third person) ───────────────────────

        /// <summary>Fallback cause text for the display line when the caller has not (yet) supplied one.</summary>
        private const string DisplayFallbackCause = "an old matter";

        /// <summary>
        ///   One third-person chronicler sentence for the encyclopedia's "Grievances" section: no numbers,
        ///   ever (the rigidity word carries all the qualitative weight). Null when there is nothing worth
        ///   showing a player, either because the grudge is gone (<paramref name="grudge" /> null,
        ///   <see cref="Grudge.IsResolved" />) or fully decayed today (<paramref name="effectiveMagnitude" />
        ///   at or below zero). Names the target as "you" when <paramref name="targetIsPlayer" />, else by
        ///   <paramref name="targetName" /> (falls back to "them" if that name is missing). Appends a second
        ///   sentence hinting the resolution path from <paramref name="resolutionKind" />, but only once
        ///   <see cref="Grudge.ResolutionHintDiscovered" /> is true; the player who has not yet learned HOW
        ///   to mend it only ever sees the grievance itself.
        /// </summary>
        public static string DisplayLine(Grudge grudge, bool targetIsPlayer, string targetName, int effectiveMagnitude, GrudgeResolutionKind resolutionKind)
        {
            GrudgeDisplay key = DisplayKey(grudge, targetIsPlayer, targetName, effectiveMagnitude, resolutionKind);
            if (key == null) return null;

            string word = RigidityWord(grudge.Rigidity);
            string verb = DisplayVerbFor(word);
            string target = key.Target == GrudgeTargetKind.You ? "you" : key.Target == GrudgeTargetKind.Unnamed ? "them" : key.TargetName;
            string cause = key.Cause ?? DisplayFallbackCause;

            string sentence = key.CauseIsSentence
                ? $"{verb} {word} against {target}: {cause}."
                : $"{verb} {word} against {target}, over {cause}.";

            string hint = key.Hint == null ? null : DisplayHintFor(key.Hint.Value);

            return string.IsNullOrEmpty(hint) ? sentence : $"{sentence} {hint}";
        }

        /// <summary>
        ///   The same line as a key (null where <see cref="DisplayLine" /> is null): the encyclopedia words it in the player's
        ///   language.
        /// </summary>
        public static GrudgeDisplay DisplayKey(Grudge grudge, bool targetIsPlayer, string targetName, int effectiveMagnitude, GrudgeResolutionKind resolutionKind)
        {
            if (grudge == null || grudge.IsResolved || effectiveMagnitude <= 0) return null;

            // Causes are stored as full first-person sentences (they double as prompt text), so they usually
            // end in their own punctuation. Trim it before embedding so the display reads "...over X." not
            // "...over X.." (a double period the player noticed on the encyclopedia page).
            string cause = string.IsNullOrWhiteSpace(grudge.CauseSummary) ? null : grudge.CauseSummary.Trim().TrimEnd('.', '!', '?');

            // A cause stored as a whole sentence (it ends in its own punctuation) read "...over The marriage was
            // ended by..." (Gabriel's screenshot, 17/10/2026); it now follows a colon. A bare matter keeps "over".
            string stored = grudge.CauseSummary?.Trim() ?? string.Empty;
            bool causeIsSentence = stored.Length > 0 && ".!?".IndexOf(stored[stored.Length - 1]) >= 0;

            return new GrudgeDisplay {
                Band = BandOf(grudge.Rigidity),
                Target = targetIsPlayer ? GrudgeTargetKind.You : string.IsNullOrWhiteSpace(targetName) ? GrudgeTargetKind.Unnamed : GrudgeTargetKind.Named,
                TargetName = targetName, Cause = cause, CauseIsSentence = causeIsSentence,
                Hint = grudge.ResolutionHintDiscovered && !string.IsNullOrEmpty(DisplayHintFor(resolutionKind)) ? resolutionKind : null
            };
        }

        /// <summary>A verb keyed to the rigidity band, so the sentence reads naturally at every band.</summary>
        private static string DisplayVerbFor(string rigidityWord)
        {
            switch (rigidityWord)
            {
                case "a passing grievance": return "Bears";
                case "a fresh wound":       return "Nurses";
                case "an old bitterness":   return "Holds";
                case "unforgivable":        return "Harbors";
                default:                    return "Carries"; // "a deep grudge"
            }
        }

        /// <summary>The resolution-hint sentence, once <see cref="Grudge.ResolutionHintDiscovered" /> allows it.</summary>
        private static string DisplayHintFor(GrudgeResolutionKind resolutionKind)
        {
            switch (resolutionKind)
            {
                case GrudgeResolutionKind.Amends:       return "A sincere amend might yet mend it.";
                case GrudgeResolutionKind.Gift:         return "A worthy gift might soften it.";
                case GrudgeResolutionKind.Deed:         return "Only a deed in their favour would answer for it.";
                case GrudgeResolutionKind.Time:         return "Time may be the only balm.";
                case GrudgeResolutionKind.Unforgivable: return "There is no mending this.";
                default:                                return null;
            }
        }
    }
}
