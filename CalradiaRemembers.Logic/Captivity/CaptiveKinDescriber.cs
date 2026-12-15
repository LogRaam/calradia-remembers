// Code written by Gabriel Mailhot, 09/08/2026.
// The captivity marker appended to a kinsman's line in an NPC's RELATIONSHIPS block. A player report
// (09/08/2026): the player held enemy lords prisoner, then met their parent, who called the player a
// liar ("my child is safe within our walls") because the relationships prompt named the captured child
// with no hint they were captive. A parent knows their child was taken, and knows it when they stand
// before the captor. Pure so the exact wording that closes that denial is pinned by a test; the host
// decides isPrisoner and whether the player's own clan is the captor.
//
// whiskeypatt (Discord, 15/12/2026): "NPC 1 said they have not seen their father in a year, that he's inside a
// lord's cell (meanwhile the father has just left the castle and roams the map); NPC 2, related to NPC 1, knows
// nothing about father being in a cell for a year. Is there a method for families to get their facts straight?"
// The marker said only "currently held prisoner", with no captor, place or time, and a free relative carried no
// word at all, so the model filled both gaps with a story. Two children who read the same engine facts agree
// without any shared memory: the clause now names who holds the kinsman, where, and for how long, and the
// family line ends on a rule that a kinsman with no marker is free.

namespace CalradiaRemembers.Logic.Captivity
{
    /// <summary>What the game says of one kinsman's captivity, read by the host.</summary>
    public sealed class CaptiveKinFacts
    {
        /// <summary>The kinsman is a prisoner right now.</summary>
        public bool IsPrisoner { get; init; }

        /// <summary>The player's own clan holds them (in a party or a dungeon).</summary>
        public bool HeldByPlayer { get; init; }

        /// <summary>Who holds them: the lord leading the captor party, or the party's name; null when unknown.</summary>
        public string HeldBy { get; init; }

        /// <summary>The settlement whose dungeon holds them; null when they are held in a party on the move.</summary>
        public string HeldAt { get; init; }

        /// <summary>Days since the capture; null when the game has no usable date.</summary>
        public int? DaysHeld { get; init; }
    }

    /// <summary>Builds the captivity clause for a kinsman named in an NPC's RELATIONSHIPS block.</summary>
    public static class CaptiveKinDescriber
    {
        /// <summary>The clause when the person the NPC is speaking to (the player) is the captor.</summary>
        public const string HeldByPlayerClause = " (whom you currently hold prisoner)";

        /// <summary>The clause when the kinsman is a prisoner of someone other than the player.</summary>
        public const string HeldByOtherClause = " (currently held prisoner)";

        /// <summary>
        ///   Closes the family line: a kinsman with no captivity marker is free (whiskeypatt, 15/12/2026: a son spoke of
        ///   a father "a year in a lord's cell" while the father rode the map).
        /// </summary>
        public const string FreeKinRule =
            "A living kinsman named here with no mention of captivity is free today. Never invent a captivity, a death or a disappearance for one; you may not know where they ride or when you last saw them.";

        /// <summary>
        ///   The clause to append after a kinsman's name. Empty when they are free (the common case, so
        ///   ordinary family lines are untouched). When they are a prisoner the clause says so, and names
        ///   the player as the captor when the player's own clan holds them, so an NPC can never truthfully
        ///   deny a captivity the player caused.
        /// </summary>
        public static string Marker(bool isPrisoner, bool heldByPlayer)
            => Clause(new CaptiveKinFacts {IsPrisoner = isPrisoner, HeldByPlayer = heldByPlayer});

        /// <summary>
        ///   The clause with what the game knows of the captivity: " (held prisoner by Lord X in the dungeon of Y, for
        ///   some weeks now)". Each part is left out when unknown, so a bare captivity still reads as the old marker.
        /// </summary>
        public static string Clause(CaptiveKinFacts facts)
        {
            if (facts is not {IsPrisoner: true}) return "";

            string since = facts.DaysHeld is { } days ? ", " + CaptivityDuration.Phrase(days) : "";

            if (facts.HeldByPlayer)
                return since.Length == 0 ? HeldByPlayerClause : $" (whom you currently hold prisoner{since})";

            string by = string.IsNullOrWhiteSpace(facts.HeldBy) ? "" : " by " + facts.HeldBy.Trim();
            string at = string.IsNullOrWhiteSpace(facts.HeldAt) ? "" : " in the dungeon of " + facts.HeldAt.Trim();
            if (by.Length == 0 && at.Length == 0 && since.Length == 0) return HeldByOtherClause;

            return $" (currently held prisoner{by}{at}{since})";
        }
    }

    /// <summary>How long a captivity has lasted, phrased rather than counted.</summary>
    public static class CaptivityDuration
    {
        /// <summary>
        ///   "for a few days" under 3 days, "for some weeks now" under 21, "for months now" under 84 (one game year), then
        ///   "for more than a year". A prisoner knows it has been "months now"; a figure is one the player could check.
        /// </summary>
        public static string Phrase(int days)
        {
            if (days < 0) return "for a while now";
            if (days < 3) return "for a few days";
            if (days < 21) return "for some weeks now";
            if (days < 84) return "for months now";

            return "for more than a year";
        }
    }
}
