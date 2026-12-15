// Code written by Gabriel Mailhot, 15/12/2026.
// Coffee (Discord, 15/12/2026): "When I have some private time with a married npc, their spouse gets angry on me. Even if
// I had it in complete secrecy and away from other npc's, they somehow magically know it indirectly." The spouse did know:
// Gabriel's "(a)" of 30/11/2026 (LiaisonSecrecyPolicy) kept an unseen act from everyone but the jealous party, and when
// word reached them they reacted as to a fact ("The player made romantic advances toward X, my own spouse"), with the
// full regard hit, a wounded bond, a grudge, an adultery line on the Misdeeds page and a threatening letter. Gabriel
// (15/12/2026, "oui"): with no witness, the jealous party only SUSPECTS. Rarer, as their nature allows (a calculating
// mind notices more), and lighter: a whisper heard, half the regard, nothing that would need proof (no wound, no grudge,
// no misdeed, no letter). A marriage is never a secret, and an act seen by others, or told aloud, stays certain.

#region

using System;

#endregion

namespace CalradiaRemembers.Logic.Romance
{
    /// <summary>A romantic act, as it reaches the one jealous of it.</summary>
    public sealed class JealousSuspicionFacts
    {
        /// <summary>Others saw it.</summary>
        public bool HadWitnesses { get; init; }

        /// <summary>How serious the act was.</summary>
        public RomanticActTier Tier { get; init; }

        /// <summary>The jealous party's Calculating trait (-2..2): a calculating mind notices what was hidden.</summary>
        public int Calculating { get; init; }
    }

    /// <summary>Whether a jealous party knows of an act or only suspects it, how often a suspicion is born, and what it says.</summary>
    public static class JealousSuspicionPolicy
    {
        /// <summary>The chance a hidden act leaves a suspicion in an ordinary mind (half the old 0.5 for a certainty).</summary>
        public const float BaseChance = 0.25f;

        /// <summary>What each level of Calculating adds (or, below zero, takes away) to that chance.</summary>
        public const float PerCalculatingLevel = 0.1f;

        /// <summary>An act no one saw, short of a marriage (never a secret), is only suspected.</summary>
        public static bool IsSuspicion(JealousSuspicionFacts f)
            => f != null && !f.HadWitnesses && f.Tier != RomanticActTier.Marriage;

        /// <summary>The chance a hidden act gives rise to a suspicion at all: 0.05 for the most trusting, 0.45 for the most calculating.</summary>
        public static float Chance(JealousSuspicionFacts f)
            => BaseChance + PerCalculatingLevel * Math.Max(-2, Math.Min(2, f?.Calculating ?? 0));

        /// <summary>The regard a suspicion costs: half of what the certainty would, never nothing.</summary>
        public static int Severity(int certainSeverity)
            => certainSeverity <= 0 ? certainSeverity : Math.Max(1, certainSeverity / 2);

        /// <summary>The first-person whisper the jealous party keeps: heard, not known, and said so.</summary>
        public static string Whisper(JealousStake stake, string courted)
        {
            string who = string.IsNullOrWhiteSpace(courted) ? "another" : courted;
            switch (stake)
            {
                case JealousStake.SpouseOfCourted:
                    return $"There are whispers that the player has grown close to {who}, my own spouse. I have no proof and saw nothing, but I watch them now.";
                case JealousStake.PlayerPartner:
                    return $"I have heard whispers that my partner has grown close to {who}. I cannot prove it, and I have not asked; the doubt stays with me.";
                case JealousStake.SecretLover:
                    return $"Word reached me, only a whisper, that they have been close with {who}. I cannot know it, and I keep the doubt to myself.";
                case JealousStake.RivalSuitor:
                    return $"I hear talk that the player has been seen with {who}, whom I hoped to win. Only talk, but I mark it.";
                default:
                    return $"I hear the player has been keeping company with {who}. Perhaps it is only talk.";
            }
        }
    }
}
