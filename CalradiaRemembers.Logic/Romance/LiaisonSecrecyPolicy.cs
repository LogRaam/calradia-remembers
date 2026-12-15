// Code written by Gabriel Mailhot, 30/11/2026.
// Kamen (Discord, 30/11/2026): "The AI seems to find news (such as affairs and other things) quite easily, and hold
// grievances against you. It should be harder for the AI to find the information out." A private intimate act laid down
// an ordinary rumour: any lord of the same faction near the place knew it for some ten days by the awareness score alone,
// though nobody saw it. Gabriel (30/11/2026) chose "(a)": an act with no witness is known only to the two of them and to
// the one jealous of it, who still has to hear of it (the awareness score and the earshot gate); an act seen by others
// stays news that spreads. Coffee (15/12/2026): what reaches the jealous party of an unseen act is now only a suspicion
// (JealousSuspicionPolicy).

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Romance
{
    /// <summary>A romantic act about to be laid down as a rumour.</summary>
    public sealed class LiaisonRumourFacts
    {
        /// <summary>Others saw it.</summary>
        public bool HadWitnesses { get; init; }

        /// <summary>The hero jealous of it (a spouse, a rival, an admirer), or null.</summary>
        public string JealousPartyId { get; init; }
    }

    /// <summary>Who may come to know of a romantic act.</summary>
    public static class LiaisonSecrecyPolicy
    {
        /// <summary>An act no one saw is a secret: the rumour is known only to those it names and to the jealous party.</summary>
        public static bool IsSecret(LiaisonRumourFacts f) => f != null && !f.HadWitnesses;

        /// <summary>Who is let in on the secret beyond the two it names: the jealous party, who must still hear of it.</summary>
        public static List<string> LetIn(LiaisonRumourFacts f)
            => IsSecret(f) && !string.IsNullOrEmpty(f.JealousPartyId) ? new List<string> {f.JealousPartyId} : new List<string>();
    }
}
