// Code written by Gabriel Mailhot, 10/12/2026.
// Gabriel 10/12/2026, redesigning the tournament letters: "j'ajouterais aussi une lettre d'un ou d'une admiratrice qui
// pourrait etre seduite par le succes et la visibilite du joueur. Donc 1 lettre et potentiellement deux." His answers the
// same day: "oui un joueur marie si Temptation. Si adulte desactive, une lettre de felicitation est acceptable. Avec
// adulte, la lettre peut aussi faire des propositions plus osees. Oui une romance mais seulement si il y a un fil de
// conversation avec disons 3 repliques du joueur. [...] Une fois qu'il y a une conversation avec echanges, ca devient une
// conversation standard avec les memes regles que d'habitude."
// So on a WON tournament, sometimes, a spectator who could love the player writes as an admirer. The more visible the
// win (the player's arena rank and their house's renown), the likelier. The player's third reply in that thread opens a
// courtship, and from then the letters are ordinary romantic correspondence.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Tournaments
{
   /// <summary>Whether a won tournament draws an admirer's letter, who writes it, how far it goes, and when it becomes a romance.</summary>
   public static class TournamentAdmirerPolicy
   {
      /// <summary>The chance of an admirer's letter on a won tournament for an unknown player of a minor house.</summary>
      public const int BaseChancePercent = 15;

      /// <summary>The chance never rises above this, however visible the win.</summary>
      public const int MaxChancePercent = 40;

      /// <summary>Added when the player stands among the arena's first three.</summary>
      public const int TopRankBonusPercent = 10;

      /// <summary>Added when the player stands among the arena's first ten (below the first three).</summary>
      public const int RankedBonusPercent = 5;

      /// <summary>The worst arena rank that still counts as ranked.</summary>
      public const int RankedThrough = 10;

      /// <summary>The worst arena rank that counts as the top.</summary>
      public const int TopRankThrough = 3;

      /// <summary>Added per tier of the player's house above the first.</summary>
      public const int PerClanTierBonusPercent = 3;

      /// <summary>The player's replies in the admirer's thread that open a courtship (Gabriel: "disons 3 repliques du joueur").</summary>
      public const int RepliesToOpenRomance = 3;

      /// <summary>The chance, in percent, that a won tournament draws an admirer's letter.</summary>
      public static int ChancePercent(AdmirerChanceFacts facts)
      {
         if (facts == null) return BaseChancePercent;

         int rank = facts.ArenaRank;
         int rankBonus = rank >= 1 && rank <= TopRankThrough ? TopRankBonusPercent
            : rank >= 1 && rank <= RankedThrough ? RankedBonusPercent
            : 0;
         int renownBonus = Math.Max(0, facts.PlayerClanTier - 1) * PerClanTierBonusPercent;

         return Math.Min(MaxChancePercent, BaseChancePercent + rankBonus + renownBonus);
      }

      /// <summary>
      ///   True when the tournament may draw an admirer at all: only a WIN, and for a married player only with Temptation on
      ///   (which itself needs adult content).
      /// </summary>
      public static bool MayAnyoneWrite(AdmirerOccasionFacts facts)
      {
         if (facts == null || !facts.PlayerWonTournament) return false;
         if (facts.PlayerIsMarried && !(facts.TemptationOn && facts.AdultContentOn)) return false;

         return true;
      }

      /// <summary>
      ///   True when this spectator could be the admirer: an adult who could be drawn to the player's sex, unwed, not kin, not
      ///   already courting or bound to them, not travelling with them, and not the tournament's rival writer.
      /// </summary>
      public static bool MayAdmire(AdmirerCandidate c)
      {
         if (c == null || string.IsNullOrEmpty(c.HeroId)) return false;
         if (!c.IsAdult || !c.CouldBeDrawnToThePlayer) return false;
         if (c.IsMarried || c.IsKin || c.TravelsWithThePlayer || c.IsTheRivalWriter || c.TemptationRestrains) return false;

         return c.Status == RomanticStatus.None || c.Status == RomanticStatus.Curious;
      }

      /// <summary>The admirer: the one most drawn to the player, then by id. Null when none may admire.</summary>
      public static string PickAdmirer(IEnumerable<AdmirerCandidate> candidates)
      {
         if (candidates == null) return null;

         return candidates.Where(MayAdmire)
                          .OrderByDescending(c => c.AttractionToPlayer)
                          .ThenBy(c => c.HeroId, StringComparer.Ordinal)
                          .Select(c => c.HeroId)
                          .FirstOrDefault();
      }

      /// <summary>The letter's Context: where they watched, how far they may go, the player's marriage, and how the crown was won.</summary>
      public static string Context(AdmirerLetterFacts facts)
      {
         if (facts == null) return string.Empty;

         string atTown = string.IsNullOrEmpty(facts.TownName) ? "a tournament" : $"the tournament at {facts.TownName}";
         var lines = new List<string> {$"You watched the player win {atTown}."};
         if (facts.ArenaRank > 0) lines.Add($"They are now ranked #{facts.ArenaRank} in the tournament leaderboard.");
         lines.Add(Boundary(facts));
         if (!string.IsNullOrEmpty(facts.HowTheCrownWasWon)) lines.Add(facts.HowTheCrownWasWon);

         return string.Join(" ", lines);
      }

      /// <summary>
      ///   How far the admirer may go, and the player's marriage: the part of the Context their answers to the player keep
      ///   until the thread becomes a courtship.
      /// </summary>
      public static string Boundary(AdmirerLetterFacts facts)
      {
         if (facts == null) return string.Empty;

         string bound = facts.AdultContentOn
            ? "You may be forward, even daring: hint at more than admiration and invite them to answer, as far as your nature allows."
            : "Keep it a courteous, chaste letter of congratulation and admiration: no proposition, nothing improper.";

         return string.IsNullOrEmpty(facts.PlayerSpouseName) ? bound : $"{bound} The player is married to {facts.PlayerSpouseName}, and you know it.";
      }

      /// <summary>
      ///   The player's replies in the admirer's thread: the admirer's letters the player answered. A reply keeps the
      ///   admirer's reason until the courtship opens, so the thread is counted without a new saved field.
      /// </summary>
      public static int PlayerRepliesInThread(IEnumerable<PendingLetter> sentLetters)
         => sentLetters?.Count(l => l != null && l.Reason == LetterReason.TournamentAdmirer && !string.IsNullOrEmpty(l.PlayerReply)) ?? 0;

      /// <summary>True when the player's replies in the admirer's thread open a courtship, from no romance yet.</summary>
      public static bool OpensRomance(int playerReplies, RomanticStatus status)
         => playerReplies >= RepliesToOpenRomance && (status == RomanticStatus.None || status == RomanticStatus.Curious);

      /// <summary>
      ///   The reason the admirer's answer to a reply carries: still an admirer's letter until the thread opens a romance,
      ///   ordinary romantic correspondence from then (Gabriel: "ca devient une conversation standard").
      /// </summary>
      public static LetterReason ReplyReason(int playerReplies)
         => playerReplies >= RepliesToOpenRomance ? LetterReason.RomanticCorrespondence : LetterReason.TournamentAdmirer;
   }

   /// <summary>How visible the player's win is.</summary>
   public sealed class AdmirerChanceFacts
   {
      /// <summary>The player's arena leaderboard rank (1 is first), 0 when unranked or unknown.</summary>
      public int ArenaRank { get; init; }

      /// <summary>The tier of the player's house.</summary>
      public int PlayerClanTier { get; init; }
   }

   /// <summary>The tournament and the player's situation, for whether any admirer may write.</summary>
   public sealed class AdmirerOccasionFacts
   {
      /// <summary>True when the player took the crown.</summary>
      public bool PlayerWonTournament { get; init; }

      /// <summary>True when the player has a living spouse.</summary>
      public bool PlayerIsMarried { get; init; }

      /// <summary>The MCM Temptation switch.</summary>
      public bool TemptationOn { get; init; }

      /// <summary>True when adult content is not Off.</summary>
      public bool AdultContentOn { get; init; }
   }

   /// <summary>A spectator who might write as the admirer.</summary>
   public sealed class AdmirerCandidate
   {
      /// <summary>The hero's id.</summary>
      public string HeroId { get; init; }

      /// <summary>True when the hero is a grown adult the mod lets act toward the player.</summary>
      public bool IsAdult { get; init; }

      /// <summary>True when their orientation lets them be drawn to the player's sex.</summary>
      public bool CouldBeDrawnToThePlayer { get; init; }

      /// <summary>True when they have a living spouse.</summary>
      public bool IsMarried { get; init; }

      /// <summary>True when they are the player's close kin.</summary>
      public bool IsKin { get; init; }

      /// <summary>True when they travel in the player's party.</summary>
      public bool TravelsWithThePlayer { get; init; }

      /// <summary>True when they already write this tournament's rival letter.</summary>
      public bool IsTheRivalWriter { get; init; }

      /// <summary>
      ///   True when the player is married and Temptation's own restraints forbid this hero an advance (another pursuer, a
      ///   fresh refusal, too much honour).
      /// </summary>
      public bool TemptationRestrains { get; init; }

      /// <summary>Where they stand romantically with the player in the mod's own ledger.</summary>
      public RomanticStatus Status { get; init; }

      /// <summary>Their attraction to the player.</summary>
      public int AttractionToPlayer { get; init; }
   }

   /// <summary>What the admirer's letter is told.</summary>
   public sealed class AdmirerLetterFacts
   {
      /// <summary>The town whose tournament it was.</summary>
      public string TownName { get; init; }

      /// <summary>The player's arena rank, 0 when unknown.</summary>
      public int ArenaRank { get; init; }

      /// <summary>True when adult content is not Off: the letter may be bolder.</summary>
      public bool AdultContentOn { get; init; }

      /// <summary>The player's spouse's name, empty when unwed.</summary>
      public string PlayerSpouseName { get; init; }

      /// <summary>What the combat journal proved of how the crown was won, empty when nothing worth saying.</summary>
      public string HowTheCrownWasWon { get; init; }
   }
}
