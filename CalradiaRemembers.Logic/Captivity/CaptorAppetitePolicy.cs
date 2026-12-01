// Code written by Gabriel Mailhot, 01/12/2026.
// WHY: Gabriel 01/12/2026, after reading the collective captive bench: the scenes should make every shape possible
// (the chief takes first, or the chief only watches her men take the prisoner and never touches), and "les traits,
// l'humeur, l'historique entre eux, la memoire des personnages devraient influencer le deroulement de la scene.
// Peux-tu enrichir chaque NPC aleatoirement pour leur donner un caractere propre qui influencera leurs actions dans
// la scene?". This policy draws, for the whole cast of a captive scene AT ONCE, an appetite per captor that the
// prompt then enacts. It is drawn jointly (not per captor independently) so the cast is always coherent: there is
// never a scene where nobody acts, never two rival voyeurs, and a follower always has someone to follow. A real
// hero's own kinks lean the draw; a faceless brigand is drawn free. Behind the same opt-in switch as the rest of
// the voiced-aggressor work, so with it off every captor is Unset and the stock scene is unchanged.

#region

using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>What the caller knows about a captive scene's cast, to draw a coherent set of appetites.</summary>
   public sealed class CaptorAppetiteCastFacts
   {
      /// <summary>The opt-in MCM switch is on. False: every captor is <see cref="CaptorAppetite.Unset" /> and the scene is unchanged.</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>How many OTHER captors are present besides the lead (the chief's men). Zero means a solo captor.</summary>
      public int OtherCaptorCount { get; init; }

      /// <summary>
      ///   The lead's own leaning from their character (a real hero's kinks via <see cref="CaptorAppetitePolicy.LeanFromKinks" />),
      ///   or <see cref="CaptorAppetite.Unset" /> to draw it. A faceless brigand chief is Unset.
      /// </summary>
      public CaptorAppetite LeadLean { get; init; } = CaptorAppetite.Unset;

      /// <summary>
      ///   Per-other leanings, index-aligned with the men. An entry of <see cref="CaptorAppetite.Unset" /> (or a
      ///   missing index) is drawn free. Null means every other is drawn free.
      /// </summary>
      public IReadOnlyList<CaptorAppetite> OtherLeans { get; init; }
   }

   /// <summary>The appetite drawn for each captor in the scene.</summary>
   public sealed class CaptorAppetiteCast
   {
      /// <summary>The lead captor's appetite (never Follower, and never Voyeur when no other captor is present).</summary>
      public CaptorAppetite Lead { get; init; }

      /// <summary>The men's appetites, index-aligned with the cast. Empty when the captor is solo.</summary>
      public IReadOnlyList<CaptorAppetite> Others { get; init; }
   }

   /// <summary>Draws a coherent set of captor appetites for a captive scene (see the file header for WHY).</summary>
   public static class CaptorAppetitePolicy
   {
      // The weighted table for a free draw. HandsOn is the commonest so a scene most often has a captor who takes;
      // Voyeur and Degrader are rarer flavours. The weights sum to 100 so a roll in [0,100) maps straight across.
      private static readonly (CaptorAppetite Appetite, int Weight)[] Table =
      {
         (CaptorAppetite.HandsOn, 28),
         (CaptorAppetite.Voyeur, 12),
         (CaptorAppetite.Brute, 18),
         (CaptorAppetite.Sadist, 14),
         (CaptorAppetite.Possessive, 12),
         (CaptorAppetite.Degrader, 8),
         (CaptorAppetite.Follower, 8)
      };

      /// <summary>
      ///   A short, sex-neutral descriptor of an appetite, to append to a man's witness line so the LEAD who
      ///   narrates a shared beat can give each captor a distinct thing to do (it is HIS own appetite, not the
      ///   speaker's directive). Empty for Unset, so with the feature off nothing is added to the roster.
      /// </summary>
      public static string RosterPhrase(CaptorAppetite appetite)
      {
         switch (appetite)
         {
            case CaptorAppetite.HandsOn: return "wants a turn with the prisoner";
            case CaptorAppetite.Voyeur: return "would rather watch and egg on the others than touch";
            case CaptorAppetite.Brute: return "crude and impatient, takes roughly";
            case CaptorAppetite.Sadist: return "wants the prisoner to hurt and fear";
            case CaptorAppetite.Possessive: return "treats the prisoner as his to claim, jealous of the other men";
            case CaptorAppetite.Degrader: return "wants to shame and debase the prisoner";
            case CaptorAppetite.Follower: return "follows the lead's cue, no drive of his own";
            default: return "";
         }
      }

      /// <summary>The appetite a real hero's kinks lean toward, or Unset when nothing in them points one way.</summary>
      public static CaptorAppetite LeanFromKinks(IReadOnlyList<Kink> kinks)
      {
         if (kinks == null || kinks.Count == 0) return CaptorAppetite.Unset;

         // Most specific / most scene-shaping first, so a hero with several kinks gets their most distinctive one.
         if (kinks.Contains(Kink.Voyeurism)) return CaptorAppetite.Voyeur;
         if (kinks.Contains(Kink.Sadism) || kinks.Contains(Kink.FearPlay) || kinks.Contains(Kink.ImpactPlay)) return CaptorAppetite.Sadist;
         if (kinks.Contains(Kink.Possessiveness) || kinks.Contains(Kink.Prize) || kinks.Contains(Kink.Breeding) || kinks.Contains(Kink.MasterSlave))
            return CaptorAppetite.Possessive;
         if (kinks.Contains(Kink.Degradation) || kinks.Contains(Kink.PetPlay) || kinks.Contains(Kink.Objectification)) return CaptorAppetite.Degrader;
         if (kinks.Contains(Kink.Dominance) || kinks.Contains(Kink.FreeUse)) return CaptorAppetite.HandsOn;
         if (kinks.Contains(Kink.Submission)) return CaptorAppetite.Follower;

         return CaptorAppetite.Unset;
      }

      /// <summary>
      ///   Draws a coherent appetite for every captor. <paramref name="rollPercent" /> returns a value in [0, max);
      ///   the game passes MBRandom, the bench a seeded Random, a test a fixed sequence. The result honours four
      ///   rules so no scene stalls: the lead is always active (never a Follower); a Voyeur needs someone else to
      ///   watch (a lone captor who would be a Voyeur, or a lead Voyeur with no men, becomes HandsOn); at most one
      ///   Voyeur in the scene; and when the lead only watches, at least one man takes an active turn.
      /// </summary>
      public static CaptorAppetiteCast DrawCast(CaptorAppetiteCastFacts facts, System.Func<int, int> rollPercent)
      {
         int others = facts?.OtherCaptorCount ?? 0;
         if (others < 0) others = 0;

         if (facts == null || !facts.FeatureEnabled || rollPercent == null)
            return new CaptorAppetiteCast {Lead = CaptorAppetite.Unset, Others = AllUnset(others)};

         CaptorAppetite lead = Resolve(facts.LeadLean, rollPercent);

         // Rule: the lead leads. A lead never merely follows, and only watches when there is someone to watch.
         if (lead == CaptorAppetite.Follower) lead = CaptorAppetite.HandsOn;
         if (lead == CaptorAppetite.Voyeur && others == 0) lead = CaptorAppetite.HandsOn;

         var men = new CaptorAppetite[others];
         bool voyeurTaken = lead == CaptorAppetite.Voyeur;
         for (var i = 0; i < others; i++)
         {
            CaptorAppetite a = Resolve(LeanAt(facts.OtherLeans, i), rollPercent);

            // Rule: at most one Voyeur in the scene. A second would-be watcher takes a hands-on turn instead.
            if (a == CaptorAppetite.Voyeur && voyeurTaken) a = CaptorAppetite.HandsOn;
            else if (a == CaptorAppetite.Voyeur) voyeurTaken = true;

            men[i] = a;
         }

         // Rule: when the lead only watches, at least one man must take an active turn, or the beat has no action.
         if (lead == CaptorAppetite.Voyeur && others > 0 && !HasActiveMan(men)) men[0] = CaptorAppetite.HandsOn;

         return new CaptorAppetiteCast {Lead = lead, Others = men};
      }

      private static CaptorAppetite Resolve(CaptorAppetite lean, System.Func<int, int> rollPercent)
         => lean != CaptorAppetite.Unset ? lean : DrawOne(rollPercent);

      private static CaptorAppetite DrawOne(System.Func<int, int> rollPercent)
      {
         int roll = rollPercent(100);
         var cumulative = 0;
         foreach ((CaptorAppetite appetite, int weight) in Table)
         {
            cumulative += weight;
            if (roll < cumulative) return appetite;
         }

         return CaptorAppetite.HandsOn;
      }

      private static bool HasActiveMan(IReadOnlyList<CaptorAppetite> men)
      {
         foreach (CaptorAppetite a in men)
            if (a != CaptorAppetite.Follower && a != CaptorAppetite.Voyeur)
               return true;

         return false;
      }

      private static CaptorAppetite LeanAt(IReadOnlyList<CaptorAppetite> leans, int i)
         => leans != null && i < leans.Count ? leans[i] : CaptorAppetite.Unset;

      private static CaptorAppetite[] AllUnset(int count)
      {
         var a = new CaptorAppetite[count];
         for (var i = 0; i < count; i++) a[i] = CaptorAppetite.Unset;

         return a;
      }
   }
}
