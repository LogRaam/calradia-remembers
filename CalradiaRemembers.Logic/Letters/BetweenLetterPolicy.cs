// Code written by Gabriel Mailhot, 09/12/2026.
// tashmetu (Discord, 08/12/2026), for the extension API: "One of our mods would like lords to write to each other, not only to
// the player, and those letters to be something that can be caught on the road. Your couriers and letter book already do the
// hard part, so rather than building a second postal system beside yours, I'd love a door into yours." Gabriel: "go".
// What CrLetters.SendBetween refuses, when a letter between two characters is due, and what each of them remembers of it.
// Defaults built before tashmetu answered (08/12/2026): the sending mod decides what an interception leads to (CR's secrets
// do not react to it), and an intercepted letter is never sent again.

#region

using System;

#endregion

namespace CalradiaRemembers.Logic.Letters
{
    /// <summary>A request to send a letter between two characters, as CrLetters.SendBetween reads it.</summary>
    public sealed class BetweenLetterRequest
    {
        /// <summary>A campaign is running and CR's memory store is up.</summary>
        public bool HasCampaign { get; init; }

        /// <summary>Both a sender and a recipient were given.</summary>
        public bool HasBoth { get; init; }

        /// <summary>The sender or the recipient is the player (those letters go through Deliver and the player's own letters).</summary>
        public bool PlayerIsOne { get; init; }

        /// <summary>The sender and the recipient are the same character.</summary>
        public bool SameCharacter { get; init; }

        /// <summary>The body's length in characters, after trimming.</summary>
        public int BodyLength { get; init; }

        /// <summary>The sender may write now (the action gate: not a child, a captive, dead or out of the world).</summary>
        public bool SenderMayWrite { get; init; }

        /// <summary>The recipient may receive a letter now (alive, in the world, free, and somewhere a courier can reach).</summary>
        public bool RecipientMayReceive { get; init; }
    }

    /// <summary>The two names a letter between two characters joins, as a memory names them.</summary>
    public sealed class BetweenLetterNames
    {
        /// <summary>Who wrote it.</summary>
        public string Sender { get; init; }

        /// <summary>Who it was written to.</summary>
        public string Recipient { get; init; }
    }

    /// <summary>When a letter between two characters is due.</summary>
    public sealed class BetweenLetterTiming
    {
        /// <summary>Today, in campaign days.</summary>
        public int Today { get; init; }

        /// <summary>The day the letter is due.</summary>
        public int DeliveryDay { get; init; }

        /// <summary>A courier carries it on the map (otherwise it arrives on its day, with no rider to catch).</summary>
        public bool RidesOnMap { get; init; }
    }

    /// <summary>The rules of a letter between two characters, neither of them the player (CrLetters.SendBetween).</summary>
    public static class BetweenLetterPolicy
    {
        /// <summary>A letter body longer than this is refused: a letter, not a book, since the save keeps every one. CrLetters.Deliver reads it too.</summary>
        public const int MaxBodyLength = 4000;

        /// <summary>The most days a mod may set for a letter with no rider (CrLetters.SendBetweenInDays).</summary>
        public const int MaxDays = 60;

        /// <summary>
        ///   Days past its due day a courier still on the road gets before the letter is handed over anyway: a rider stuck
        ///   on a coast never holds a letter forever. CR's own couriers read the same grace.
        /// </summary>
        public const int GraceDays = 4;

        /// <summary>
        ///   Days a finished letter (delivered, intercepted, undeliverable) is kept so GetStatus can still answer; after that
        ///   it is forgotten and GetStatus says "unknown". A mod where lords write each other would otherwise fill the save
        ///   with bodies of up to 4000 characters.
        /// </summary>
        public const int KeepDays = 120;

        /// <summary>The part of the body a character keeps in memory: enough to speak of it, not the whole letter.</summary>
        public const int ExcerptLength = 300;

        /// <summary>Why the letter is refused, for CR's log; null when it may be sent.</summary>
        public static string RefusalOf(BetweenLetterRequest r)
        {
            if (r == null || !r.HasCampaign) return "no campaign";
            if (!r.HasBoth) return "no sender or no recipient";
            if (r.PlayerIsOne) return "the player is one of the two (use Deliver for a letter to the player)";
            if (r.SameCharacter) return "the sender and the recipient are the same character";
            if (r.BodyLength == 0) return "no body";
            if (r.BodyLength > MaxBodyLength) return $"a body over {MaxBodyLength} characters";
            if (!r.SenderMayWrite) return "the sender cannot write now";

            return r.RecipientMayReceive ? null : "the recipient cannot receive a letter now";
        }

        /// <summary>The days a letter with no rider takes, kept between 0 (today) and <see cref="MaxDays" />.</summary>
        public static int ClampDays(int days) => Math.Max(0, Math.Min(days, MaxDays));

        /// <summary>
        ///   The letter is due by its date: a letter with no rider on its day, one whose courier is still on the road
        ///   <see cref="GraceDays" /> later.
        /// </summary>
        public static bool DueByDate(BetweenLetterTiming t)
            => t != null && t.Today >= t.DeliveryDay + (t.RidesOnMap ? GraceDays : 0);

        /// <summary>A finished letter is forgotten <see cref="KeepDays" /> after it ended; one still on the road never is.</summary>
        public static bool MayForget(int today, int? endedOnDay) => endedOnDay is int ended && today - ended >= KeepDays;

        /// <summary>The body as a character remembers it: on one line, cut at a word near <see cref="ExcerptLength" />.</summary>
        public static string Excerpt(string body)
        {
            string flat = string.Join(" ", (body ?? "").Split((char[]) null, StringSplitOptions.RemoveEmptyEntries));
            if (flat.Length <= ExcerptLength) return flat;

            int cut = flat.LastIndexOf(' ', ExcerptLength);

            return flat.Substring(0, cut > ExcerptLength / 2 ? cut : ExcerptLength).TrimEnd(',', ';', ':') + "...";
        }

        /// <summary>The sender's memory, from the moment the letter leaves: they wrote it, whatever becomes of it.</summary>
        public static string SenderMemory(string recipient, string body)
            => $"Wrote a letter to {recipient}: \"{Excerpt(body)}\"";

        /// <summary>The recipient's memory once it arrives.</summary>
        public static string RecipientMemory(string sender, string body)
            => $"Received a letter from {sender}: \"{Excerpt(body)}\"";

        /// <summary>The memory of whoever took it on the road and read it; neither the sender nor the recipient learns of it here.</summary>
        public static string ReaderMemory(BetweenLetterNames names, string body)
            => $"Took on the road a letter {names?.Sender} had written to {names?.Recipient}, and read it: \"{Excerpt(body)}\"";
    }
}
