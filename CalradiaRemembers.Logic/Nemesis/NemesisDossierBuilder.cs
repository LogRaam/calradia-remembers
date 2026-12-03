// Code written by Gabriel Mailhot, 20/08/2026.
// Nemesis pillar, discoverability piece (player report, SuperGraham339): captured/tortured by a nemesis,
// escaped, killed the party, ran into him again (the pillar's designed payoff), then "tried to look him
// up in the encyclopedia but didn't see any mention." A nemesis the player has ALREADY encountered is no
// longer secret to him, so this is the pure text builder for the encyclopedia hero-page "Nemesis:" dossier
// (mirrors GrudgeNarrator's role for Grievances: numbers ARE wanted here, unlike Grievances' numberless
// rule, because "times encountered, captures, your escape, your victories" is exactly what the player
// asked to see). Un-met (latent) nemeses stay HIDDEN by construction: every method gates on
// timesEncountered > 0, the same signal NemesisBehavior only ever raises once a real encounter (a capture
// or an active-hunt materialize) has happened, never at mere minting.

#region

using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Nemesis
{
    /// <summary>The shape of one line of the nemesis dossier.</summary>
    public enum NemesisPhrase
    {
        /// <summary>Who he is, with his band's culture and the country he haunts.</summary>
        IdentityCultureRegion,

        /// <summary>Who he is, with his band's culture only.</summary>
        IdentityCulture,

        /// <summary>Who he is, with the country he haunts only.</summary>
        IdentityRegion,

        /// <summary>Who he is, with neither.</summary>
        IdentityBare,

        /// <summary>The player crossed his path once.</summary>
        CrossedOnce,

        /// <summary>The player crossed his path <see cref="NemesisSaying.Count" /> times.</summary>
        CrossedMany,

        /// <summary>He recaptured the player once.</summary>
        RecapturedOnce,

        /// <summary>He recaptured the player <see cref="NemesisSaying.Count" /> times.</summary>
        RecapturedMany,

        /// <summary>A sentence of shared history, as stored (data, never worded again).</summary>
        History
    }

    /// <summary>
    ///   One line of the nemesis dossier as a key: <see cref="NemesisDossierBuilder.Sayings" />. The page words it in the
    ///   player's language (Nemesis/NemesisText); <see cref="NemesisDossierBuilder.BuildItems" /> is the English.
    /// </summary>
    public sealed class NemesisSaying
    {
        /// <summary>How the line is told.</summary>
        public NemesisPhrase Phrase { get; init; }

        /// <summary>His name and epithet.</summary>
        public string Name { get; init; }

        /// <summary>His band's culture in plain words.</summary>
        public string Culture { get; init; }

        /// <summary>The country he haunts.</summary>
        public string Region { get; init; }

        /// <summary>The number of times, for the many forms.</summary>
        public int Count { get; init; }

        /// <summary>The stored sentence of shared history, for <see cref="NemesisPhrase.History" />.</summary>
        public string Text { get; init; }
    }

    /// <summary>
    ///   Pure formatting for the encyclopedia hero-page nemesis dossier. Takes plain facts only (no engine
    ///   types) so it can be unit-tested in isolation; the mixin owns resolving a Hero/NemesisIdentity down
    ///   to these strings/ints and feeding them in. Two entry points mirror the two DataSourceProperties
    ///   the mixin exposes (a cream header, a gold bullet list), both returning an empty string when the
    ///   hero is not an encountered nemesis so the AutoHideRichTextWidget prefabs collapse.
    /// </summary>
    public static class NemesisDossierBuilder
    {
        /// <summary>The cream header text shown above the dossier.</summary>
        public const string Label = "Nemesis:";

        /// <summary>
        ///   Everything the page knows about one encountered nemesis, resolved off the campaign by the mixin.
        ///   <para>
        ///     Named rather than positional (2026-09-10). The old signature opened with THREE strings in a row
        ///     (name, culture, region) followed by TWO ints (encounters, recaptures), and a swap inside either
        ///     run compiled silently: a page reading "forest bandits leads a band of Ranulf the Faceless Fox"
        ///     is not a crash, it is a screenshot. Gabriel: the code should be an example of good practice.
        ///   </para>
        /// </summary>
        public sealed class NemesisDossierFacts
        {
            /// <summary>His name and epithet as the page should print them. Missing means render nothing.</summary>
            public string DisplayName { get; set; }

            /// <summary>His band's culture in plain words ("forest bandits"), or null when unresolved.</summary>
            public string CultureDisplay { get; set; }

            /// <summary>The country he haunts, or null when the anchor is not a real place ("the wilds").</summary>
            public string RegionDisplay { get; set; }

            /// <summary>
            ///   How many times the player has actually crossed his path. At or below zero he is LATENT and
            ///   the whole dossier stays hidden, which is what keeps an unmet nemesis secret by construction.
            /// </summary>
            public int TimesEncountered { get; set; }

            /// <summary>How many times he took the player back after an escape. Zero prints no such line.</summary>
            public int RecaptureCount { get; set; }

            /// <summary>
            ///   The extra history the player asked to see (the escape, the victories), oldest first. Null is
            ///   the ordinary case; blank entries are skipped rather than rendered as an empty bullet.
            /// </summary>
            public IReadOnlyList<string> HistorySentences { get; set; }
        }

        /// <summary>
        ///   The header line, or empty when this hero is not an encountered nemesis
        ///   (<paramref name="timesEncountered" /> at or below zero) so the widget auto-hides.
        /// </summary>
        public static string BuildLabel(int timesEncountered)
            => timesEncountered > 0 ? Label : string.Empty;

        /// <summary>
        ///   The gold bullet list: who he is (name, culture, region), your shared history (times
        ///   encountered, recaptures), then any extra history sentences the caller supplies (e.g. the
        ///   escape/release memory <c>NemesisBehavior.RecordCaptivityEndMemory</c> writes, or a captive
        ///   scene summary), oldest supplied first. Empty when <paramref name="timesEncountered" /> is at
        ///   or below zero (a latent nemesis stays hidden) or <paramref name="displayName" /> is missing
        ///   (never render a nameless entry).
        /// </summary>
        public static string BuildItems(NemesisDossierFacts facts)
        {
            IReadOnlyList<NemesisSaying> says = Sayings(facts);
            if (says.Count == 0) return string.Empty;

            return string.Join("\n", says.Select(s => "• " + Words(s)));
        }

        /// <summary>
        ///   The same lines as keys, in the same order (empty where <see cref="BuildItems" /> is empty): the page words them
        ///   in the player's language.
        /// </summary>
        public static IReadOnlyList<NemesisSaying> Sayings(NemesisDossierFacts facts)
        {
            var lines = new List<NemesisSaying>();
            if (facts == null) return lines;

            string displayName = facts.DisplayName;
            string cultureDisplay = facts.CultureDisplay;
            string regionDisplay = facts.RegionDisplay;
            int timesEncountered = facts.TimesEncountered;
            int recaptureCount = facts.RecaptureCount;
            IReadOnlyList<string> historySentences = facts.HistorySentences;

            if (timesEncountered <= 0 || string.IsNullOrWhiteSpace(displayName)) return lines;

            bool hasCulture = !string.IsNullOrWhiteSpace(cultureDisplay);
            bool hasRegion = !string.IsNullOrWhiteSpace(regionDisplay);
            NemesisPhrase identity = hasCulture && hasRegion ? NemesisPhrase.IdentityCultureRegion
                                   : hasCulture ? NemesisPhrase.IdentityCulture
                                   : hasRegion ? NemesisPhrase.IdentityRegion
                                   : NemesisPhrase.IdentityBare;

            lines.Add(new NemesisSaying {Phrase = identity, Name = displayName, Culture = cultureDisplay, Region = regionDisplay});
            lines.Add(new NemesisSaying {Phrase = timesEncountered == 1 ? NemesisPhrase.CrossedOnce : NemesisPhrase.CrossedMany, Count = timesEncountered});
            if (recaptureCount > 0) lines.Add(new NemesisSaying {Phrase = recaptureCount == 1 ? NemesisPhrase.RecapturedOnce : NemesisPhrase.RecapturedMany, Count = recaptureCount});

            if (historySentences != null)
                foreach (string sentence in historySentences)
                    if (!string.IsNullOrWhiteSpace(sentence))
                        lines.Add(new NemesisSaying {Phrase = NemesisPhrase.History, Text = sentence.Trim()});

            return lines;
        }

        /// <summary>One saying in English.</summary>
        private static string Words(NemesisSaying s)
        {
            switch (s.Phrase)
            {
                case NemesisPhrase.IdentityCultureRegion: return IdentityLine(s.Name, s.Culture, s.Region);
                case NemesisPhrase.IdentityCulture: return IdentityLine(s.Name, s.Culture, null);
                case NemesisPhrase.IdentityRegion: return IdentityLine(s.Name, null, s.Region);
                case NemesisPhrase.IdentityBare: return IdentityLine(s.Name, null, null);
                case NemesisPhrase.CrossedOnce:
                case NemesisPhrase.CrossedMany: return EncounterLine(s.Count);
                case NemesisPhrase.RecapturedOnce:
                case NemesisPhrase.RecapturedMany: return RecaptureLine(s.Count);
                default: return s.Text;
            }
        }

        #region private

        /// <summary>Who he is: name plus culture/region, tolerant of either being missing (a "wilds"/unresolved anchor).</summary>
        private static string IdentityLine(string displayName, string cultureDisplay, string regionDisplay)
        {
            bool hasCulture = !string.IsNullOrWhiteSpace(cultureDisplay);
            bool hasRegion = !string.IsNullOrWhiteSpace(regionDisplay);

            if (hasCulture && hasRegion)
                return $"{displayName} leads a band of {cultureDisplay}, haunting the country around {regionDisplay}.";
            if (hasCulture)
                return $"{displayName} leads a band of {cultureDisplay}.";
            if (hasRegion)
                return $"{displayName} is a bandit boss haunting the country around {regionDisplay}.";

            return $"{displayName} is a bandit boss you have crossed paths with.";
        }

        /// <summary>Singular wording for one encounter, plural count otherwise (a raw "1 times" reads wrong).</summary>
        private static string EncounterLine(int timesEncountered)
            => timesEncountered == 1
                ? "You have crossed his path once."
                : $"You have crossed his path {timesEncountered} times.";

        /// <summary>Null when he has never recaptured the player (no escape to speak of yet, so no line at all).</summary>
        private static string RecaptureLine(int recaptureCount)
        {
            if (recaptureCount <= 0) return null;

            return recaptureCount == 1
                ? "He recaptured you once, after you had escaped his hold."
                : $"He has recaptured you {recaptureCount} times, after you had escaped his hold.";
        }

        #endregion
    }
}
