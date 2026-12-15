// Code written by Gabriel Mailhot, 10/07/2026.
// Player report (SuperGraham339, 2026-07-10): a lady in the player's own ARMY kept sending "I miss you" letters.
// This is the letter system's name for "is this NPC effectively beside the player right now?" It now delegates
// to the single presence authority (PlayerPresenceResolver), so letters, chat and jealousy all read one truth.
// whiskeypatt (Discord, 15/12/2026): a letter left while the two were apart and reached him in the army they now shared.
// Gabriel (15/12/2026): a letter covers distance; within a day's ride, a letter that only talks is dropped
// (LetterNearnessPolicy), at the courier's departure, at its arrival and at the date-based delivery alike.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Letters;
using CalradiaRemembers.Social;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;

#endregion

namespace CalradiaRemembers.Letters
{
   /// <summary>One authoritative answer to "is this NPC effectively beside the player right now?" (delegates to <see cref="PlayerPresenceResolver" />).</summary>
   public static class HeroProximity
   {
      /// <summary>
      ///   True when the NPC is travelling with the player (same party, a party the player leads, or a party
      ///   marching in the player's army) or is in the same town or castle as the player. Near people talk,
      ///   they do not post letters.
      /// </summary>
      public static bool IsNearPlayer(Hero hero) => PlayerPresenceResolver.IsBeside(hero);

      /// <summary>Where a letter's sender stands from the player: beside him, and how many courier days away.</summary>
      public static LetterNearnessFacts LetterFacts(Hero sender)
         => new LetterNearnessFacts {Beside = IsNearPlayer(sender), TravelDays = LetterGenerationService.TravelDaysTo(sender)};

      /// <summary>
      ///   True (and logged) when this letter only talks and its sender is near enough to the player to talk instead: the
      ///   caller drops it. Any other letter goes on, near or not (Gabriel, 15/12/2026).
      /// </summary>
      internal static bool DropsAsNear(PendingLetter letter, Hero sender, string when)
      {
         if (letter == null || sender == null || !LetterNearnessPolicy.OnlyTalks(letter.Reason)) return false;

         LetterNearnessFacts facts = LetterFacts(sender);
         if (!LetterNearnessPolicy.IsNear(facts)) return false;

         ModLog.Info($"[LETTER] dropped {when}: {sender.Name} is near the player (beside={facts.Beside}, {facts.TravelDays:0.0} days), reason={letter.Reason}; they can talk instead.");

         return true;
      }
   }
}
