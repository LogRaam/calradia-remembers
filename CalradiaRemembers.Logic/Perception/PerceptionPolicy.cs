// Code written by Gabriel Mailhot, 06/12/2026.
// WHY: an observation (`+I watch Bob, does he seem nervous?+`, Gabriel 06/12/2026) is answered by the player's senses,
// and "les competences aident" (Gabriel 06/12/2026, ruling the observations for 3.0.0): how much the player reads of
// people, and how much of the scene he notices, depends on his skills. The narrator may be vague, never false: a
// clumsy reader gets "hard to say", a keen one the tell he has truly let show. Which skills is a design choice, not yet
// ruled by Gabriel: Charm or Roguery to read people (whichever the player is better at: the courtier's eye or the
// rogue's), Scouting to notice things, the night dimming the eye, a Calculating character hiding his feelings better.

#region

using System;
using System.Collections.Generic;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Perception
{
   /// <summary>How much the player's eye takes in.</summary>
   public enum PerceptionDepth
   {
      /// <summary>Only the obvious; about people, "hard to say".</summary>
      Vague,

      /// <summary>What a fair eye sees.</summary>
      Fair,

      /// <summary>The small tells and the half-hidden things.</summary>
      Keen
   }

   /// <summary>What the game knows when the player reads someone.</summary>
   public sealed class PeopleReadingFacts
   {
      /// <summary>The player's Charm skill (0 to 300 in play).</summary>
      public int PlayerCharm { get; init; }

      /// <summary>The player's Roguery skill (0 to 300 in play).</summary>
      public int PlayerRoguery { get; init; }

      /// <summary>The watched character's Calculating trait (-2 to 2): above 0, he hides what he feels better.</summary>
      public int TargetCalculating { get; init; }
   }

   /// <summary>What the game knows when the player looks around.</summary>
   public sealed class NoticingFacts
   {
      /// <summary>The player's Scouting skill (0 to 300 in play).</summary>
      public int PlayerScouting { get; init; }

      /// <summary>True at night, which dims the eye by one step.</summary>
      public bool IsNight { get; init; }
   }

   /// <summary>How much the player perceives, by his skills. Pure.</summary>
   public static class PerceptionPolicy
   {
      /// <summary>TUNE: the skill from which the eye is fair rather than vague.</summary>
      public const int FairEyeSkill = 60;

      /// <summary>TUNE: the skill from which the eye is keen.</summary>
      public const int KeenEyeSkill = 150;

      /// <summary>How well the player reads a person: his better skill of Charm and Roguery, one step less against a Calculating character.</summary>
      public static PerceptionDepth ReadingPeople(PeopleReadingFacts facts)
      {
         if (facts == null) return PerceptionDepth.Vague;

         PerceptionDepth depth = BySkill(Math.Max(facts.PlayerCharm, facts.PlayerRoguery));

         return facts.TargetCalculating > 0 ? StepDown(depth) : depth;
      }

      /// <summary>How well the player notices the scene: his Scouting, one step less at night.</summary>
      public static PerceptionDepth Noticing(NoticingFacts facts)
      {
         if (facts == null) return PerceptionDepth.Vague;

         PerceptionDepth depth = BySkill(facts.PlayerScouting);

         return facts.IsNight ? StepDown(depth) : depth;
      }

      /// <summary>
      ///   Whether the player notices an object of the sheet: anything in plain sight, always; a hidden thing with a keen
      ///   eye, or with a fair one when it is within reach.
      /// </summary>
      public static bool Notices(SceneSheetEntry entry, PerceptionDepth depth)
      {
         if (entry?.Spec == null) return false;
         if (!entry.Spec.Hidden) return true;

         return depth == PerceptionDepth.Keen || (depth == PerceptionDepth.Fair && entry.Distance == SceneDistance.AtHand);
      }

      /// <summary>The objects of the sheet the player can notice with this eye, in the sheet's order.</summary>
      public static IReadOnlyList<SceneSheetEntry> Noticed(SceneSheet sheet, PerceptionDepth depth)
         => (sheet?.Entries ?? new List<SceneSheetEntry>()).Where(e => Notices(e, depth)).ToList();

      #region private

      private static PerceptionDepth BySkill(int skill)
         => skill >= KeenEyeSkill ? PerceptionDepth.Keen : skill >= FairEyeSkill ? PerceptionDepth.Fair : PerceptionDepth.Vague;

      private static PerceptionDepth StepDown(PerceptionDepth depth)
         => depth == PerceptionDepth.Keen ? PerceptionDepth.Fair : PerceptionDepth.Vague;

      #endregion
   }
}
